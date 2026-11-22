using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LobbyLighting
{
    const string ScenePath = "Assets/Scenes/Lobby.unity";

    public static int ApplyTicket04()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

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

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return applied;
    }
}
