using System.Collections;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Yellow bag: first Q tips once onto its side; later Q only slides it on the ground (no more flips).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[ExecuteAlways]
[DefaultExecutionOrder(-50)]
public class KnockableProp : MonoBehaviour
{
    [Header("Physics")]
    public float mass = 3f;
    public float drag = 1f;
    public float angularDrag = 1f;

    [Header("Tip (Q) — upright only")]
    public float tipSlide = 0.45f;
    public float tipAngle = 90f;
    public float tipDuration = 0.2f;
    [Tooltip("If |dot(up, worldUp)| falls below this, treat as already lying down.")]
    [Range(0.1f, 0.9f)]
    public float lyingDotThreshold = 0.45f;

    [Header("After tipped — slide only, never rotate")]
    public float shoveDistance = 1.2f;
    public float shoveDuration = 0.15f;
    public float minBlockHeight = 0.85f;

    Rigidbody _body;
    BoxCollider _blockBox;
    bool _tipping;
    bool _tipped;
    bool _shoving;

    public bool IsTipped => _tipped;

    void OnEnable()
    {
        _body = GetComponent<Rigidbody>();
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorApplication.delayCall -= EditorAlignOnce;
            EditorApplication.delayCall += EditorAlignOnce;
            return;
        }
#endif
    }

#if UNITY_EDITOR
    void EditorAlignOnce()
    {
        if (this == null || Application.isPlaying)
            return;
        _body = GetComponent<Rigidbody>();
        PutOnGround();
    }
