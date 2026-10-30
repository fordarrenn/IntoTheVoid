
using UnityEngine;
using UnityEngine.Rendering;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

[ExecuteAlways]
[DisallowMultipleComponent]
[AddComponentMenu("Into The Void/Two-Sided Wall Material")]
public sealed class TwoSidedWallMaterial : MonoBehaviour
{
    public enum ThicknessAxis
    {
        LocalX = 0,
        LocalY = 1,
        LocalZ = 2
    }

    [Header("Materials")]
    [SerializeField] private Material frontMaterial;
    [SerializeField] private Material backMaterial;

    [Header("Wall Shape")]
    [SerializeField]
    private ThicknessAxis thicknessAxis =
        ThicknessAxis.LocalZ;

    [SerializeField] private bool autoDetectThickness = true;

    [SerializeField, Min(0f)]
    private float surfaceOffset = 0.002f;

    private const string FrontName = "__TwoSidedWall_Front";
    private const string BackName = "__TwoSidedWall_Back";

    private const string FrontMeshName =
        "__TwoSidedWall_Front_Mesh";

    private const string BackMeshName =
        "__TwoSidedWall_Back_Mesh";

    [System.NonSerialized]
    private bool rebuilding;

    [System.NonSerialized]
    private bool synchronizing;

    private void OnEnable()
    {
        // Ambil material yang sudah dipasang manual pada child
        // sebelum melakukan rebuild.
        CaptureChildMaterials();
        RebuildSurfaces();
    }

    private void OnValidate()
    {
        if (!isActiveAndEnabled || rebuilding)
            return;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorApplication.delayCall -= DelayedRebuild;
            EditorApplication.delayCall += DelayedRebuild;
            return;
        }
#endif

        RebuildSurfaces();
    }

    private void Update()
    {
        // Periksa perubahan material yang dilakukan melalui
        // drag-and-drop langsung ke MeshRenderer child.
        if (!Application.isPlaying)
            CaptureChildMaterials();
    }

#if UNITY_EDITOR
    private void DelayedRebuild()
    {
        if (this == null || !isActiveAndEnabled)
            return;

        CaptureChildMaterials();
        RebuildSurfaces();
    }
