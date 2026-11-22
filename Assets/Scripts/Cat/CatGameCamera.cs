using UnityEngine;

/// <summary>
/// Third-person orbit camera. Arrow keys orbit the view; WASD on the cat
/// moves relative to this camera (see CatPlayerController).
/// </summary>
public class CatGameCamera : MonoBehaviour
{
    public Transform target;

    [Header("Framing")]
    [Tooltip("Legacy framing vector — distance fallback uses its magnitude.")]
    public Vector3 offset = new Vector3(0f, 2.1f, -5f);
    [Tooltip("Distance from the look point to the camera.")]
    public float distance = 2f;
    [Tooltip("Look-at point height on the cat.")]
    public float lookHeight = 0.55f;

    [Header("Orbit (arrow keys)")]
    [Tooltip("Allow ←→↑↓ to orbit the camera after the intro.")]
    public bool allowOrbitInput = true;
    [Tooltip("Yaw degrees per second for Left/Right arrows.")]
    public float yawSpeed = 90f;
    [Tooltip("Pitch degrees per second for Up/Down arrows.")]
    public float pitchSpeed = 60f;
    [Tooltip("Starting look-down angle when following the cat.")]
    public float defaultPitch = 13f;
    [Tooltip("Flattest look-down angle (Up arrow).")]
    public float minPitch = 2f;
    [Tooltip("Steepest look-down angle (Down arrow).")]
    public float maxPitch = 55f;

    [Header("Smoothing")]
    public float followSpeed = 12f;
    public float lookSpeed = 16f;

    [Header("Wall Collision")]
    [Tooltip("How far to keep the camera outside a hit surface (skin).")]
    public float collisionPadding = 0.35f;
    [Tooltip("Closest the camera may get to the look point when blocked.")]
    public float minCollisionDistance = 0.35f;
    [Tooltip("Extra probe rays around the orbit arm so thin / angled walls are not missed.")]
    public float probeRadius = 0.2f;
    [Tooltip("Layers the camera collides with (exclude the cat if it has its own layer).")]
    public LayerMask collisionLayers = ~0;
    [Tooltip("Lower near clip so the lens is less likely to slice into thin walls.")]
    public float cameraNearClip = 0.05f;

    [Header("Intro (panorama → chase)")]
    public bool playIntroOnStart = true;
    [Tooltip("If true, hold the establishing shot until GameManager calls BeginIntro().")]
    public bool waitForExternalStart = true;
    [Tooltip("Extra pause on the wide shot before flying in. Keep 0 so START flies immediately.")]
    public float introHoldSeconds = 0f;
    public float introFlySeconds = 3.5f;
    [Tooltip("Look-down angle for the opening fountain shot.")]
    public float introPitch = 30f;
    [Tooltip("Distance for the opening fountain shot.")]
    public float introDistance = 15f;
    public Transform introLookTarget;
    public Vector3 introLookPoint = new Vector3(0f, 3.3f, 3.4f);

    Vector3 _currentVelocity;
    float _orbitYaw;
    float _orbitPitch = 13f;
    bool _orbitInitialized;
    float _smoothedFollowDistance = -1f;

    bool _introPlaying;
    float _introElapsed;
    Vector3 _introStartPos;
    Quaternion _introStartRot;
    Vector3 _introStartLook;
    CatPlayerController _cat;

    public bool IsIntroPlaying => _introPlaying;
    public float OrbitYaw => _orbitYaw;
    public float OrbitPitch => _orbitPitch;

