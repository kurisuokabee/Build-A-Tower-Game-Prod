using UnityEngine;

public class ThundercloudEffect : MonoBehaviour
{
    [Header("Cloud Position")]
    [SerializeField] private Vector2 followOffset = new Vector2(0f, 1.5f);
    [SerializeField] private float followSpeed = 5f;

    [Header("Placement Ghost")]
    [SerializeField, Range(0f, 1f)]
    private float ghostAlpha = 0.4f;

    private static ThundercloudEffect activeSelectedCloud;

    private Transform followTarget;
    private Camera mainCamera;

    private bool canBeMoved;
    private bool isSelected;
    private bool selectedThisFrame;

    private GameObject ghostObject;
    private SpriteRenderer ghostRenderer;

    public void Initialize(
        Transform target,
        bool movable = false,
        bool followUntilPlaced = false)
    {
        followTarget = target;
        canBeMoved = movable;
        isSelected = false;
        selectedThisFrame = false;

        if (activeSelectedCloud == this)
            activeSelectedCloud = null;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (followTarget != null)
            transform.position = GetTargetPosition();

        if (canBeMoved)
        {
            if (!followUntilPlaced)
                followTarget = null;

            EnsureGhost();
        }
        else if (ghostObject != null)
        {
            ghostObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (activeSelectedCloud == this)
            activeSelectedCloud = null;

        followTarget = null;
        canBeMoved = false;
        isSelected = false;
        selectedThisFrame = false;

        if (ghostObject != null)
            ghostObject.SetActive(false);
    }

    private void Update()
    {
        if (!isSelected && followTarget != null)
        {
            Vector3 targetPosition = GetTargetPosition();

            transform.position = Vector3.Lerp(
                transform.position,
                targetPosition,
                followSpeed * Time.deltaTime
            );
        }

        if (!canBeMoved || !isSelected)
            return;

        UpdateGhostPosition();

        if (selectedThisFrame)
        {
            selectedThisFrame = false;
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            PlaceCloud();
        }
    }

    private void OnMouseDown()
    {
        if (!canBeMoved || isSelected || activeSelectedCloud != null)
            return;

        isSelected = true;
        selectedThisFrame = true;
        activeSelectedCloud = this;

        if (ghostObject != null)
            ghostObject.SetActive(true);
    }

    private void EnsureGhost()
    {
        if (ghostObject != null)
        {
            ghostObject.SetActive(false);
            return;
        }

        if (!TryGetComponent(out SpriteRenderer originalRenderer))
            return;

        ghostObject = new GameObject("Thundercloud Placement Ghost");

        ghostRenderer = ghostObject.AddComponent<SpriteRenderer>();

        ghostRenderer.sprite = originalRenderer.sprite;
        ghostRenderer.flipX = originalRenderer.flipX;
        ghostRenderer.flipY = originalRenderer.flipY;
        ghostRenderer.sortingLayerID = originalRenderer.sortingLayerID;
        ghostRenderer.sortingOrder = originalRenderer.sortingOrder + 1;

        Color ghostColor = originalRenderer.color;
        ghostColor.a = ghostAlpha;
        ghostRenderer.color = ghostColor;

        ghostObject.transform.localScale = transform.lossyScale;
        ghostObject.SetActive(false);
    }

    private void UpdateGhostPosition()
    {
        if (ghostObject == null)
            return;

        ghostObject.transform.position = GetMouseWorldPosition();
    }

    private void PlaceCloud()
    {
        if (ghostObject != null)
        {
            transform.position = ghostObject.transform.position;
            ghostObject.SetActive(false);
        }

        followTarget = null;
        isSelected = false;

        if (activeSelectedCloud == this)
            activeSelectedCloud = null;
    }

    private Vector3 GetMouseWorldPosition()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return transform.position;

        Vector3 mousePosition = Input.mousePosition;

        mousePosition.z = Mathf.Abs(
            mainCamera.transform.position.z - transform.position.z
        );

        Vector3 worldPosition =
            mainCamera.ScreenToWorldPoint(mousePosition);

        worldPosition.z = transform.position.z;

        return worldPosition;
    }

    private Vector3 GetTargetPosition()
    {
        return followTarget.position + (Vector3)followOffset;
    }

    private void OnDestroy()
    {
        if (activeSelectedCloud == this)
            activeSelectedCloud = null;

        if (ghostObject != null)
            Destroy(ghostObject);
    }
}