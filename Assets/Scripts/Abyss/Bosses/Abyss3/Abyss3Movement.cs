using UnityEngine;
using System.Collections;

public class Abyss3BossMovement : MonoBehaviour
{
    [Header("Movement Target")]
    [SerializeField] private TowerBuilding tower;

    [Header("Spawn Movement")]
    [SerializeField] private float startDelay = 1.5f;
    [SerializeField] private float transitionDuration = 1.5f;

    [Header("Circular Movement")]
    [SerializeField, Min(0.1f)] private float radius = 5f;
    [SerializeField, Min(0.1f)] private float rotationSpeed = 30f;
    [SerializeField] private float heightOffset = 5f;

    [Header("Movement Shake")]
    [SerializeField] private float shakeAmount = 0.08f;

    private Vector3 circleCenter;
    private Vector3 spawnPosition;

    private float angle;
    private bool isMoving;
    private Coroutine movementCoroutine;

    private void OnEnable()
    {
        isMoving = false;

        if (tower == null)
            tower = TowerBuilding.Instance;

        if (tower == null || tower.StartingBase == null)
        {
            Debug.LogWarning("Abyss 3 Boss Movement: Starting tower not found!");
            return;
        }

        spawnPosition = transform.position;

        Vector3 towerPosition = tower.StartingBase.transform.position;

        circleCenter = new Vector3(
            towerPosition.x,
            towerPosition.y + heightOffset,
            towerPosition.z
        );

        Vector3 offset = spawnPosition - circleCenter;

        angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;

        if (movementCoroutine != null)
            StopCoroutine(movementCoroutine);

        movementCoroutine = StartCoroutine(StartCircularMovement());
    }

    private void OnDisable()
    {
        if (movementCoroutine != null)
        {
            StopCoroutine(movementCoroutine);
            movementCoroutine = null;
        }

        isMoving = false;
    }

    private IEnumerator StartCircularMovement()
    {
        // Stay at the original spawn position.
        yield return new WaitForSeconds(startDelay);

        float elapsed = 0f;

        Vector3 targetPosition = GetCirclePosition();

        // Smoothly move from spawn position to the circle.
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

            float t = Mathf.Clamp01(elapsed / transitionDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(
                spawnPosition,
                targetPosition,
                t
            );

            yield return null;
        }

        isMoving = true;
        movementCoroutine = null;
    }

    private void Update()
    {
        if (!isMoving)
            return;

        float blissScale = TowerUtilities.CurrentBlissSpeedScale;

        angle += rotationSpeed * Time.deltaTime * blissScale;

        if (angle >= 360f)
            angle -= 360f;

        float radians = angle * Mathf.Deg2Rad;

        Vector3 offset = new Vector3(
            Mathf.Cos(radians) * radius,
            Mathf.Sin(radians) * radius,
            0f
        );

        Vector3 movementPosition = circleCenter + offset;

        float scaledShake = shakeAmount * blissScale;

        Vector3 shakeOffset = new Vector3(
            Random.Range(-scaledShake, scaledShake),
            Random.Range(-scaledShake, scaledShake),
            0f
        );

        transform.position = movementPosition + shakeOffset;
    }

    private Vector3 GetCirclePosition()
    {
        float radians = angle * Mathf.Deg2Rad;

        Vector3 offset = new Vector3(
            Mathf.Cos(radians) * radius,
            Mathf.Sin(radians) * radius,
            0f
        );

        return circleCenter + offset;
    }
}