
using UnityEngine;
using System.Collections.Generic;

public class ParticleEffectPlayer : MonoBehaviour
{
    public static ParticleEffectPlayer Instance { get; private set; }

    [Header("References")]
    [SerializeField] private ParticleSystem particleEffect;

    [Header("Particle Settings")]
    [SerializeField] private float emissionRate = 50f;
    [SerializeField] private float startSpeed = -5.2f;
    [SerializeField] private float startSize = 0.5f;
    [SerializeField] private float defaultLifetime = 1.25f;

    [Header("Camera Scaling")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private float referenceOrthographicSize = 5f;
    [SerializeField] private float referenceScale = 1f;

    private class ParticleSettings
    {
        public Color color;
        public float remainingDuration;
    }

    private readonly List<ParticleSettings> settings = new();

    private float emissionTimer;
    private int nextSettingsIndex;

    private ParticleSystem.MainModule mainModule;
    private ParticleSystem.EmissionModule emissionModule;
    private ParticleSystem.ShapeModule shapeModule;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (particleEffect == null)
            particleEffect = GetComponent<ParticleSystem>();

        if (particleEffect == null)
            return;

        mainModule = particleEffect.main;
        emissionModule = particleEffect.emission;
        shapeModule = particleEffect.shape;

        ConfigureParticleSystem();
    }

    private void ConfigureParticleSystem()
    {
        mainModule.startLifetime = defaultLifetime;
        mainModule.startSpeed = startSpeed;
        mainModule.startSize = startSize;

        emissionModule.rateOverTime = emissionRate;

        shapeModule.shapeType = ParticleSystemShapeType.Circle;
        shapeModule.radius = 13.5f;
        shapeModule.radiusThickness = 0.03f;
        shapeModule.arc = 360f;

        // Keep the existing Size over Lifetime module and curve.
    }

    private void LateUpdate()
    {
        if (targetCamera == null || referenceOrthographicSize <= 0f)
            return;

        float scale = targetCamera.orthographicSize /
                      referenceOrthographicSize;

        transform.localScale =
            Vector3.one * referenceScale * scale;
    }

    public void PlayEffect(float duration, Color color)
    {
        if (particleEffect == null || duration <= 0f)
            return;

        bool wasEmpty = settings.Count == 0;

        settings.Add(new ParticleSettings
        {
            color = color,
            remainingDuration = duration
        });

        if (wasEmpty)
        {
            emissionTimer = 0f;
            nextSettingsIndex = 0;

            particleEffect.Play();
        }
    }

    private void Update()
    {
        if (particleEffect == null)
            return;

        // Remove expired colors.
        for (int i = settings.Count - 1; i >= 0; i--)
        {
            settings[i].remainingDuration -= Time.deltaTime;

            if (settings[i].remainingDuration <= 0f)
                settings.RemoveAt(i);
        }

        // Stop emitting when no colors remain.
        if (settings.Count == 0)
        {
            if (particleEffect.isPlaying)
            {
                particleEffect.Stop(
                    true,
                    ParticleSystemStopBehavior.StopEmitting
                );
            }

            nextSettingsIndex = 0;
            emissionTimer = 0f;
            return;
        }

        // Keep the index within the current list.
        nextSettingsIndex %= settings.Count;

        emissionTimer += Time.deltaTime;

        float interval = 1f / emissionRate;

        while (emissionTimer >= interval)
        {
            emissionTimer -= interval;
            EmitParticle();
        }
    }

    private void EmitParticle()
    {
        if (settings.Count == 0)
            return;

        nextSettingsIndex %= settings.Count;

        ParticleSettings particleSettings =
            settings[nextSettingsIndex];

        ParticleSystem.EmitParams emitParams =
            new ParticleSystem.EmitParams
            {
                startColor = particleSettings.color,
                startSize = startSize
            };

        particleEffect.Emit(emitParams, 1);

        nextSettingsIndex =
            (nextSettingsIndex + 1) % settings.Count;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
