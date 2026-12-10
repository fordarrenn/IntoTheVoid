using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Orchestrates the Ballroom confrontation between Altair and the shrouded Architect ("???")
/// in Lobby.unity, ending with Altair being grabbed and dragged up to RooftopNight.
/// Auto-attaches to the "Architect" object whenever Lobby loads (including via Bootstrap).
/// </summary>
[DisallowMultipleComponent]
public class BallroomArchitectEncounter : MonoBehaviour
{
    private const string LobbySceneName = "Lobby";
    private const string RooftopSceneName = "RooftopNight";
    private const string ArchitectObjectName = "Architect";

    public enum DialogueCameraShot
    {
        KeepCurrent = 0,
        Wide = 1,
        Architect = 2,
        Player = 3
    }

    [Serializable]
    public struct DialogueLine
    {
        public string speakerName;
        [TextArea(2, 4)] public string body;
        public float duration;
        public string portraitId;
        public DialogueCameraShot cameraShot;
    }

    [Header("Trigger")]
    [SerializeField] private Transform architectTarget;
    [SerializeField] private Transform playerTarget;
    [SerializeField] private float triggerDistance = 5.2f;
    [SerializeField] private float maxVerticalDelta = 4.0f;

    [Header("Dialogue Cameras (auto-created at runtime if empty)")]
    [SerializeField] private Camera wideCamera;
    [SerializeField] private Camera architectCamera;
    [SerializeField] private Camera playerCamera;

    [Header("Flow & Transition")]
    [SerializeField] private float gapBetweenLines = 0.2f;
    [SerializeField] private float fadeToBlackDuration = 1.15f;
    [SerializeField] private float holdBlackBeforeLoad = 0.25f;
    [SerializeField] private string nextSceneName = RooftopSceneName;

    [Header("Ballroom Dialogue (leads directly into RooftopNight drag intro)")]
    [SerializeField] private DialogueLine[] ballroomDialogue = new[]
    {
        new DialogueLine
        {
            speakerName = "Altair",
            body = "Someone's standing on the stage... Hey! Who are you?!",
            duration = 2.8f,
            portraitId = "altair_portrait",
            cameraShot = DialogueCameraShot.Player
        },
        new DialogueLine
        {
            speakerName = "???",
            body = "You unlocked every room, Altair. Even after reading the letters, you still came this far.",
            duration = 3.8f,
            portraitId = "architect_portrait",
            cameraShot = DialogueCameraShot.Architect
        },
        new DialogueLine
        {
            speakerName = "Altair",
            body = "That contract, the restraints—what are you people hiding from me?!",
            duration = 3.4f,
            portraitId = "altair_portrait",
            cameraShot = DialogueCameraShot.Player
        },
        new DialogueLine
        {
            speakerName = "???",
            body = "You won't find your answers on this floor. Everything you're running from ends upstairs.",
            duration = 3.6f,
            portraitId = "architect_portrait",
            cameraShot = DialogueCameraShot.Architect
        },
        new DialogueLine
        {
            speakerName = "???",
            body = "Enough talking. We're going up to the roof.",
            duration = 3.0f,
            portraitId = "architect_portrait",
            cameraShot = DialogueCameraShot.Wide
        },
        new DialogueLine
        {
            speakerName = "Altair",
            body = "Wait—don't touch me! Let go—!",
            duration = 2.2f,
            portraitId = "altair_portrait",
            cameraShot = DialogueCameraShot.Player
        }
    };

    private static BallroomArchitectEncounter _activeInstance;

    private bool _triggered;
    private bool _transitioningScene;
    private bool _lineFinished;
    private ArchitectAnimationController _architectAnim;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoEnsureOnSceneLoad()
    {
        EnsureForScene(SceneManager.GetActiveScene().name);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureForScene(scene.name);
    }

