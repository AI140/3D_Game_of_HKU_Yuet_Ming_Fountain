using UnityEngine;

/// <summary>
/// Marks a scavenger-hunt collectible. Register automatically with GameManager.
/// </summary>
public class FindableItem : MonoBehaviour
{
    [Tooltip("Display name used in prompts / debug.")]
    public string displayName = "Item";

    [Tooltip("World-space point used for distance and visibility checks.")]
    public Transform focusPoint;

    public bool IsFound { get; private set; }

    public Vector3 FocusWorldPosition
    {
        get
        {
            if (focusPoint != null)
                return focusPoint.position;
            Renderer rend = GetComponentInChildren<Renderer>();
            if (rend != null)
                return rend.bounds.center;
            return transform.position;
        }
    }

    void OnEnable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.RegisterItem(this);
    }

    void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.RegisterItem(this);
    }

    void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.UnregisterItem(this);
    }

    public void MarkFound()
    {
        IsFound = true;
    }

    public void ResetFound()
    {
        IsFound = false;
    }
}