    /// <summary>Planar forward from orbit yaw (stable for WASD; ignores collision wobble).</summary>
    public Vector3 PlanarForward
    {
        get
        {
            float y = _orbitYaw * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(y), 0f, Mathf.Cos(y));
        }
    }

    /// <summary>Planar right from orbit yaw.</summary>
    public Vector3 PlanarRight => Vector3.Cross(Vector3.up, PlanarForward).normalized;

    void Start()
    {
        ResolveTarget();
        InitOrbitFromTarget();
        CacheCat();

        if (!playIntroOnStart || target == null)
        {
            FinishIntro(unlockControl: true);
            return;
        }

        // Hold the wide fountain shot until the title screen Start button.
        PrepareEstablishingShot();
        if (_cat != null)
            _cat.inputEnabled = false;

        if (!waitForExternalStart)
            BeginIntro();
    }

    /// <summary>Park the camera on the opening fountain framing without flying in yet.</summary>
    public void PrepareEstablishingShot()
    {
        ResolveTarget();
        InitOrbitFromTarget();
        CacheCat();

        _introStartLook = ResolveIntroLookPoint();
        float dist = Mathf.Max(1f, introDistance);
        float pitch = Mathf.Clamp(introPitch, 5f, 80f);
        _introStartPos = _introStartLook + Quaternion.Euler(pitch, 0f, 0f) * (Vector3.back * dist);
        _introStartPos.x = _introStartLook.x;
        transform.position = _introStartPos;
        transform.rotation = Quaternion.LookRotation(
            (_introStartLook - _introStartPos).normalized,
            Vector3.up);
        _introStartRot = transform.rotation;
        _introElapsed = 0f;
        _introPlaying = false;
        _currentVelocity = Vector3.zero;
    }

    /// <summary>Start the panorama → chase intro (called after START).</summary>
    public void BeginIntro()
    {
        ResolveTarget();
        if (target == null)
        {
            FinishIntro(unlockControl: true);
            return;
        }

        PrepareEstablishingShot();
        _introElapsed = 0f;
        _introPlaying = true;
        if (_cat != null)
            _cat.inputEnabled = false;
    }

    void LateUpdate()
    {
        ResolveTarget();
        if (target == null)
            return;

        // Title screen: keep the establishing shot frozen.
        if (waitForExternalStart && !_introPlaying &&
            GameManager.Instance != null &&
            GameManager.Instance.CurrentPhase == GameManager.Phase.Title)
        {
            transform.position = _introStartPos;
            transform.rotation = _introStartRot;
            return;
        }

        if (_introPlaying)
        {
            UpdateIntro();
            return;
        }

        UpdateOrbitInput();
        UpdateChase();
    }

    void CacheCat()
    {
        if (target == null)
            return;
        _cat = target.GetComponent<CatPlayerController>();
        if (_cat == null)
            _cat = target.GetComponentInParent<CatPlayerController>();
    }

    void UpdateOrbitInput()
    {
        if (!allowOrbitInput)
            return;
        if (_cat != null && !_cat.inputEnabled)
            return;

        float yawInput = 0f;
        float pitchInput = 0f;
        if (Input.GetKey(KeyCode.LeftArrow))
            yawInput -= 1f;
        if (Input.GetKey(KeyCode.RightArrow))
            yawInput += 1f;
        if (Input.GetKey(KeyCode.UpArrow))
            pitchInput -= 1f;
        if (Input.GetKey(KeyCode.DownArrow))
            pitchInput += 1f;

        if (Mathf.Abs(yawInput) > 0.01f)
            _orbitYaw += yawInput * yawSpeed * Time.deltaTime;
        if (Mathf.Abs(pitchInput) > 0.01f)
            _orbitPitch += pitchInput * pitchSpeed * Time.deltaTime;

        _orbitPitch = Mathf.Clamp(_orbitPitch, minPitch, maxPitch);
    }

    void UpdateIntro()
    {
        _introElapsed += Time.deltaTime;
        float hold = Mathf.Max(0f, introHoldSeconds);
        float fly = Mathf.Max(0.05f, introFlySeconds);

        Vector3 endPos = GetDesiredChasePosition();
        Vector3 endLook = target.position + Vector3.up * lookHeight;
        Quaternion endRot = Quaternion.LookRotation(
            (endLook - endPos).normalized,
            Vector3.up);

        if (_introElapsed <= hold)
        {
            transform.position = _introStartPos;
            transform.rotation = _introStartRot;
            return;
        }

        float t = Mathf.Clamp01((_introElapsed - hold) / fly);
        float eased = t * t * (3f - 2f * t);

        Vector3 look = Vector3.Lerp(_introStartLook, endLook, eased);
        Vector3 pos = Vector3.Lerp(_introStartPos, endPos, eased);
        // Keep fly path on the look-target X so the plaza does not drift sideways.
        pos.x = Mathf.Lerp(_introStartLook.x, endLook.x, eased);
        transform.position = pos;

        Vector3 toLook = look - pos;
        if (toLook.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(toLook.normalized, Vector3.up);
        else
            transform.rotation = Quaternion.Slerp(_introStartRot, endRot, eased);

        if (t >= 1f)
            FinishIntro(unlockControl: true);
    }

    void UpdateChase()
    {
        EnsureCameraNearClip();
        Vector3 lookPoint = target.position + Vector3.up * lookHeight;
        Vector3 desiredPos = GetDesiredChasePosition();

        float desiredDist = Vector3.Distance(lookPoint, desiredPos);
        float currentDist = Vector3.Distance(lookPoint, transform.position);
        // Pull in faster than we push out so walls stay covered without hard snap flicker.
        float damp = desiredDist + 0.01f < currentDist
            ? 1f / Mathf.Max(followSpeed * 2.5f, 0.01f)
            : 1f / Mathf.Max(followSpeed, 0.01f);

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPos,
            ref _currentVelocity,
            damp);

        Vector3 toLook = lookPoint - transform.position;
        if (toLook.sqrMagnitude < 0.0001f)
            return;

        // Direct look-at avoids rotation lag fighting position follow (a common shake source).
        transform.rotation = Quaternion.LookRotation(toLook.normalized, Vector3.up);
    }

    Vector3 GetDesiredChasePosition()
    {
        InitOrbitFromTarget();
        _orbitPitch = Mathf.Clamp(_orbitPitch, minPitch, maxPitch);

        float idealDist = distance > 0.01f ? distance : Mathf.Max(0.01f, offset.magnitude);
        Vector3 lookPoint = target.position + Vector3.up * lookHeight;
        Quaternion orbitRot = Quaternion.Euler(_orbitPitch, _orbitYaw, 0f);
        Vector3 direction = orbitRot * Vector3.back;
        Vector3 ideal = lookPoint + direction * idealDist;

        float blockedDist = ProbeBlockedDistance(lookPoint, ideal, idealDist);
        float targetDist = Mathf.Min(idealDist, blockedDist);

        if (_smoothedFollowDistance < 0f)
            _smoothedFollowDistance = targetDist;

        // Hysteresis: snap in toward walls, ease back out slowly to kill raycast flicker.
        if (targetDist < _smoothedFollowDistance - 0.001f)
            _smoothedFollowDistance = Mathf.Lerp(_smoothedFollowDistance, targetDist, 1f - Mathf.Exp(-28f * Time.deltaTime));
        else
            _smoothedFollowDistance = Mathf.MoveTowards(
                _smoothedFollowDistance,
                targetDist,
                2.5f * Time.deltaTime);

        return lookPoint + direction * _smoothedFollowDistance;
    }

    float ProbeBlockedDistance(Vector3 lookPoint, Vector3 desired, float idealDist)
    {
        Vector3 offsetFromLook = desired - lookPoint;
        if (offsetFromLook.sqrMagnitude < 0.0001f)
            return idealDist;

        Vector3 direction = offsetFromLook.normalized;
        float minDist = Mathf.Clamp(minCollisionDistance, 0.05f, idealDist);
        float padding = Mathf.Max(0.05f, collisionPadding);
        float probe = Mathf.Max(0.05f, probeRadius);

        // Non-convex MeshColliders ignore SphereCast — use Raycasts.
        Vector3 right = Vector3.Cross(direction, Vector3.up);
        if (right.sqrMagnitude < 0.0001f)
            right = Vector3.Cross(direction, Vector3.right);
        right.Normalize();
        Vector3 up = Vector3.Cross(right, direction).normalized;

        Vector3[] origins =
        {
            lookPoint,
            lookPoint + right * probe,
            lookPoint - right * probe,
            lookPoint + up * probe,
            lookPoint - up * probe,
        };

        float blockedDist = idealDist;
        bool blocked = false;
        for (int i = 0; i < origins.Length; i++)
        {
            Vector3 origin = origins[i];
            Vector3 toDesired = desired - origin;
            float castLen = toDesired.magnitude;
            if (castLen < 0.001f)
                continue;
            Vector3 castDir = toDesired / castLen;

            RaycastHit[] hits = Physics.RaycastAll(
                origin,
                castDir,
                castLen,
                collisionLayers,
                QueryTriggerInteraction.Ignore);

            for (int h = 0; h < hits.Length; h++)
            {
                RaycastHit hit = hits[h];
                if (IsOwnedByTarget(hit.collider))
                    continue;

                float along = Vector3.Dot(hit.point - lookPoint, direction);
                if (along < blockedDist)
                {
                    blockedDist = along;
                    blocked = true;
                }
            }
        }

        if (!blocked)
            return idealDist;

        return Mathf.Max(minDist, blockedDist - padding);
    }

    void EnsureCameraNearClip()
    {
        Camera cam = GetComponent<Camera>();
        if (cam != null && cam.nearClipPlane > cameraNearClip)
            cam.nearClipPlane = cameraNearClip;
    }

    bool IsOwnedByTarget(Collider col)
    {
        if (col == null || target == null)
            return false;
        Transform t = col.transform;
        return t == target || t.IsChildOf(target);
    }

    void InitOrbitFromTarget()
    {
        if (_orbitInitialized || target == null)
            return;

        // Face the same way as the cat so the opening chase is behind it, on center.
        _orbitYaw = target.eulerAngles.y;
        if (distance <= 0.01f)
            distance = Mathf.Max(0.01f, offset.magnitude);
        _orbitPitch = Mathf.Clamp(defaultPitch, minPitch, maxPitch);
        _orbitInitialized = true;
    }

    void FinishIntro(bool unlockControl)
    {
        _introPlaying = false;
        InitOrbitFromTarget();
        _currentVelocity = Vector3.zero;
        _smoothedFollowDistance = -1f;
        // Snap into chase framing so the new angle is obvious immediately.
        if (target != null)
        {
            Vector3 lookPoint = target.position + Vector3.up * lookHeight;
            transform.position = GetDesiredChasePosition();
            Vector3 toLook = lookPoint - transform.position;
            if (toLook.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(toLook.normalized, Vector3.up);
        }

        if (unlockControl)
        {
            if (_cat == null && target != null)
            {
                _cat = target.GetComponent<CatPlayerController>();
                if (_cat == null)
                    _cat = target.GetComponentInParent<CatPlayerController>();
            }
            if (_cat != null)
                _cat.inputEnabled = true;
        }
    }

    Vector3 ResolveIntroLookPoint()
    {
        if (introLookTarget != null)
        {
            Renderer[] aimed = introLookTarget.GetComponentsInChildren<Renderer>();
            if (aimed != null && aimed.Length > 0)
                return BoundsCenter(aimed);
            return introLookTarget.position + Vector3.up * 1.2f;
        }

        GameObject fountain = GameObject.Find("Yuet_Ming_Fountain");
        if (fountain != null)
        {
            // Center on the red brick plaza so the whole stage sits in the middle of the screen.
            Transform ground = FindChildRecursive(fountain.transform, "WB_Ground");
            if (ground != null)
            {
                Renderer groundRend = ground.GetComponent<Renderer>();
                if (groundRend != null)
                    return groundRend.bounds.center;
            }

            Renderer[] rends = fountain.GetComponentsInChildren<Renderer>();
            if (rends != null && rends.Length > 0)
                return BoundsCenter(rends);
            return fountain.transform.position + Vector3.up * 1.5f;
        }

        return introLookPoint;
    }

    static Transform FindChildRecursive(Transform root, string name)
    {
        if (root.name == name)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChildRecursive(root.GetChild(i), name);
            if (found != null)
                return found;
        }
        return null;
    }

    static Vector3 BoundsCenter(Renderer[] rends)
    {
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++)
            b.Encapsulate(rends[i].bounds);
        return b.center;
    }

    void ResolveTarget()
    {
        if (target != null)
            return;

        CatPlayerController cat = FindObjectOfType<CatPlayerController>();
        if (cat != null)
            target = cat.transform;
    }
}
