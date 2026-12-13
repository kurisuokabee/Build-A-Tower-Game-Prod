
using System.Collections;
using UnityEngine;

public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    private Vector3 lastShakeOffset;
    private Coroutine shakeCoroutine;

    [Header("Camera Shake")]
    [SerializeField] private float shakeDuration = 0.2f;
    [SerializeField] private float shakeMagnitude = 0.15f;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDisable()
    {
        StopActiveShake();
    }

    public void Shake()
    {
        StopActiveShake();
        shakeCoroutine = StartCoroutine(ShakeRoutine());
    }

    private void StopActiveShake()
    {
        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
            shakeCoroutine = null;
        }

        if (lastShakeOffset != Vector3.zero)
        {
            transform.localPosition -= lastShakeOffset;
            lastShakeOffset = Vector3.zero;
        }
    }

    private IEnumerator ShakeRoutine()
    {
        float timer = 0f;

        while (timer < shakeDuration)
        {
            transform.localPosition -= lastShakeOffset;

            float x = Random.Range(-1f, 1f) * shakeMagnitude;
            float y = Random.Range(-1f, 1f) * shakeMagnitude;

            lastShakeOffset = new Vector3(x, y, 0f);
            transform.localPosition += lastShakeOffset;

            timer += Time.deltaTime;
            yield return null;
        }

        transform.localPosition -= lastShakeOffset;
        lastShakeOffset = Vector3.zero;
        shakeCoroutine = null;
    }
}
