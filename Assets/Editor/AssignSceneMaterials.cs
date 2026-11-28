using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IntoTheVoid.Editor
{
    public class AssignSceneMaterials : EditorWindow
    {
        private const string ScenePath = "Assets/Scenes/Level_02.unity";
        private const string DresserMatPath = "Assets/Material and Art/Objects/hotel_material/papan_kayu.mat";
        private const string BedTableMatPath = "Assets/Material and Art/Objects/Low Poly Bedroom Asset Pack/Kyle Fuji/Materials/M_light_wood.mat";
        private const string BedMatPath = "Assets/Material and Art/Objects/Low Poly Bedroom Asset Pack/Kyle Fuji/Materials/M_bed_blue.mat";
        private const string LampMatPath = "Assets/Material and Art/Objects/Low Poly Bedroom Asset Pack/Kyle Fuji/Materials/M_bulb_1.mat";
        private const string DrawerFrameMatPath = "Assets/Material and Art/Objects/Low Poly Bedroom Asset Pack/Kyle Fuji/Materials/M_dark_wood.mat";

        [MenuItem("Tools/IntoTheVoid/Assign Materials (Level_02)")]
        public static void OpenWindow()
        {
            AssignSceneMaterials window = GetWindow<AssignSceneMaterials>("Assign Materials");
            window.minSize = new Vector2(440, 330);
            window.Show();
        }

        private void OnGUI()
        {
            GUILayout.Space(10);
            EditorGUILayout.LabelField("Level_02 Material Assigner", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "This tool finds all object variants in Level_02 and assigns their materials:\n" +
                "• Dresser variants (e.g. dresser, dresser3) -> papan_kayu\n" +
                "• Bed table variants (e.g. bed_table, bed_table (1)) -> M_light_wood\n" +
                "• Bed variants (e.g. bed, bed (1)) -> M_bed_blue\n" +
                "• Lamp variants (e.g. lamp, lamp_1, lamp_1 (1)) -> M_bulb_1\n" +
                "• Small Drawer Frame -> M_dark_wood\n" +
                "• Small Drawer Handle -> Lit",
                MessageType.Info);

            GUILayout.Space(10);

            if (GUILayout.Button("Apply Materials to Current Scene", GUILayout.Height(35)))
            {
                ApplyMaterials(SceneManager.GetActiveScene());
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Open Level_02 and Apply Materials", GUILayout.Height(35)))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                    ApplyMaterials(scene);
                }
            }
        }

        public static void ApplyMaterials(Scene scene)
        {
            Material dresserMat = AssetDatabase.LoadAssetAtPath<Material>(DresserMatPath);
            Material bedTableMat = AssetDatabase.LoadAssetAtPath<Material>(BedTableMatPath);
            Material bedMat = AssetDatabase.LoadAssetAtPath<Material>(BedMatPath);
            Material lampMat = AssetDatabase.LoadAssetAtPath<Material>(LampMatPath);
            Material drawerFrameMat = AssetDatabase.LoadAssetAtPath<Material>(DrawerFrameMatPath);
            Material litMat = LoadLitMaterial();

            if (dresserMat == null)
            {
                Debug.LogError($"[AssignSceneMaterials] Could not find dresser material at: {DresserMatPath}");
                return;
            }
            if (bedTableMat == null)
            {
                Debug.LogError($"[AssignSceneMaterials] Could not find bed_table material at: {BedTableMatPath}");
                return;
            }
            if (bedMat == null)
            {
                Debug.LogError($"[AssignSceneMaterials] Could not find bed material at: {BedMatPath}");
                return;
            }
            if (lampMat == null)
            {
                Debug.LogError($"[AssignSceneMaterials] Could not find lamp material at: {LampMatPath}");
                return;
            }
            if (drawerFrameMat == null)
            {
                Debug.LogError($"[AssignSceneMaterials] Could not find drawer frame material at: {DrawerFrameMatPath}");
                return;
            }
            if (litMat == null)
            {
                Debug.LogError("[AssignSceneMaterials] Could not find or create Lit material!");
                return;
            }

            int dresserCount = 0;
            int bedTableCount = 0;
            int bedCount = 0;
            int lampCount = 0;
            int drawerFrameCount = 0;
            int drawerHandleCount = 0;

            HashSet<Renderer> modifiedRenderers = new HashSet<Renderer>();

            GameObject[] rootObjects = scene.GetRootGameObjects();

            // Regex patterns for matching variants (case-insensitive)
            Regex bedTableRegex = new Regex(@"bed[_\s-]?table", RegexOptions.IgnoreCase);
            Regex bedRegex = new Regex(@"(?<![a-zA-Z])bed", RegexOptions.IgnoreCase);
            Regex dresserRegex = new Regex(@"dresser", RegexOptions.IgnoreCase);
            Regex lampRegex = new Regex(@"(?<![a-zA-Z])lamp", RegexOptions.IgnoreCase);

            foreach (GameObject root in rootObjects)
            {
                Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
                foreach (Transform t in allTransforms)
                {
                    string name = t.name;

                    // Priority 1: Small Drawer Handle (matches "Small Drawer Handle" or handle under drawer)
                    if (IsDrawerHandle(t))
                    {
                        int applied = AssignMaterialToHierarchy(t, litMat, modifiedRenderers);
                        if (applied > 0)
                        {
                            drawerHandleCount += applied;
                            Debug.Log($"[AssignSceneMaterials] Assigned Lit to '{name}' ({applied} renderer(s))");
                        }
                    }
                    // Priority 2: Small Drawer Frame (matches "Small Drawer Frame" or frame under drawer)
                    else if (IsDrawerFrame(t))
                    {
                        int applied = AssignMaterialToHierarchy(t, drawerFrameMat, modifiedRenderers);
                        if (applied > 0)
                        {
                            drawerFrameCount += applied;
                            Debug.Log($"[AssignSceneMaterials] Assigned M_dark_wood to '{name}' ({applied} renderer(s))");
                        }
                    }
                    // Priority 3: Bed Table (must be checked before generic bed)
                    else if (bedTableRegex.IsMatch(name))
                    {
                        int applied = AssignMaterialToHierarchy(t, bedTableMat, modifiedRenderers);
                        if (applied > 0)
                        {
                            bedTableCount += applied;
                            Debug.Log($"[AssignSceneMaterials] Assigned M_light_wood to '{name}' ({applied} renderer(s))");
                        }
                    }
                    // Priority 4: Bed (excluding bed_table)
                    else if (bedRegex.IsMatch(name))
                    {
                        int applied = AssignMaterialToHierarchy(t, bedMat, modifiedRenderers);
                        if (applied > 0)
                        {
                            bedCount += applied;
                            Debug.Log($"[AssignSceneMaterials] Assigned M_bed_blue to '{name}' ({applied} renderer(s))");
                        }
                    }
                    // Priority 5: Dresser
                    else if (dresserRegex.IsMatch(name))
                    {
                        int applied = AssignMaterialToHierarchy(t, dresserMat, modifiedRenderers);
                        if (applied > 0)
                        {
                            dresserCount += applied;
                            Debug.Log($"[AssignSceneMaterials] Assigned papan_kayu to '{name}' ({applied} renderer(s))");
                        }
                    }
                    // Priority 6: Lamp
                    else if (lampRegex.IsMatch(name))
                    {
                        int applied = AssignMaterialToHierarchy(t, lampMat, modifiedRenderers);
                        if (applied > 0)
                        {
                            lampCount += applied;
                            Debug.Log($"[AssignSceneMaterials] Assigned M_bulb_1 to '{name}' ({applied} renderer(s))");
                        }
                    }
                }
            }

            if (modifiedRenderers.Count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[AssignSceneMaterials] Successfully updated {modifiedRenderers.Count} renderers in scene '{scene.name}'!\n" +
                          $"- Dresser parts: {dresserCount}\n" +
                          $"- Bed Table parts: {bedTableCount}\n" +
                          $"- Bed parts: {bedCount}\n" +
                          $"- Lamp parts: {lampCount}\n" +
                          $"- Small Drawer Frames: {drawerFrameCount}\n" +
                          $"- Small Drawer Handles: {drawerHandleCount}");

                EditorUtility.DisplayDialog("Materials Assigned",
                    $"Successfully assigned materials in {scene.name}!\n\n" +
                    $"• Dressers: {dresserCount} renderer(s)\n" +
                    $"• Bed Tables: {bedTableCount} renderer(s)\n" +
                    $"• Beds: {bedCount} renderer(s)\n" +
                    $"• Lamps: {lampCount} renderer(s)\n" +
                    $"• Drawer Frames: {drawerFrameCount} renderer(s)\n" +
                    $"• Drawer Handles: {drawerHandleCount} renderer(s)\n\n" +
                    "Scene has been saved.", "OK");
            }
            else
            {
                Debug.LogWarning("[AssignSceneMaterials] No matching objects found with Renderers.");
                EditorUtility.DisplayDialog("Result", "No matching objects found with Renderers in the active scene.", "OK");
            }
        }

        private static bool IsDrawerFrame(Transform t)
        {
            string name = t.name;
            if (Regex.IsMatch(name, @"drawer.*frame|frame.*drawer", RegexOptions.IgnoreCase))
                return true;

            if (Regex.IsMatch(name, @"\bframe\b", RegexOptions.IgnoreCase) && IsUnderDrawer(t))
                return true;

            return false;
        }

        private static bool IsDrawerHandle(Transform t)
        {
            string name = t.name;
            if (Regex.IsMatch(name, @"drawer.*handle|handle.*drawer", RegexOptions.IgnoreCase))
                return true;

            if (Regex.IsMatch(name, @"\bhandle\b", RegexOptions.IgnoreCase) && IsUnderDrawer(t))
                return true;

            return false;
        }

        private static bool IsUnderDrawer(Transform t)
        {
            Transform parent = t.parent;
            while (parent != null)
            {
                if (Regex.IsMatch(parent.name, @"drawer", RegexOptions.IgnoreCase))
                    return true;
                parent = parent.parent;
            }
            return false;
        }

        private static Material LoadLitMaterial()
        {
            // 1. Try URP default Lit material in Packages
            Material mat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Lit.mat");
            if (mat != null) return mat;

            // 2. Search for any Material named "Lit" in project
            string[] guids = AssetDatabase.FindAssets("t:Material Lit");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null) return mat;
            }

            // 3. Fallback: create default URP Lit material
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
            {
                mat = new Material(shader) { name = "Lit" };
                return mat;
            }

            return null;
        }

        private static int AssignMaterialToHierarchy(Transform target, Material mat, HashSet<Renderer> visited)
        {
            int count = 0;
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);

            foreach (Renderer r in renderers)
            {
                if (visited.Contains(r)) continue;

                Undo.RecordObject(r, "Assign Material");

                Material[] newMats = new Material[r.sharedMaterials.Length > 0 ? r.sharedMaterials.Length : 1];
                for (int i = 0; i < newMats.Length; i++)
                {
                    newMats[i] = mat;
                }
                r.sharedMaterials = newMats;

                EditorUtility.SetDirty(r);
                if (PrefabUtility.IsPartOfAnyPrefab(r))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }

                visited.Add(r);
                count++;
            }

            return count;
        }
    }
}
