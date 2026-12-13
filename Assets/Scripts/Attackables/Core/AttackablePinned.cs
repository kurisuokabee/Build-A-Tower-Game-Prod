
using UnityEngine;

public class AttackablePinned : MonoBehaviour
{
    public bool IsPinned { get; private set; }

    private Transform anchor;
    private Vector3 anchorOffset;

    private void Awake()
    {
        enabled = false;
    }

    public void PinTo(Transform newAnchor)
    {
        if (newAnchor == null)
            return;

        anchor = newAnchor;
        anchorOffset = transform.position - anchor.position;

        IsPinned = true;
        enabled = true;
    }

    private void LateUpdate()
    {
        if (!IsPinned)
        {
            enabled = false;
            return;
        }

        if (anchor == null || !anchor.gameObject.activeInHierarchy)
        {
            Unpin();
            return;
        }

        transform.position = anchor.position + anchorOffset;
    }

    public void Unpin()
    {
        anchor = null;
        IsPinned = false;
        enabled = false;
    }

    private void OnDisable()
    {
        anchor = null;
        IsPinned = false;
        enabled = false;
    }
}
