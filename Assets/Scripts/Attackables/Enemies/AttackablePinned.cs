
using UnityEngine;

public class AttackablePinned : MonoBehaviour
{
    public bool IsPinned { get; private set; }

    private Transform anchor;
    private Vector3 anchorOffset;

    public void PinTo(Transform newAnchor)
    {
        if (newAnchor == null)
            return;

        anchor = newAnchor;
        anchorOffset = transform.position - anchor.position;

        IsPinned = true;
    }

    private void LateUpdate()
    {
        if (!IsPinned)
            return;

        if (anchor == null)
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
    }

    private void OnDisable()
    {
        anchor = null;
        IsPinned = false;
    }
}