#endif

    void Awake()
    {
        if (!Application.isPlaying)
            return;

        _body = GetComponent<Rigidbody>();
        if (_body == null)
            _body = gameObject.AddComponent<Rigidbody>();

        SetupCollider();
        SetupRigidbody();
    }

    void Start()
    {
        if (!Application.isPlaying)
            return;

        PutOnGround();
        SetupCollider();
    }

    void FixedUpdate()
    {
        if (!Application.isPlaying || _tipping || _shoving || _tipped || _body == null)
            return;

        // Walk-bump physics can tip the bag without going through TipRoutine —
        // lock that pose so a later Q only slides, never flips again.
        if (IsLyingDown())
            LockAsTipped();
    }

    bool IsLyingDown()
    {
        return Mathf.Abs(Vector3.Dot(transform.up, Vector3.up)) < lyingDotThreshold;
    }

    void LockAsTipped()
    {
        if (_tipped)
            return;

        ClearMotion();
        _body.isKinematic = true;
        _body.constraints = RigidbodyConstraints.FreezeAll;
        PutOnGround();
        SyncBodyTransform();
        _tipped = true;
        FitTippedBlockBox();
    }

    void SetupCollider()
    {
        foreach (MeshCollider mc in GetComponentsInChildren<MeshCollider>(true))
        {
            mc.enabled = false;
            Destroy(mc);
        }

        MeshFilter mf = GetComponentInChildren<MeshFilter>();
        _blockBox = GetComponent<BoxCollider>();
        if (_blockBox == null)
            _blockBox = gameObject.AddComponent<BoxCollider>();

        if (mf != null && mf.sharedMesh != null && !_tipped)
        {
            Bounds lb = mf.sharedMesh.bounds;
            Transform mt = mf.transform;
            Vector3 worldCenter = mt.TransformPoint(lb.center);
            Vector3 worldSize = Vector3.Scale(lb.size, AbsVec(mt.lossyScale));
            Vector3 localCenter = transform.InverseTransformPoint(worldCenter);
            Vector3 lossy = AbsVec(transform.lossyScale);
            Vector3 localSize = new Vector3(
                worldSize.x / Mathf.Max(1e-4f, lossy.x),
                worldSize.y / Mathf.Max(1e-4f, lossy.y),
                worldSize.z / Mathf.Max(1e-4f, lossy.z));
            _blockBox.center = localCenter;
            _blockBox.size = Vector3.Max(localSize, Vector3.one * 0.05f);
        }

        _blockBox.enabled = true;
        _blockBox.isTrigger = false;

        Transform proxy = transform.Find("_BlockProxy");
        if (proxy != null)
            proxy.gameObject.SetActive(_tipped);
    }

    void FitTippedBlockBox()
    {
        Physics.SyncTransforms();
        Bounds world = GetRendererBounds();
        float height = Mathf.Max(world.size.y, minBlockHeight);
        Vector3 worldCenter = world.center;
        worldCenter.y = world.min.y + height * 0.5f;
        Vector3 worldSize = new Vector3(
            Mathf.Max(world.size.x, 0.4f) * 1.08f,
            height,
            Mathf.Max(world.size.z, 0.4f) * 1.08f);

        Transform proxy = transform.Find("_BlockProxy");
        if (proxy == null)
        {
            var go = new GameObject("_BlockProxy");
            proxy = go.transform;
            proxy.SetParent(transform, false);
            proxy.gameObject.AddComponent<BoxCollider>();
        }

        proxy.gameObject.SetActive(true);
        proxy.position = worldCenter;
        proxy.rotation = Quaternion.identity;
        proxy.localScale = Vector3.one;

        _blockBox = proxy.GetComponent<BoxCollider>();
        Vector3 lossy = AbsVec(proxy.lossyScale);
        _blockBox.center = Vector3.zero;
        _blockBox.size = new Vector3(
            worldSize.x / Mathf.Max(1e-4f, lossy.x),
            worldSize.y / Mathf.Max(1e-4f, lossy.y),
            worldSize.z / Mathf.Max(1e-4f, lossy.z));
        _blockBox.enabled = true;
        _blockBox.isTrigger = false;

        BoxCollider rootBox = GetComponent<BoxCollider>();
        if (rootBox != null && rootBox != _blockBox)
            rootBox.enabled = false;
    }

    static Vector3 AbsVec(Vector3 v)
    {
        return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }

    void SetupRigidbody()
    {
        _body.mass = mass;
        _body.drag = drag;
        _body.angularDrag = angularDrag;
        _body.useGravity = true;
        _body.isKinematic = false;
        _body.interpolation = RigidbodyInterpolation.Interpolate;
        _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // Freeze all rotation while upright so walk bumps slide/push without tumbling;
        // the scripted TipRoutine is the only way to tip.
        _body.constraints = RigidbodyConstraints.FreezeRotation;
        ClearMotion();
        _body.WakeUp();
    }

    void ClearMotion()
    {
        if (_body == null || _body.isKinematic)
            return;
        _body.velocity = Vector3.zero;
        _body.angularVelocity = Vector3.zero;
    }

    void SyncBodyTransform()
    {
        if (_body == null)
            return;
        _body.position = transform.position;
        _body.rotation = transform.rotation;
        ClearMotion();
    }

    public void PutOnGround()
    {
        Physics.SyncTransforms();
        float groundY = 0f;
        GameObject ground = GameObject.Find("CatGround");
        if (ground != null)
        {
            Collider gc = ground.GetComponent<Collider>();
            groundY = gc != null ? gc.bounds.max.y : ground.transform.position.y;
        }

        Bounds b = GetRendererBounds();
        float delta = groundY - b.min.y;
        if (Mathf.Abs(delta) < 0.0001f)
            return;

        Vector3 p = transform.position;
        p.y += delta;
        transform.position = p;
        if (_body != null)
            SyncBodyTransform();
    }

    public void ReceiveHit(Vector3 worldForce, Vector3 hitPoint, float strength = 1f)
    {
        if (_tipping || _shoving || _body == null)
            return;

        Vector3 slide = worldForce;
        slide.y = 0f;
        if (slide.sqrMagnitude < 0.0001f)
            return;

        if (_tipped || IsLyingDown())
        {
            if (!_tipped)
                LockAsTipped();

            transform.position += slide.normalized * Mathf.Clamp(slide.magnitude * 0.15f, 0.02f, 0.08f);
            PutOnGround();
            FitTippedBlockBox();
            return;
        }

        if (_body.isKinematic)
            return;

        // Upright: planar push only (rotation frozen) — bag slides, does not tumble from walking.
        Vector3 f = worldForce * Mathf.Clamp(strength, 0.2f, 1.2f);
        f.y = 0f;
        if (f.magnitude > 5f)
            f = f.normalized * 5f;
        _body.WakeUp();
        _body.AddForce(f, ForceMode.Impulse);
    }

    /// <summary>
    /// Upright → tip once onto the side. Already down → slide only (keep current rotation).
    /// </summary>
    public void KnockOver(Vector3 awayDirection)
    {
        if (!Application.isPlaying || _tipping || _shoving || _body == null)
            return;

        awayDirection.y = 0f;
        if (awayDirection.sqrMagnitude < 0.0001f)
            awayDirection = transform.forward;
        awayDirection.Normalize();

        StopAllCoroutines();

        if (_tipped || IsLyingDown())
        {
            if (!_tipped)
                LockAsTipped();
            StartCoroutine(ShoveRoutine(awayDirection));
            return;
        }

        StartCoroutine(TipRoutine(awayDirection));
    }

    IEnumerator TipRoutine(Vector3 away)
    {
        _tipping = true;
        ClearMotion();
        _body.isKinematic = true;
        // Allow scripted rotation while tipping.
        _body.constraints = RigidbodyConstraints.None;

        Vector3 axis = Vector3.Cross(Vector3.up, away);
        if (axis.sqrMagnitude < 0.0001f)
            axis = transform.right;
        axis.Normalize();

        Quaternion startRot = transform.rotation;
        Quaternion endRot = Quaternion.AngleAxis(tipAngle, axis) * startRot;
        Vector3 startPos = transform.position;

        float t = 0f;
        while (t < tipDuration)
        {
            t += Time.deltaTime;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / tipDuration));
            transform.rotation = Quaternion.Slerp(startRot, endRot, u);
            transform.position = startPos + away * (tipSlide * u);
            PutOnGround();
            yield return null;
        }

        transform.rotation = endRot;
        transform.position += away * 0.35f;
        PutOnGround();
        SyncBodyTransform();
        _body.isKinematic = true;
        _body.constraints = RigidbodyConstraints.FreezeAll;

        _tipped = true;
        FitTippedBlockBox();
        SeparateFromCharacters(away);

        _tipping = false;
    }

    IEnumerator ShoveRoutine(Vector3 away)
    {
        _shoving = true;
        ClearMotion();
        _body.isKinematic = true;
        _body.constraints = RigidbodyConstraints.FreezeAll;

        // Keep the fallen pose exactly — only translate on the ground plane.
        Quaternion frozenRot = transform.rotation;
        Vector3 start = transform.position;
        Vector3 end = start + away * shoveDistance;

        float t = 0f;
        while (t < shoveDuration)
        {
            t += Time.deltaTime;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / shoveDuration));
            transform.SetPositionAndRotation(Vector3.Lerp(start, end, u), frozenRot);
            PutOnGround();
            transform.rotation = frozenRot;
            yield return null;
        }

        transform.SetPositionAndRotation(end, frozenRot);
        PutOnGround();
        transform.rotation = frozenRot;
        SyncBodyTransform();
        FitTippedBlockBox();
        SeparateFromCharacters(away);

        _shoving = false;
    }

    void SeparateFromCharacters(Vector3 preferAway)
    {
        Physics.SyncTransforms();
        if (_blockBox == null || !_blockBox.enabled)
            return;

        Quaternion keepRot = transform.rotation;
        CharacterController[] cats = Object.FindObjectsOfType<CharacterController>();
        foreach (CharacterController cc in cats)
        {
            if (cc == null || !cc.enabled)
                continue;

            Collider catCol = cc;
            if (Physics.ComputePenetration(
                    _blockBox, _blockBox.transform.position, _blockBox.transform.rotation,
                    catCol, catCol.transform.position, catCol.transform.rotation,
                    out Vector3 dir, out float dist))
            {
                Vector3 push = dir * (dist + 0.05f);
                push.y = 0f;
                if (push.sqrMagnitude < 1e-6f)
                    push = preferAway * (dist + 0.05f);
                transform.position += push;
                transform.rotation = keepRot;
                PutOnGround();
                transform.rotation = keepRot;
                SyncBodyTransform();
                FitTippedBlockBox();
            }
        }
    }

    Bounds GetRendererBounds()
    {
        Renderer[] rs = GetComponentsInChildren<Renderer>(true);
        Bounds? combined = null;
        foreach (Renderer r in rs)
        {
            if (r == null || r.gameObject.name == "_BlockProxy")
                continue;
            if (combined == null)
                combined = r.bounds;
            else
            {
                Bounds b = combined.Value;
                b.Encapsulate(r.bounds);
                combined = b;
            }
        }
        return combined ?? new Bounds(transform.position, Vector3.one * 0.5f);
    }
}