#endif

    private void CaptureChildMaterials()
    {
        if (synchronizing || rebuilding)
            return;

        synchronizing = true;

        try
        {
            bool changed = false;

            Transform front = transform.Find(FrontName);
            Transform back = transform.Find(BackName);

            if (front != null)
            {
                MeshRenderer renderer =
                    front.GetComponent<MeshRenderer>();

                // Material child menjadi sumber jika sudah terisi.
                if (renderer != null &&
                    renderer.sharedMaterial != null &&
                    renderer.sharedMaterial != frontMaterial)
                {
                    frontMaterial = renderer.sharedMaterial;
                    changed = true;
                }
            }

            if (back != null)
            {
                MeshRenderer renderer =
                    back.GetComponent<MeshRenderer>();

                if (renderer != null &&
                    renderer.sharedMaterial != null &&
                    renderer.sharedMaterial != backMaterial)
                {
                    backMaterial = renderer.sharedMaterial;
                    changed = true;
                }
            }

#if UNITY_EDITOR
            if (changed && !Application.isPlaying)
            {
                // Menyimpan perubahan referensi pada komponen induk.
                EditorUtility.SetDirty(this);

                if (gameObject.scene.IsValid())
                {
                    EditorSceneManager.MarkSceneDirty(
                        gameObject.scene
                    );
                }
            }
#endif
        }
        finally
        {
            synchronizing = false;
        }
    }

    [ContextMenu("Rebuild Two-Sided Surfaces")]
    public void RebuildSurfaces()
    {
        if (rebuilding)
            return;

        MeshFilter sourceFilter = GetComponent<MeshFilter>();

        if (sourceFilter == null ||
            sourceFilter.sharedMesh == null)
        {
            return;
        }

        rebuilding = true;

        try
        {
            Bounds bounds = sourceFilter.sharedMesh.bounds;

            Vector3 center = bounds.center;
            Vector3 extents = bounds.extents;

            int axis = autoDetectThickness
                ? FindThinnestAxis(extents)
                : (int)thicknessAxis;

            float distance = extents[axis] + surfaceOffset;

            Transform front = GetOrCreateSurface(FrontName);
            Transform back = GetOrCreateSurface(BackName);

            BuildSurface(
                front,
                center,
                extents,
                axis,
                distance,
                true,
                frontMaterial,
                FrontMeshName
            );

            BuildSurface(
                back,
                center,
                extents,
                axis,
                distance,
                false,
                backMaterial,
                BackMeshName
            );
        }
        finally
        {
            rebuilding = false;
        }
    }

    private Transform GetOrCreateSurface(string surfaceName)
    {
        Transform surface = transform.Find(surfaceName);

        if (surface == null)
        {
            GameObject go = new GameObject(surfaceName);

            // GameObject harus tersimpan di Scene.
            go.hideFlags = HideFlags.None;

            surface = go.transform;
            surface.SetParent(transform, false);
        }

        surface.gameObject.hideFlags = HideFlags.None;

        surface.localPosition = Vector3.zero;
        surface.localRotation = Quaternion.identity;
        surface.localScale = Vector3.one;

        return surface;
    }

    private void BuildSurface(
        Transform surface,
        Vector3 center,
        Vector3 extents,
        int axis,
        float distance,
        bool positiveSide,
        Material material,
        string meshName)
    {
        GameObject go = surface.gameObject;
        go.SetActive(true);

        MeshFilter filter =
            GetOrAddComponent<MeshFilter>(go);

        MeshRenderer renderer =
            GetOrAddComponent<MeshRenderer>(go);

        Mesh mesh = filter.sharedMesh;

        // Mesh prosedural dibuat ulang jika belum tersedia.
        // Jangan mengubah mesh aset asli milik pengguna.
        if (mesh == null ||
            mesh.name != meshName ||
            (mesh.hideFlags & HideFlags.DontSave) == 0)
        {
            mesh = new Mesh
            {
                name = meshName,
                hideFlags = HideFlags.DontSave
            };

            filter.sharedMesh = mesh;
        }

        Vector3 normal = Vector3.zero;
        normal[axis] = positiveSide ? 1f : -1f;

        int axisAIndex = (axis + 1) % 3;
        int axisBIndex = (axis + 2) % 3;

        Vector3 axisA = Vector3.zero;
        Vector3 axisB = Vector3.zero;

        axisA[axisAIndex] = extents[axisAIndex];
        axisB[axisBIndex] = extents[axisBIndex];

        Vector3 faceCenter = center + normal * distance;

        mesh.Clear();

        mesh.vertices = new[]
        {
            faceCenter - axisA - axisB,
            faceCenter + axisA - axisB,
            faceCenter + axisA + axisB,
            faceCenter - axisA + axisB
        };

        mesh.triangles = positiveSide
            ? new[] { 0, 1, 2, 0, 2, 3 }
            : new[] { 0, 2, 1, 0, 3, 2 };

        mesh.normals = new[]
        {
            normal, normal, normal, normal
        };

        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f)
        };

        mesh.RecalculateBounds();

        // Gunakan material yang tersimpan di komponen induk.
        renderer.sharedMaterial = material;
        renderer.enabled = material != null;

        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = true;
    }

    private int FindThinnestAxis(Vector3 extents)
    {
        float x = extents.x *
            transform.TransformVector(Vector3.right).magnitude;

        float y = extents.y *
            transform.TransformVector(Vector3.up).magnitude;

        float z = extents.z *
            transform.TransformVector(Vector3.forward).magnitude;

        if (x <= y && x <= z)
            return 0;

        return y <= z ? 1 : 2;
    }

    private static T GetOrAddComponent<T>(GameObject target)
        where T : Component
    {
        T component = target.GetComponent<T>();

        return component != null
            ? component
            : target.AddComponent<T>();
    }

    // Child tidak dihancurkan saat komponen dinonaktifkan.
}
