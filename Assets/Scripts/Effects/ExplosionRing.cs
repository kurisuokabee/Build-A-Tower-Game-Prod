
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ExplosionRing : MonoBehaviour
{
    [Header("Ring Settings")]
    [SerializeField] private float ringThickness = 0.2f;
    [SerializeField] private float duration = 0.35f;
    [SerializeField] private float startRadius = 0.1f;

    [Header("Pixel Settings")]
    [SerializeField] private float pixelSize = 0.15f;

    [Header("Visual")]
    [SerializeField] private Color ringColor =
        new Color(1f, 0.65f, 0.15f, 1f);

    private Mesh mesh;
    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock propertyBlock;

    private readonly List<Vector3> vertices = new();
    private readonly List<int> triangles = new();

    private float elapsed;
    private float targetRadius;
    private bool isPlaying;

    private Vector3 originalScale;
    private Color currentColor;

    public float Duration => duration;

    private void Awake()
    {
        mesh = new Mesh
        {
            name = "Pixel Explosion Ring"
        };

        mesh.MarkDynamic();

        GetComponent<MeshFilter>().mesh = mesh;

        meshRenderer = GetComponent<MeshRenderer>();
        propertyBlock = new MaterialPropertyBlock();

        GenerateRing();

        originalScale = transform.localScale;
        currentColor = ringColor;

        UpdateColor(1f);

        meshRenderer.enabled = false;
    }

    public void Play(float explosionRadius)
    {
        Play(explosionRadius, ringColor);
    }

    public void Play(float explosionRadius, Color overrideColor)
    {
        currentColor = overrideColor;

        targetRadius = Mathf.Max(0.01f, explosionRadius);
        elapsed = 0f;
        isPlaying = true;

        transform.localScale = originalScale * startRadius;

        meshRenderer.enabled = true;

        UpdateColor(1f);
    }

    private void Update()
    {
        if (!isPlaying)
            return;

        elapsed += Time.deltaTime;

        float t = Mathf.Clamp01(elapsed / duration);

        float radius = Mathf.Lerp(startRadius, targetRadius, t);

        transform.localScale = originalScale * radius;

        UpdateColor(1f - t);

        if (t >= 1f)
        {
            isPlaying = false;
            meshRenderer.enabled = false;
        }
    }

    private void OnDisable()
    {
        isPlaying = false;
        elapsed = 0f;

        if (meshRenderer != null)
            meshRenderer.enabled = false;

        if (originalScale != Vector3.zero)
            transform.localScale = originalScale;
    }

    private void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);
    }

    private void GenerateRing()
    {
        vertices.Clear();
        triangles.Clear();

        float pixel = Mathf.Max(0.01f, pixelSize);
        float outerRadius = 1f;
        float innerRadius = Mathf.Max(
            0f,
            outerRadius - ringThickness
        );

        float outerRadiusSquared = outerRadius * outerRadius;
        float innerRadiusSquared = innerRadius * innerRadius;

        int gridRadius = Mathf.CeilToInt(outerRadius / pixel);

        for (int x = -gridRadius; x < gridRadius; x++)
        {
            float centerX = (x + 0.5f) * pixel;

            for (int y = -gridRadius; y < gridRadius; y++)
            {
                float centerY = (y + 0.5f) * pixel;

                float distanceSquared =
                    centerX * centerX + centerY * centerY;

                if (distanceSquared > outerRadiusSquared ||
                    distanceSquared < innerRadiusSquared)
                    continue;

                AddPixel(x * pixel, y * pixel, pixel);
            }
        }

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);

        mesh.bounds = new Bounds(
            Vector3.zero,
            new Vector3(2f, 2f, 0.1f)
        );
    }

    private void AddPixel(float x, float y, float size)
    {
        int index = vertices.Count;

        vertices.Add(new Vector3(x, y, 0f));
        vertices.Add(new Vector3(x + size, y, 0f));
        vertices.Add(new Vector3(x + size, y + size, 0f));
        vertices.Add(new Vector3(x, y + size, 0f));

        triangles.Add(index);
        triangles.Add(index + 1);
        triangles.Add(index + 2);

        triangles.Add(index);
        triangles.Add(index + 2);
        triangles.Add(index + 3);
    }

    private void UpdateColor(float alpha)
    {
        meshRenderer.GetPropertyBlock(propertyBlock);

        Color color = currentColor;
        color.a *= alpha;

        propertyBlock.SetColor("_Color", color);
        meshRenderer.SetPropertyBlock(propertyBlock);
    }
}
