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
            new Color(0.55f, 0.7f, 0.75f, 1f), 0.7f, 4f, 0.55f, 1f, 5f, 23);

        Save(scene);
        return 1;
    }

    static GameObject PlaceHero(Scene scene, string name, Vector3 position, float intensity, float range, float angle)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HeroPrefabPath);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        go.name = name;
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, 0f, 0f));

        var light = go.GetComponent<Light>();
        light.intensity = intensity;
        light.range = range;
        light.spotAngle = angle;
        return go;
    }

    public static int ApplyTicket06()
    {
        var scene = OpenLobby();

        PlaceHero(scene, "HeroSpot_Koridor_01", new Vector3(-34.4f, 2.4f, -34f), 2f, 12f, 65f);
        PlaceHero(scene, "HeroSpot_Koridor_02", new Vector3(-34.4f, 2.4f, -21f), 2f, 12f, 65f);
        PlaceFill(scene, "FillPoint_Koridor_01", new Vector3(-34.4f, 2f, -27.5f),
            new Color(1f, 0.72f, 0.42f, 1f), 0.5f, 2.8f, 0.8f, 1f, 2.2f, 41);

        Save(scene);
        return 3;
    }

    static int ApplyPractical(string materialPathFragment, int seed, float minMultiplier, float maxMultiplier, float speed)
    {
        int applied = 0;

        foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                if (material == null)
                    continue;

                if (!AssetDatabase.GetAssetPath(material).Contains(materialPathFragment))
                    continue;

                if (renderer.GetComponent<LightFlicker>() != null)
                    continue;

                var flicker = renderer.gameObject.AddComponent<LightFlicker>();
                var so = new SerializedObject(flicker);
                so.FindProperty("emissionTarget").objectReferenceValue = renderer;
                so.FindProperty("emissionMaterialIndex").intValue = i;
                so.FindProperty("settings.mode").enumValueIndex = (int)LightFlicker.Mode.Flicker;
                so.FindProperty("settings.minMultiplier").floatValue = minMultiplier;
                so.FindProperty("settings.maxMultiplier").floatValue = maxMultiplier;
                so.FindProperty("settings.speed").floatValue = speed;
                so.FindProperty("settings.seed").intValue = seed;
                so.ApplyModifiedPropertiesWithoutUndo();
                applied++;
                break;
            }
        }

        return applied;
    }

    public static int ApplyTicket07()
    {
        var scene = OpenLobby();

        PlaceHero(scene, "HeroSpot_Restaurant_01", new Vector3(-28.5f, 2.4f, -21f), 2f, 10f, 70f);
        PlaceHero(scene, "HeroSpot_Restaurant_02", new Vector3(-20f, 2.4f, -20f), 2f, 10f, 70f);
        PlaceFill(scene, "FillPoint_Restaurant_01", new Vector3(-24f, 2.2f, -22.5f),
            new Color(1f, 0.72f, 0.42f, 1f), 0.5f, 4f, 0.8f, 1f, 1.8f, 53);

        int practicals = ApplyPractical("JukeBox", 71, 0.7f, 1f, 1.2f);

        Save(scene);
        return 3 + practicals;
    }

    public static int ApplyTicket08()
    {
        var scene = OpenLobby();
        var warm = new Color(1f, 0.72f, 0.42f, 1f);

        PlaceFill(scene, "FillPoint_KoridorPeghubung_01", new Vector3(-40.4f, 2.8f, -33.4f), warm, 0.45f, 5f, 0.85f, 1f, 1.5f, 61);
        PlaceFill(scene, "FillPoint_RuangStaff_01", new Vector3(-40.4f, 2.8f, -23.1f), warm, 0.45f, 5f, 0.85f, 1f, 1.5f, 62);
        PlaceFill(scene, "FillPoint_Janitor_01", new Vector3(-29.35f, 2.4f, -32.9f), warm, 0.35f, 3.5f, 0.9f, 1f, 1.6f, 63);
        PlaceFill(scene, "FillPoint_Lift_01", new Vector3(-30.95f, 2.4f, -29.83f), warm, 0.3f, 2.5f, 0.9f, 1f, 1.6f, 64);
        PlaceFill(scene, "FillPoint_Tangga_01", new Vector3(-30.5f, 2.4f, -24.5f), warm, 0.35f, 4f, 0.9f, 1f, 1.6f, 65);

        Save(scene);
        return 5;
    }

    static readonly string[] Areas =
    {
        "Lobby", "Ballroom", "Restaurant & Bar", "Toilet", "Koridor",
        "Koridor Penghubung", "Ruang Staff", "Janitor", "Lift", "Tangga", "Global"
    };

    static string AreaFor(string name)
    {
        if (name == "Directional Light") return "Global";
        if (name.Contains("KoridorPeghubung")) return "Koridor Penghubung";
        if (name.Contains("Lobby")) return "Lobby";
        if (name.Contains("Ballroom")) return "Ballroom";
        if (name.Contains("Restaurant")) return "Restaurant & Bar";
        if (name.Contains("Toilet")) return "Toilet";
        if (name.Contains("Koridor")) return "Koridor";
        if (name.Contains("RuangStaff")) return "Ruang Staff";
        if (name.Contains("Janitor")) return "Janitor";
        if (name.Contains("Lift")) return "Lift";
        if (name.Contains("Tangga")) return "Tangga";
        return null;
    }

    public static string OrganizeLighting()
    {
        var scene = OpenLobby();

        var root = GameObject.Find("Lighting");
        if (root == null)
            root = new GameObject("Lighting");
        root.transform.SetParent(null, true);

        var parents = new System.Collections.Generic.Dictionary<string, Transform>();
        foreach (var area in Areas)
        {
            var existing = root.transform.Find(area);
            var go = existing != null ? existing.gameObject : new GameObject(area);
            go.transform.SetParent(root.transform, false);
            parents[area] = go.transform;
        }

        var counts = new System.Collections.Generic.Dictionary<string, int>();

        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            var area = AreaFor(light.gameObject.name);
            if (area == null)
                continue;

            light.transform.SetParent(parents[area], true);
            counts.TryGetValue(area, out int count);
            counts[area] = count + 1;
        }

        Save(scene);

        string result = "Lighting organized:";
        foreach (var area in Areas)
        {
            counts.TryGetValue(area, out int count);
            result += "\n" + area + "=" + count;
        }
        return result;
    }

    public static string VerifyTicket09()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string result = "scene=" + scene.name +
            "\nambientMode=" + RenderSettings.ambientMode +
            " ambient=" + RenderSettings.ambientLight +
            " fog=" + RenderSettings.fog;

        bool directionalInactive = false;
        int activeLights = 0;
        int shadowed = 0;

        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            if (light.gameObject.name == "Directional Light")
                directionalInactive = !light.gameObject.activeInHierarchy;

            if (!light.isActiveAndEnabled)
                continue;

            activeLights++;
            if (light.shadows != LightShadows.None)
                shadowed++;
        }

        var rp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        var shadowAtlas = new SerializedObject(rp).FindProperty("m_AdditionalLightsShadowmapResolution").intValue;

        int ppOn = 0;
        foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            var data = camera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (data != null && data.renderPostProcessing)
                ppOn++;
        }

        var emissionMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material and Art/Objects/Low Poly Bedroom Asset Pack/Kyle Fuji/Materials/M_emission.mat");
        var glowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material and Art/Objects/Pegasus Studios/Elegant Interior Decor 3D Models Pack/Resources/Materials/Glow Red.mat");

        result += "\ndirectionalInactive=" + directionalInactive +
            " activeLights=" + activeLights +
            " shadowed=" + shadowed +
            " shadowAtlas=" + shadowAtlas +
            " camerasWithPostProcessing=" + ppOn;
        result += "\nM_emission=" + (emissionMat != null ? emissionMat.GetColor("_EmissionColor").ToString() : "missing") +
            " glowRed=" + (glowMat != null ? glowMat.GetColor("_EmissionColor").ToString() : "missing");
        result += "\nframe=" + Time.frameCount + " time=" + Time.time.ToString("F2");

        return result;
    }
}
