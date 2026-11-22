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

    [Header("Intro (panorama → chase)")]
    public bool playIntroOnStart = true;
    public float introHoldSeconds = 1.8f;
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

    bool _introPlaying;
    float _introElapsed;
    Vector3 _introStartPos;
    Quaternion _introStartRot;
    Vector3 _introStartLook;
    CatPlayerController _cat;

    public bool IsIntroPlaying => _introPlaying;
    public float OrbitYaw => _orbitYaw;
    public float OrbitPitch => _orbitPitch;

    void Start()
    {
        ResolveTarget();
        InitOrbitFromTarget();

        if (!playIntroOnStart || target == null)
        {
            FinishIntro(unlockControl: true);
            return;
        }

        _introStartLook = ResolveIntroLookPoint();
        // Build a centered establishing shot on the look target's X axis (south side).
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
        _introPlaying = true;
        _currentVelocity = Vector3.zero;

        _cat = target.GetComponent<CatPlayerController>();
        if (_cat == null)
            _cat = target.GetComponentInParent<CatPlayerController>();
        if (_cat != null)
            _cat.inputEnabled = false;
    }

    void LateUpdate()
    {
        ResolveTarget();
        if (target == null)
            return;

        if (_introPlaying)
        {
            UpdateIntro();
            return;
        }

        UpdateOrbitInput();
        UpdateChase();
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
        Vector3 desiredPos = GetDesiredChasePosition();

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPos,
            ref _currentVelocity,
            1f / Mathf.Max(followSpeed, 0.01f));

        Vector3 lookPoint = target.position + Vector3.up * lookHeight;
        Vector3 toLook = lookPoint - transform.position;
        if (toLook.sqrMagnitude < 0.0001f)
            return;

        Quaternion desiredRot = Quaternion.LookRotation(toLook, Vector3.up);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            desiredRot,
            1f - Mathf.Exp(-lookSpeed * Time.deltaTime));
    }

    Vector3 GetDesiredChasePosition()
    {
        InitOrbitFromTarget();
        _orbitPitch = Mathf.Clamp(_orbitPitch, minPitch, maxPitch);

        float dist = distance > 0.01f ? distance : Mathf.Max(0.01f, offset.magnitude);
        Vector3 lookPoint = target.position + Vector3.up * lookHeight;
        Quaternion orbitRot = Quaternion.Euler(_orbitPitch, _orbitYaw, 0f);
        return lookPoint + orbitRot * (Vector3.back * dist);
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
