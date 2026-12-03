using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RooftopSetupMenu
{
    [MenuItem("Tools/IntoTheVoid/Setup Rooftop Rain")]
    public static void SetupRooftopRain()
    {
        var existing = Object.FindAnyObjectByType<RooftopRainEffect>();
        GameObject go;
        if (existing != null)
        {
            go = existing.gameObject;
        }
        else
        {
            go = new GameObject("RooftopRain");
            Undo.RegisterCreatedObjectUndo(go, "Create RooftopRain");
            existing = go.AddComponent<RooftopRainEffect>();
        }

        existing.BuildOrRebuild();
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
    }

    [MenuItem("Tools/IntoTheVoid/Setup Rooftop Intro")]
    public static void SetupRooftopIntro()
    {
        var existing = Object.FindAnyObjectByType<RooftopIntroSequence>();
        GameObject go;
        if (existing != null)
        {
            go = existing.gameObject;
        }
        else
        {
            go = new GameObject("RooftopIntro");
            Undo.RegisterCreatedObjectUndo(go, "Create RooftopIntro");
            go.AddComponent<RooftopIntroSequence>();
        }

        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
    }

    [MenuItem("Tools/IntoTheVoid/Setup Rooftop Dialogue & Cameras")]
    public static void SetupRooftopDialogueAndCameras()
    {
        var controller = Object.FindAnyObjectByType<RooftopEndingController>();
        if (controller == null)
        {
            EditorUtility.DisplayDialog(
                "RooftopEndingController Not Found",
                "Open RooftopNight.unity (with RooftopEndingManager) first.",
                "OK");
            return;
        }

        var so = new SerializedObject(controller);
        var archProp = so.FindProperty("architectTarget");
        Transform archTf = archProp != null ? archProp.objectReferenceValue as Transform : null;
        if (archTf == null)
        {
            var archGo = GameObject.Find("architect [colored]");
            if (archGo != null) archTf = archGo.transform;
        }

        if (archTf != null && archTf.GetComponent<ArchitectAnimationController>() == null)
            Undo.AddComponent<ArchitectAnimationController>(archTf.gameObject);

        Vector3 archPos = archTf != null ? archTf.position : new Vector3(11.18f, 0.92f, 6.2f);
        Vector3 forward = archTf != null ? archTf.forward : -Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = new Vector3(-0.7f, 0f, -0.7f);
        forward.Normalize();

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Vector3 playerPos = archPos + forward * 3.2f;
        var hits = Physics.RaycastAll(new Vector3(playerPos.x, archPos.y + 5f, playerPos.z), Vector3.down, 20f);
        float bestY = float.NegativeInfinity;
        foreach (var h in hits)
        {
            if (player != null && h.transform.IsChildOf(player.transform)) continue;
            if (archTf != null && h.transform.IsChildOf(archTf)) continue;
            if (h.point.y > bestY) bestY = h.point.y;
        }
        playerPos.y = bestY > float.NegativeInfinity ? bestY : 0f;

        if (player == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Material and Art/Characters/Prefabs/Player.prefab");
            if (prefab != null)
            {
                player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Undo.RegisterCreatedObjectUndo(player, "Spawn Rooftop Player");
            }
        }

        if (player != null)
        {
            Undo.RecordObject(player.transform, "Position Rooftop Player");
            player.transform.position = playerPos;
            Vector3 lookDir = archPos - playerPos;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.001f)
                player.transform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);

            var playerListener = player.GetComponentInChildren<AudioListener>(true);
            if (playerListener != null)
                playerListener.enabled = false;

            so.FindProperty("playerTarget").objectReferenceValue = player.transform;
        }

        so.FindProperty("showChoiceOnStart").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            Vector3 archToPlayer = playerPos - archPos;
            archToPlayer.y = 0f;
            if (archToPlayer.sqrMagnitude < 0.01f) archToPlayer = forward;
            Vector3 dirToPlayer = archToPlayer.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, dirToPlayer).normalized;
            Vector3 midPoint = Vector3.Lerp(archPos, playerPos, 0.5f) + Vector3.up * 1.25f;

            Undo.RecordObject(mainCam.transform, "Frame Rooftop Main Camera");
            mainCam.transform.position = midPoint + right * 5.2f + dirToPlayer * 1.4f + Vector3.up * 1.4f;
            mainCam.transform.LookAt(midPoint, Vector3.up);
        }

        controller.EnsureDialogueCameras(keepDisabled: true, forceReposition: true);

        so.Update();
        var wideGo = GameObject.Find("Cam_Dialogue_Wide");
        var archCamGo = GameObject.Find("Cam_Dialogue_Architect");
        var playerGo = GameObject.Find("Cam_Dialogue_Player");
        if (wideGo != null) so.FindProperty("wideCamera").objectReferenceValue = wideGo.GetComponent<Camera>();
        if (archCamGo != null) so.FindProperty("architectCamera").objectReferenceValue = archCamGo.GetComponent<Camera>();
        if (playerGo != null) so.FindProperty("playerCamera").objectReferenceValue = playerGo.GetComponent<Camera>();
        so.ApplyModifiedPropertiesWithoutUndo();

        Selection.activeGameObject = controller.gameObject;
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
    }
}
