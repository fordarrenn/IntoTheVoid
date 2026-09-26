using UnityEngine;

[ExecuteAlways]
[AddComponentMenu("Into The Void/Two-Sided Wall Material")]
public sealed class TwoSidedWallMaterial : MonoBehaviour
{
    public enum ThicknessAxis
    {
        LocalX,
        LocalY,
        LocalZ
    }

    [Header("Materials")]
    [SerializeField] private Material frontMaterial;
    [SerializeField] private Material backMaterial;

    [Header("Wall Shape")]
    [SerializeField] private ThicknessAxis thicknessAxis = ThicknessAxis.LocalZ;
    [SerializeField] private bool autoDetectThickness = true;
    [SerializeField, Min(0f)] private float surfaceOffset = 0.002f;

    private const string FrontSurfaceName = "__TwoSidedWall_Front";
    private const string BackSurfaceName = "__TwoSidedWall_Back";

    private void OnEnable()
    {
        RebuildSurfaces();
    }

    private void OnValidate()
    {
        RebuildSurfaces();
    }

    [ContextMenu("Rebuild Two-Sided Surfaces")]
    public void RebuildSurfaces()
    {
        MeshFilter sourceFilter = GetComponent<MeshFilter>();
        if (sourceFilter == null || sourceFilter.sharedMesh == null)
            return;

        MeshRenderer sourceRenderer = GetComponent<MeshRenderer>();
        Material sourceMaterial = sourceRenderer != null ? sourceRenderer.sharedMaterial : null;
        if (frontMaterial == null && sourceMaterial != null)
            frontMaterial = sourceMaterial;
        if (backMaterial == null && sourceMaterial != null)
            backMaterial = sourceMaterial;

        Material resolvedFrontMaterial = frontMaterial != null ? frontMaterial : sourceMaterial;
        Material resolvedBackMaterial = backMaterial != null ? backMaterial : sourceMaterial;

        Bounds bounds = sourceFilter.sharedMesh.bounds;
        int axis = autoDetectThickness
            ? FindThinnestAxis(bounds.extents)
            : (int)thicknessAxis;
        Vector3 center = bounds.center;
        Vector3 extents = bounds.extents;
        float halfThickness = extents[axis];

        Transform front = GetOrCreateSurface(FrontSurfaceName);
        Transform back = GetOrCreateSurface(BackSurfaceName);

        CreateSurface(
            front,
            bounds,
            center,
            extents,
            axis,
            halfThickness + surfaceOffset,
            true,
            resolvedFrontMaterial);
        CreateSurface(
            back,
            bounds,
            center,
            extents,
            axis,
            halfThickness + surfaceOffset,
            false,
            resolvedBackMaterial);
    }

    private Transform GetOrCreateSurface(string surfaceName)
    {
        Transform surface = transform.Find(surfaceName);
        if (surface != null)
            return surface;

        GameObject surfaceObject = new GameObject(surfaceName);
        surfaceObject.transform.SetParent(transform, false);
        return surfaceObject.transform;
    }

    private void CreateSurface(
        Transform surface,
        Bounds bounds,
        Vector3 center,
        Vector3 extents,
        int axis,
        float distance,
        bool positiveSide,
        Material material)
    {
        surface.gameObject.SetActive(true);
        MeshFilter filter = GetOrAddComponent<MeshFilter>(surface.gameObject);
        MeshRenderer renderer = GetOrAddComponent<MeshRenderer>(surface.gameObject);

        Mesh mesh = filter.sharedMesh;
        if (mesh == null || mesh.name != surface.name + "_Mesh")
        {
            mesh = new Mesh { name = surface.name + "_Mesh" };
            filter.sharedMesh = mesh;
        }

        Vector3 normal = Vector3.zero;
        normal[axis] = positiveSide ? 1f : -1f;

        Vector3 axisA = Vector3.zero;
        Vector3 axisB = Vector3.zero;
        int axisAIndex = (axis + 1) % 3;
        int axisBIndex = (axis + 2) % 3;
        axisA[axisAIndex] = extents[axisAIndex];
        axisB[axisBIndex] = extents[axisBIndex];

        Vector3 faceCenter = center + normal * distance;
        Vector3[] vertices =
        {
            faceCenter - axisA - axisB,
            faceCenter + axisA - axisB,
            faceCenter + axisA + axisB,
            faceCenter - axisA + axisB
        };

        int[] triangles = positiveSide
            ? new[] { 0, 1, 2, 0, 2, 3 }
            : new[] { 0, 2, 1, 0, 3, 2 };

        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.normals = new[] { normal, normal, normal, normal };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 0f)
        };
        mesh.RecalculateBounds();

        renderer.sharedMaterial = material;
        renderer.enabled = material != null;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = true;
    }

    private int FindThinnestAxis(Vector3 extents)
    {
        float xSize = extents.x * transform.TransformVector(Vector3.right).magnitude;
        float ySize = extents.y * transform.TransformVector(Vector3.up).magnitude;
        float zSize = extents.z * transform.TransformVector(Vector3.forward).magnitude;

        if (xSize <= ySize && xSize <= zSize)
            return 0;

        return ySize <= zSize ? 1 : 2;
    }

    private static T GetOrAddComponent<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }
}
