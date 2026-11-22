using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LobbyLighting
{
    const string ScenePath = "Assets/Scenes/Lobby.unity";
    const string FillPrefabPath = "Assets/Prefabs/Lighting/LightingType_FillPoint.prefab";
    const string HeroPrefabPath = "Assets/Prefabs/Lighting/LightingType_HeroSpot.prefab";

    static Scene OpenLobby()
    {
        var scene = EditorSceneManager.GetActiveScene();
        return scene.path == ScenePath ? scene : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    static void Save(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    static GameObject PlaceFill(Scene scene, string name, Vector3 position, Color color, float intensity, float range,
        float minMultiplier, float maxMultiplier, float speed, int seed)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FillPrefabPath);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        go.name = name;
        go.transform.position = position;

        var light = go.GetComponent<Light>();
        light.color = color;
        light.intensity = intensity;
        light.range = range;

        var so = new SerializedObject(go.GetComponent<LightFlicker>());
        so.FindProperty("settings.mode").enumValueIndex = (int)LightFlicker.Mode.Flicker;
        so.FindProperty("settings.minMultiplier").floatValue = minMultiplier;
        so.FindProperty("settings.maxMultiplier").floatValue = maxMultiplier;
        so.FindProperty("settings.speed").floatValue = speed;
        so.FindProperty("settings.seed").intValue = seed;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    public static int ApplyTicket04()
    {
        var scene = OpenLobby();
        int applied = 0;

        foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                if (material == null)
                    continue;

                if (!AssetDatabase.GetAssetPath(material).EndsWith("M_emission.mat"))
                    continue;

                if (renderer.GetComponent<LightFlicker>() != null)
                    continue;

                var flicker = renderer.gameObject.AddComponent<LightFlicker>();
                var so = new SerializedObject(flicker);
                so.FindProperty("emissionTarget").objectReferenceValue = renderer;
                so.FindProperty("emissionMaterialIndex").intValue = i;
                so.FindProperty("settings.mode").enumValueIndex = (int)LightFlicker.Mode.Flicker;
                so.FindProperty("settings.minMultiplier").floatValue = 0.7f;
                so.FindProperty("settings.maxMultiplier").floatValue = 1f;
                so.FindProperty("settings.speed").floatValue = 3f;
                so.FindProperty("settings.seed").intValue = 11 + applied;
                so.ApplyModifiedPropertiesWithoutUndo();
                applied++;
                break;
            }
        }

        Save(scene);
        return applied;
    }

    public static int ApplyTicket05()
    {
        var scene = OpenLobby();

        PlaceFill(scene, "FillPoint_Toilet_01", new Vector3(-21f, 2.4f, -29.8f),
            new Color(0.55f, 0.7f, 0.75f, 1f), 0.7f, 6f, 0.55f, 1f, 5f, 23);

        Save(scene);
        return 1;
    }
}
