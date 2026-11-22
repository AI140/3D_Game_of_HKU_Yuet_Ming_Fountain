using UnityEngine;

/// <summary>
/// Dual-stick style on keyboard:
/// WASD = move relative to the camera (cat turns to face move dir).
/// Arrow keys = orbit camera (handled by CatGameCamera).
/// Space = soft paw touch (Caress), Q = Attack, E = Scratching.
/// </summary>
[RequireComponent(typeof(Animator))]
public class CatPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 1.4f;
    [Tooltip("Degrees per second when turning to face the walk direction.")]
    public float turnSpeed = 200f;
    public CharacterController characterController;
    public bool useGravity = true;
    [Tooltip("Move relative to camera facing (recommended with orbit camera).")]
    public bool cameraRelative = true;
    [Tooltip("Set false during the opening camera intro so the player cannot move yet.")]
    public bool inputEnabled = true;

    [Header("Playable Bounds (red brick floor)")]
    [Tooltip("Clamp movement to the Yuet Ming Fountain red brick (WB_Ground).")]
    public bool clampToPlayableArea = true;
    [Tooltip("Optional area root with Corner_Min / Corner_Max children.")]
    public Transform playableArea;
    [Tooltip("World-space XZ min if playableArea is unset (matches WB_Ground).")]
    public Vector2 boundsMinXZ = new Vector2(-16f, -11f);
    [Tooltip("World-space XZ max if playableArea is unset (matches WB_Ground).")]
    public Vector2 boundsMaxXZ = new Vector2(16f, 11f);
    [Tooltip("Inset from brick edge so the cat does not hang off.")]
    public float boundsPadding = 0.35f;

    [Header("Animation")]
    public string moveParam = "MoveZ";
    public string caressParam = "Push";
    public string attackParam = "Attack";
    public string scratchParam = "Scratch";
    public string actionStateTag = "Action";

    [Header("Action Interaction (Caress / Attack hit)")]
    public float pushRange = 4f;
    public float pushRadius = 2.2f;
    public float caressForce = 3f;
    public float attackForce = 8f;
    public float attackTorque = 1.5f;
    public LayerMask pushLayers = ~0;
    [Range(0.05f, 0.95f)]
    public float hitNormalizedTime = 0.2f;

    [Header("Walk Bump (CharacterController → Rigidbody)")]
    public float walkPushForce = 18f;
    public float walkPushUp = 1.2f;

    Animator _animator;
    bool _impulseSent;
    float _pendingForce;
    float _verticalSpeed;

    void Awake()
    {
        _animator = GetComponent<Animator>();
        if (_animator == null)
            _animator = GetComponentInChildren<Animator>(true);

        if (_animator != null)
        {
            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _animator.enabled = true;
        }

        if (characterController == null)
            characterController = GetComponent<CharacterController>();

        if (playableArea == null)
        {
            GameObject area = GameObject.Find("PlayableArea_YueMingFountain");
            if (area != null)
                playableArea = area.transform;
        }

        FitCharacterControllerToMesh();
    }

    void FitCharacterControllerToMesh()
    {
        if (characterController == null)
            return;

        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend == null)
            return;

        Bounds b = rend.bounds;
        Vector3 scale = transform.lossyScale;
        float sx = Mathf.Max(0.001f, Mathf.Abs(scale.x));
        float sy = Mathf.Max(0.001f, Mathf.Abs(scale.y));
        float sz = Mathf.Max(0.001f, Mathf.Abs(scale.z));

        float height = Mathf.Max(0.5f, b.size.y / sy);
        float radius = Mathf.Clamp(
            Mathf.Max(b.size.x / sx, b.size.z / sz) * 0.22f,
            0.08f,
            height * 0.45f);

        characterController.height = height;
        characterController.radius = radius;
        characterController.center = new Vector3(0f, height * 0.5f, 0f);
        characterController.skinWidth = Mathf.Min(0.08f, radius * 0.3f);
        // High enough to climb fountain stair risers; bags are still blocked as walls by height.
        characterController.stepOffset = Mathf.Min(0.4f, height * 0.7f);
        characterController.slopeLimit = 50f;
        characterController.enabled = true;
    }

    void Update()
    {
        if (!inputEnabled)
        {
            if (_animator != null)
                _animator.SetFloat(moveParam, 0f);
            if (useGravity && characterController != null && characterController.enabled)
                ApplyGravityOnly();
            return;
        }

        bool inAction = _animator != null && IsInActionState();
        if (!inAction)
        {
            _impulseSent = false;
            _pendingForce = 0f;
        }

        // WASD only — arrows are reserved for camera orbit.
        Vector3 input = Vector3.zero;
        if (!inAction)
        {
            if (Input.GetKey(KeyCode.W))
                input.z += 1f;
            if (Input.GetKey(KeyCode.S))
                input.z -= 1f;
            if (Input.GetKey(KeyCode.D))
                input.x += 1f;
            if (Input.GetKey(KeyCode.A))
                input.x -= 1f;
        }
        else if (HasMoveKey())
        {
            // Cancel action if player starts walking.
            inAction = false;
            if (_animator != null)
            {
                _animator.ResetTrigger(caressParam);
                _animator.ResetTrigger(attackParam);
                _animator.ResetTrigger(scratchParam);
            }
        }

        bool moving = input.sqrMagnitude > 0.01f;
        if (moving)
            input.Normalize();

        if (_animator != null)
        {
            _animator.SetFloat(moveParam, moving ? 1f : 0f);

            if (!inAction)
            {
                if (Input.GetKeyDown(KeyCode.Space))
                    FireAction(caressParam, caressForce);
                else if (Input.GetKeyDown(KeyCode.Q))
                    FireAction(attackParam, attackForce);
                else if (Input.GetKeyDown(KeyCode.E))
                    FireAction(scratchParam, 0f);
            }

            if (inAction && _pendingForce > 0f)
                TryApplyImpulse();
        }

        if (!moving)
        {
            if (useGravity && characterController != null && characterController.enabled)
                ApplyGravityOnly();
            return;
        }

        Vector3 worldDir = GetCameraRelativeMoveDirection(input);
        if (worldDir.sqrMagnitude < 0.01f)
        {
            if (useGravity && characterController != null && characterController.enabled)
                ApplyGravityOnly();
            return;
        }

        Quaternion targetRot = Quaternion.LookRotation(worldDir, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRot,
            turnSpeed * Time.deltaTime);

        MoveDelta(worldDir * (walkSpeed * Time.deltaTime));
    }

    Vector3 GetCameraRelativeMoveDirection(Vector3 input)
    {
        Vector3 forward = Vector3.forward;
        Vector3 right = Vector3.right;

        if (cameraRelative)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                forward = cam.transform.forward;
                right = cam.transform.right;
                forward.y = 0f;
                right.y = 0f;
                if (forward.sqrMagnitude > 0.001f)
                    forward.Normalize();
                else
                    forward = Vector3.forward;
                if (right.sqrMagnitude > 0.001f)
                    right.Normalize();
                else
                    right = Vector3.right;
            }
        }

        Vector3 dir = forward * input.z + right * input.x;
        dir.y = 0f;
        return dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.zero;
    }

    void FireAction(string trigger, float force)
    {
        _animator.SetTrigger(trigger);
        _impulseSent = false;
        _pendingForce = force;
    }

    static bool HasMoveKey()
    {
        return Input.GetKey(KeyCode.W) ||
               Input.GetKey(KeyCode.S) ||
               Input.GetKey(KeyCode.A) ||
               Input.GetKey(KeyCode.D);
    }

    void MoveDelta(Vector3 delta)
    {
        if (characterController != null && characterController.enabled)
        {
            Vector3 before = transform.position;
            Vector3 motion = delta;
            if (useGravity)
            {
                if (characterController.isGrounded && _verticalSpeed < 0f)
                    _verticalSpeed = -1f;
                else
                    _verticalSpeed += Physics.gravity.y * Time.deltaTime;
                motion.y = _verticalSpeed * Time.deltaTime;
            }

            characterController.Move(motion);

            Vector3 planar = transform.position - before;
            planar.y = 0f;
            if (planar.sqrMagnitude < 0.000001f && delta.sqrMagnitude > 0.000001f)
                transform.position += delta;

            ClampToPlayableBounds();
        }
        else
        {
            transform.position += delta;
            ClampToPlayableBounds();
        }
    }

    void ClampToPlayableBounds()
    {
        if (!clampToPlayableArea)
            return;

        Vector2 min = boundsMinXZ;
        Vector2 max = boundsMaxXZ;
        if (playableArea != null)
        {
            Transform cMin = playableArea.Find("Corner_Min");
            Transform cMax = playableArea.Find("Corner_Max");
            if (cMin != null && cMax != null)
            {
                Vector3 a = cMin.position;
                Vector3 b = cMax.position;
                min = new Vector2(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z));
                max = new Vector2(Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
            }
        }

        float pad = Mathf.Max(0f, boundsPadding);
        min.x += pad;
        min.y += pad;
        max.x -= pad;
        max.y -= pad;
        if (min.x > max.x || min.y > max.y)
            return;

        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, min.x, max.x);
        p.z = Mathf.Clamp(p.z, min.y, max.y);
        if ((p - transform.position).sqrMagnitude > 0.0000001f)
            transform.position = p;
    }

    void ApplyGravityOnly()
    {
        if (characterController.isGrounded && _verticalSpeed < 0f)
            _verticalSpeed = -1f;
        else
            _verticalSpeed += Physics.gravity.y * Time.deltaTime;

        characterController.Move(new Vector3(0f, _verticalSpeed, 0f) * Time.deltaTime);
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Vector3 dir = hit.moveDirection;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f)
        {
            dir = hit.point - transform.position;
            dir.y = 0f;
        }
        if (dir.sqrMagnitude < 0.0001f)
            return;

        dir.Normalize();
        Vector3 force = (dir * walkPushForce + Vector3.up * walkPushUp) * Time.deltaTime;

        KnockableProp prop = hit.collider.GetComponentInParent<KnockableProp>();
        if (prop != null)
        {
            Bounds bagBounds = hit.collider.bounds;
            Vector3 tipPoint = hit.point;
            tipPoint.y = bagBounds.min.y + bagBounds.size.y * 0.7f;
            prop.ReceiveHit(force, tipPoint, 1.15f);
            return;
        }

        Rigidbody body = hit.collider.attachedRigidbody;
        if (body == null || body.isKinematic)
            return;
        body.AddForce(dir * walkPushForce, ForceMode.Force);
    }

    void TryApplyImpulse()
    {
        if (_impulseSent || _animator == null || _pendingForce <= 0f)
            return;

        AnimatorStateInfo info = _animator.GetCurrentAnimatorStateInfo(0);
        if (!info.IsTag(actionStateTag))
            return;
        if (info.normalizedTime < hitNormalizedTime)
            return;

        _impulseSent = true;

        float scale = Mathf.Max(1f, transform.lossyScale.x);
        float range = pushRange * (0.5f + scale * 0.12f);
        float radius = pushRadius * (0.5f + scale * 0.12f);

        Vector3 origin = transform.position + Vector3.up * Mathf.Max(0.8f, scale * 0.15f);
        Vector3 center = origin + transform.forward * (range * 0.55f);
        Collider[] hits = Physics.OverlapSphere(
            center,
            radius,
            pushLayers,
            QueryTriggerInteraction.Ignore);

        bool isHardAttack = _pendingForce >= attackForce * 0.85f;
        Vector3 force = transform.forward * _pendingForce + Vector3.up * (_pendingForce * 0.2f);
        bool hitProp = false;

        foreach (Collider hit in hits)
        {
            if (hit.transform.IsChildOf(transform))
                continue;

            KnockableProp prop = hit.GetComponentInParent<KnockableProp>();
            if (prop != null)
            {
                hitProp = true;
                if (isHardAttack)
                    prop.KnockOver(transform.forward);
                else
                {
                    Bounds b = hit.bounds;
                    Vector3 tipPoint = hit.ClosestPoint(origin);
                    tipPoint.y = b.min.y + b.size.y * 0.75f;
                    prop.ReceiveHit(force, tipPoint, 1.2f);
                }
                continue;
            }

            Rigidbody body = hit.attachedRigidbody;
            if (body == null || body.isKinematic)
                continue;
            body.AddForce(force, ForceMode.Impulse);
        }

        // Fallback: Q must tip / shove the nearest bag even if the overlap sphere barely misses.
        if (isHardAttack && !hitProp)
        {
            KnockableProp nearest = FindNearestKnockable(center, range + radius * 2f);
            if (nearest != null)
                nearest.KnockOver(transform.forward);
        }
    }

    KnockableProp FindNearestKnockable(Vector3 from, float maxDist)
    {
        KnockableProp[] props = Object.FindObjectsOfType<KnockableProp>();
        KnockableProp best = null;
        float bestDist = maxDist;
        foreach (KnockableProp prop in props)
        {
            if (prop == null)
                continue;
            float d = Vector3.Distance(from, prop.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = prop;
            }
        }
        return best;
    }

    bool IsInActionState()
    {
        AnimatorStateInfo current = _animator.GetCurrentAnimatorStateInfo(0);
        if (current.IsTag(actionStateTag))
            return true;

        return _animator.IsInTransition(0) &&
               _animator.GetNextAnimatorStateInfo(0).IsTag(actionStateTag);
    }
}