    private static void EnsureForScene(string sceneName)
    {
        if (!string.Equals(sceneName, LobbySceneName, StringComparison.Ordinal))
            return;

        if (FindAnyObjectByType<BallroomArchitectEncounter>() != null)
            return;

        GameObject architectGo = GameObject.Find(ArchitectObjectName);
        if (architectGo == null)
        {
            Debug.LogWarning("[BallroomArchitectEncounter] Could not find 'Architect' in Lobby scene.");
            return;
        }

        architectGo.AddComponent<BallroomArchitectEncounter>();
    }

    private void Awake()
    {
        if (_activeInstance != null && _activeInstance != this)
        {
            enabled = false;
            return;
        }
        _activeInstance = this;

        if (architectTarget == null)
            architectTarget = ResolveArchitectTransform();

        EnsureArchitectAnimator();
    }

    private void OnEnable()
    {
        GameEvents.PopupQueueFinished += HandleDialogueFinished;
    }

    private void OnDisable()
    {
        GameEvents.PopupQueueFinished -= HandleDialogueFinished;
    }

    private void OnDestroy()
    {
        if (_activeInstance == this)
            _activeInstance = null;

        if (_triggered && !_transitioningScene)
        {
            GameEvents.IsInputBlocked = false;
            GameEvents.UIBlockingInput?.Invoke(false);
        }
    }

    private void Update()
    {
        if (_triggered) return;
        if (GameEvents.IsInputBlocked || PopupUI.IsOpen) return;
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;

        Transform arch = architectTarget != null ? architectTarget : ResolveArchitectTransform();
        Transform player = FindPlayerTarget();
        if (arch == null || player == null) return;

        float verticalDelta = Mathf.Abs(player.position.y - arch.position.y);
        if (verticalDelta > maxVerticalDelta) return;

        float horizontalDist = Vector2.Distance(
            new Vector2(player.position.x, player.position.z),
            new Vector2(arch.position.x, arch.position.z));

        if (horizontalDist <= triggerDistance)
            TriggerEncounter();
    }

    public void TriggerEncounter()
    {
        if (_triggered) return;
        _triggered = true;

        StartCoroutine(RunEncounterRoutine());
    }

    private IEnumerator RunEncounterRoutine()
    {
        GameEvents.InteractPromptHidden?.Invoke();
        GameEvents.IsInputBlocked = true;
        GameEvents.UIBlockingInput?.Invoke(true);

        if (PlayerDeath.Instance != null)
            PlayerDeath.Instance.IsInvulnerable = true;

        if (architectTarget == null)
            architectTarget = ResolveArchitectTransform();

        EnsureArchitectAnimator();
        FaceCharactersTowardEachOther();
        EnsureDialogueCameras();

        if (ballroomDialogue != null && ballroomDialogue.Length > 0 && GameEvents.ShowDialogueBox != null)
        {
            for (int i = 0; i < ballroomDialogue.Length; i++)
            {
                var line = ballroomDialogue[i];
                Camera shotCam = ResolveCamera(line.cameraShot);
                if (shotCam != null)
                    CameraSwitcher.Activate(shotCam);

                UpdateArchitectPoseForLine(i, line);

                _lineFinished = false;
                string speaker = string.IsNullOrWhiteSpace(line.speakerName) ? "???" : line.speakerName;
                string portraitId = string.IsNullOrWhiteSpace(line.portraitId)
                    ? (IsArchitectSpeaker(speaker) ? "architect_portrait" : "altair_portrait")
                    : line.portraitId;

                GameEvents.ShowDialogueBox.Invoke(speaker, line.body, line.duration, portraitId);

                while (!_lineFinished)
                    yield return null;

                if (gapBetweenLines > 0f && i < ballroomDialogue.Length - 1)
                    yield return new WaitForSecondsRealtime(gapBetweenLines);
            }
        }

        yield return TransitionToRooftopRoutine();
    }

