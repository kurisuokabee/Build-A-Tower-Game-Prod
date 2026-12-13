
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class PixelRing : MonoBehaviour
{
    [Header("Ring Settings")]
    [SerializeField] private float radius = 1.5f;
    [SerializeField] private float thickness = 0.2f;

    [Header("Pixel Settings")]
    [SerializeField] private float pixelSize = 0.15f;

    [Header("Visual")]
    [SerializeField] private Color ringColor = Color.white;

    private Mesh mesh;
    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock propertyBlock;

    private readonly List<Vector3> vertices = new();
    private readonly List<int> triangles = new();

    public float Radius => radius;

    private void Awake()
    {
        mesh = new Mesh();
        mesh.name = "Pixel Ring";

        GetComponent<MeshFilter>().mesh = mesh;

        meshRenderer = GetComponent<MeshRenderer>();
        propertyBlock = new MaterialPropertyBlock();

        meshRenderer.sortingOrder = 101;
        GenerateRing();
        UpdateColor();
    }

    public void SetRadius(float newRadius)
    {
        float clamped = Mathf.Max(0.01f, newRadius);

        if (Mathf.Approximately(radius, clamped))
            return;

        radius = clamped;
        GenerateRing();
    }

    public void SetThickness(float newThickness)
    {
        float clamped = Mathf.Max(0.01f, newThickness);

        if (Mathf.Approximately(thickness, clamped))
            return;

        thickness = clamped;
        GenerateRing();
    }

    public void SetColor(Color newColor)
    {
        if (ringColor == newColor)
            return;

        ringColor = newColor;
        UpdateColor();
    }

    public void SetVisible(bool visible)
    {
        if (meshRenderer != null && meshRenderer.enabled != visible)
            meshRenderer.enabled = visible;
    }

    private void GenerateRing()
    {
        if (mesh == null)
            return;

        vertices.Clear();
        triangles.Clear();

        float pixel = Mathf.Max(0.01f, pixelSize);
        float innerRadius = Mathf.Max(0f, radius - thickness);
        float outerRadiusSquared = radius * radius;
        float innerRadiusSquared = innerRadius * innerRadius;

        int gridRadius = Mathf.CeilToInt(radius / pixel);

        for (int x = -gridRadius; x < gridRadius; x++)
        {
            for (int y = -gridRadius; y < gridRadius; y++)
            {
                float centerX = (x + 0.5f) * pixel;
                float centerY = (y + 0.5f) * pixel;

                float distanceSquared =
                    centerX * centerX +
                    centerY * centerY;

                if (distanceSquared > outerRadiusSquared ||
                    distanceSquared < innerRadiusSquared)
                    continue;

                AddPixel(x * pixel, y * pixel, pixel);
            }
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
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

    private void UpdateColor()
    {
        if (meshRenderer == null)
            return;

        meshRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor("_Color", ringColor);
        meshRenderer.SetPropertyBlock(propertyBlock);
    }

    private void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);
    }
}
