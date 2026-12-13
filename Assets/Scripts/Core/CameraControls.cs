
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class CameraControls : MonoBehaviour
{
    public static event System.Action OnCameraControlled;
    [Header("Zoom Settings")]
    [SerializeField] private float zoomSpeed = 1f;
    [SerializeField] private float maxZoomOut = 10f;
    [SerializeField] private float zoomSmoothness = 10f;

    [Header("Pan Settings")]
    [SerializeField] private float panSpeed = 1f;

    [Header("Camera Limits")]
    [SerializeField] private float leftLimit = -10f;
    [SerializeField] private float rightLimit = 10f;
    [SerializeField] private float groundLimit = 0f;
    [SerializeField] private float ceilingLimit = 20f;

    [Header("Starting Camera Position")]
    [SerializeField] private Vector2 startingOffset = new Vector2(0f, 2f);

    private Camera cam;
    private float originalZoom;
    private float targetZoom;
    private Vector2 lastMousePosition;
    private bool isPanning;

    private void Awake()
    {
        cam = GetComponent<Camera>();

        originalZoom = cam.orthographicSize;
        targetZoom = originalZoom;

        transform.position = ClampCameraPosition(transform.position);
    }

    public void RepositionForStartingTower(TowerBuilding tower)
    {
        if (tower == null)
            return;

        float bottomY = tower.GetBottomY();
        float topY = tower.GetTopY();

        float centerY = (bottomY + topY) * 0.5f;

        Vector3 position = transform.position;

        position.x = tower.transform.position.x + startingOffset.x;
        position.y = centerY + startingOffset.y;

        transform.position = ClampCameraPosition(position);

        targetZoom = cam.orthographicSize;
    }

    private void Update()
    {
        if (Mouse.current == null)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState != GameState.Playing)
        {
            isPanning = false;
            lastMousePosition = Mouse.current.position.ReadValue();
            return;
        }

        HandleScroll();
        HandleZoom();
        HandlePan();
    }

    private void HandleScroll()
    {
        float scrollInput = Mouse.current.scroll.ReadValue().y;

        if (Mathf.Abs(scrollInput) < 0.01f)
            return;

        targetZoom -= Mathf.Sign(scrollInput) * zoomSpeed;

        float availableHeight = ceilingLimit - groundLimit;

        float maximumZoom = Mathf.Min(
            maxZoomOut,
            availableHeight * 0.5f
        );

        targetZoom = Mathf.Clamp(
            targetZoom,
            Mathf.Min(originalZoom, maximumZoom),
            maximumZoom
        );

        OnCameraControlled?.Invoke();
    }

    private void HandleZoom()
    {
        float oldZoom = cam.orthographicSize;

        float newZoom = Mathf.Lerp(
            oldZoom,
            targetZoom,
            zoomSmoothness * Time.unscaledDeltaTime
        );

        if (Mathf.Approximately(oldZoom, newZoom))
            return;

        Vector3 position = transform.position;

        float oldBottom = position.y - oldZoom;
        position.y = oldBottom + newZoom;

        cam.orthographicSize = newZoom;

        transform.position = ClampCameraPosition(position);
    }

    private void HandlePan()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            isPanning = true;
            lastMousePosition = Mouse.current.position.ReadValue();
            return;
        }

        if (!Mouse.current.leftButton.isPressed)
        {
            isPanning = false;
            return;
        }

        if (!isPanning)
            return;

        Vector2 currentMousePosition =
            Mouse.current.position.ReadValue();

        Vector2 mouseDelta = currentMousePosition - lastMousePosition;

        float worldUnitsPerPixel =
            (2f * cam.orthographicSize) / Screen.height;

        Vector3 position = transform.position;

        position.x -= mouseDelta.x * worldUnitsPerPixel * panSpeed;
        position.y -= mouseDelta.y * worldUnitsPerPixel * panSpeed;

        transform.position = ClampCameraPosition(position);

        if (mouseDelta.sqrMagnitude > 4f)
            OnCameraControlled?.Invoke();

        lastMousePosition = currentMousePosition;
    }

    private Vector3 ClampCameraPosition(Vector3 position)
    {
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        float minY = groundLimit + halfHeight;
        float maxY = ceilingLimit - halfHeight;

        if (maxY < minY)
            position.y = (groundLimit + ceilingLimit) * 0.5f;
        else
            position.y = Mathf.Clamp(position.y, minY, maxY);

        float minX = leftLimit + halfWidth;
        float maxX = rightLimit - halfWidth;

        if (maxX < minX)
            position.x = (leftLimit + rightLimit) * 0.5f;
        else
            position.x = Mathf.Clamp(position.x, minX, maxX);

        return position;
    }
}