    private void UpdateArchitectPoseForLine(int index, DialogueLine line)
    {
        if (_architectAnim == null) return;

        if (!IsArchitectSpeaker(line.speakerName))
        {
            // Keep his arm extended during Altair's final reaction after being grabbed.
            if (index == ballroomDialogue.Length - 1)
                _architectAnim.SetState(ArchitectAnimationController.ArchitectAnimState.OfferHand);
            else
                _architectAnim.SetState(ArchitectAnimationController.ArchitectAnimState.Idle);
            return;
        }

        bool isGrabLine = !string.IsNullOrEmpty(line.body) &&
                          (line.body.IndexOf("roof", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           index >= ballroomDialogue.Length - 2);

        _architectAnim.SetState(isGrabLine
            ? ArchitectAnimationController.ArchitectAnimState.OfferHand
            : ArchitectAnimationController.ArchitectAnimState.Talking);
    }

    private IEnumerator TransitionToRooftopRoutine()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.StopMusic();

        Canvas fadeCanvas = HorrorUI.Overlay("BallroomToRooftopFade", 320);
        Color bg = HorrorUI.Bg;
        Image black = HorrorUI.Image(fadeCanvas.transform, "Background", new Color(bg.r, bg.g, bg.b, 0f), true);

        float dur = Mathf.Max(0.05f, fadeToBlackDuration);
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float alpha = Mathf.Lerp(0f, bg.a, Mathf.Clamp01(t / dur));
            black.color = new Color(bg.r, bg.g, bg.b, alpha);
            yield return null;
        }
        black.color = bg;

        if (holdBlackBeforeLoad > 0f)
            yield return new WaitForSecondsRealtime(holdBlackBeforeLoad);

        _transitioningScene = true;
        string targetScene = string.IsNullOrEmpty(nextSceneName) ? RooftopSceneName : nextSceneName;
        SceneManager.LoadScene(targetScene);
    }

    private void EnsureDialogueCameras()
    {
        if (architectTarget == null) return;

        Transform pTarget = FindPlayerTarget();
        Vector3 archPos = architectTarget.position;
        Vector3 playerPos = pTarget != null
            ? pTarget.position
            : archPos + architectTarget.forward * 3.2f;

        Vector3 archToPlayer = playerPos - archPos;
        archToPlayer.y = 0f;
        if (archToPlayer.sqrMagnitude < 0.01f)
            archToPlayer = Vector3.forward;

        Vector3 dirToPlayer = archToPlayer.normalized;
        Vector3 right = Vector3.Cross(Vector3.up, dirToPlayer).normalized;
        Vector3 midPoint = Vector3.Lerp(archPos, playerPos, 0.5f) + Vector3.up * 1.25f;

        Camera template = CameraSwitcher.Current != null ? CameraSwitcher.Current : Camera.main;

        if (wideCamera == null)
        {
            Vector3 wideFocus = midPoint;
            Vector3 wideDesired = midPoint + right * 2.8f - dirToPlayer * 0.45f + Vector3.up * 0.5f;
            wideCamera = CreateDialogueCamera(
                "Cam_BallroomDialogue_Wide",
                ResolveObstructionFreePosition(wideFocus, wideDesired),
                wideFocus,
                50f,
                template);
        }

        if (architectCamera == null)
        {
            Vector3 archFocus = archPos + Vector3.up * 2.0f;
            Vector3 archDesired = archPos + dirToPlayer * 2.35f + right * 0.7f + Vector3.up * 2.15f;
            architectCamera = CreateDialogueCamera(
                "Cam_BallroomDialogue_Architect",
                ResolveObstructionFreePosition(archFocus, archDesired),
                archFocus,
                42f,
                template);
        }

        if (playerCamera == null)
        {
            float scaleY = pTarget != null ? pTarget.lossyScale.y : 1f;
            float bustY = 1.48f * scaleY;
            Vector3 playerFocus = playerPos + Vector3.up * bustY;
            Vector3 playerDesired = playerPos - dirToPlayer * 1.45f - right * 0.35f + Vector3.up * (bustY + 0.14f);
            playerCamera = CreateDialogueCamera(
                "Cam_BallroomDialogue_Player",
                ResolveObstructionFreePosition(playerFocus, playerDesired),
                playerFocus,
                38f,
                template);
        }
    }

    private Vector3 ResolveObstructionFreePosition(Vector3 focus, Vector3 desiredPos)
    {
        Vector3 delta = desiredPos - focus;
        float dist = delta.magnitude;
        if (dist < 0.05f) return desiredPos;

        Vector3 dir = delta / dist;
        RaycastHit[] hits = Physics.RaycastAll(focus, dir, dist, ~0, QueryTriggerInteraction.Ignore);
        float closest = dist;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null) continue;
            if (architectTarget != null && col.transform.IsChildOf(architectTarget)) continue;
            if (playerTarget != null && col.transform.IsChildOf(playerTarget)) continue;

            if (hits[i].distance < closest && hits[i].distance > 0.4f)
                closest = hits[i].distance;
        }

        if (closest < dist)
            return focus + dir * Mathf.Max(0.4f, closest - 0.25f);

        return desiredPos;
    }

    private static Camera CreateDialogueCamera(
        string camName,
        Vector3 position,
        Vector3 lookAtTarget,
        float fieldOfView,
        Camera template)
    {
        var existingGo = GameObject.Find(camName);
        Camera cam = existingGo != null ? existingGo.GetComponent<Camera>() : null;
        if (cam == null)
        {
            var go = new GameObject(camName);
            go.transform.position = position;
            go.transform.LookAt(lookAtTarget, Vector3.up);
            cam = go.AddComponent<Camera>();
            var listener = go.AddComponent<AudioListener>();
            listener.enabled = false;
            cam.enabled = false;
        }
        else
        {
            cam.transform.position = position;
            cam.transform.LookAt(lookAtTarget, Vector3.up);
            cam.enabled = false;
        }

        if (template != null)
        {
            cam.clearFlags = template.clearFlags;
            cam.backgroundColor = template.backgroundColor;
            cam.cullingMask = template.cullingMask;
            cam.nearClipPlane = template.nearClipPlane;
            cam.farClipPlane = template.farClipPlane;
        }
        cam.fieldOfView = fieldOfView;

        var urpData = cam.GetComponent<UniversalAdditionalCameraData>()
                      ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        urpData.renderPostProcessing = true;

        return cam;
    }

    private void FaceCharactersTowardEachOther()
    {
        Transform pTarget = FindPlayerTarget();
        if (pTarget == null || architectTarget == null) return;

        Vector3 toArch = architectTarget.position - pTarget.position;
        toArch.y = 0f;
        if (toArch.sqrMagnitude > 0.001f)
            pTarget.rotation = Quaternion.LookRotation(toArch.normalized, Vector3.up);

        Vector3 toPlayer = pTarget.position - architectTarget.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude > 0.001f)
            architectTarget.rotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
    }

    private Camera ResolveCamera(DialogueCameraShot shot)
    {
        switch (shot)
        {
            case DialogueCameraShot.Wide: return wideCamera;
            case DialogueCameraShot.Architect: return architectCamera;
            case DialogueCameraShot.Player: return playerCamera;
            default: return null;
        }
    }

    private Transform ResolveArchitectTransform()
    {
        if (string.Equals(gameObject.name, ArchitectObjectName, StringComparison.OrdinalIgnoreCase))
            return transform;

        var found = GameObject.Find(ArchitectObjectName);
        return found != null ? found.transform : transform;
    }

    private Transform FindPlayerTarget()
    {
        if (playerTarget != null) return playerTarget;
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerTarget = player.transform;
        return playerTarget;
    }

    private void EnsureArchitectAnimator()
    {
        if (_architectAnim != null || architectTarget == null) return;
        _architectAnim = architectTarget.GetComponent<ArchitectAnimationController>()
                         ?? architectTarget.gameObject.AddComponent<ArchitectAnimationController>();
    }

    private static bool IsArchitectSpeaker(string speaker)
    {
        return string.IsNullOrWhiteSpace(speaker)
               || speaker.Equals("???", StringComparison.Ordinal)
               || speaker.Equals("Architect", StringComparison.OrdinalIgnoreCase);
    }

    private void HandleDialogueFinished()
    {
        _lineFinished = true;
    }
}
