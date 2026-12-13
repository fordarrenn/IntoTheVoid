using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Orchestrates the RooftopNight finale:
/// 1. Waits for RooftopIntroSequence to finish so no UI overlaps the intro.
/// 2. Triggers Architect vs Altair dialogue (proximity if Player exists, or auto-start if configured)
///    with per-line CameraSwitcher cuts (Wide, Architect, Player).
/// 3. Opens EndingChoiceUI ("Hold Architect's Hand" vs "Jump").
/// 4. Plays the chosen EndingScreenSequence -> THE END -> Main_menu.
/// </summary>
public class RooftopEndingController : MonoBehaviour
{
    public enum DialogueCameraShot
    {
        KeepCurrent = 0,
        Wide = 1,
        Architect = 2,
        Player = 3,
        Gameplay = 4
    }

    [System.Serializable]
    public struct DialogueLine
    {
        public string speakerName;
        [TextArea(2, 4)] public string body;
        public float duration;
        public string portraitId;
        public DialogueCameraShot cameraShot;
    }

    [Header("Architect Proximity Trigger")]
    [SerializeField] private Transform architectTarget;
    [SerializeField] private Transform playerTarget;
    [SerializeField] private float triggerDistance = 3.5f;

    [Header("Dialogue Cameras (auto-created at runtime if empty)")]
    [SerializeField] private Camera wideCamera;
    [SerializeField] private Camera architectCamera;
    [SerializeField] private Camera playerCamera;

    [Header("Dialogue Flow")]
    [Tooltip("Automatically starts the dialogue & camera cuts once the intro finishes.")]
    [SerializeField] private bool autoStartDialogueAfterIntro = true;
    [SerializeField] private float gapBetweenLines = 0.2f;

    [Header("Components (auto-created if empty)")]
    [SerializeField] private EndingChoiceUI choiceUI;
    [SerializeField] private EndingScreenSequence endingSequence;

    [Header("Architect & Player Dialogue")]
    [SerializeField] private DialogueLine[] architectDialogue = new[]
    {
        new DialogueLine
        {
            speakerName = "Architect",
            body = "You finally made it to the edge, Altair.",
            duration = 3.0f,
            portraitId = "architect_portrait",
            cameraShot = DialogueCameraShot.Wide
        },
        new DialogueLine
        {
            speakerName = "Altair",
            body = "Who... who are you? You dragged me all the way up here!",
            duration = 3.2f,
            portraitId = "altair_portrait",
            cameraShot = DialogueCameraShot.Player
        },
        new DialogueLine
        {
            speakerName = "Architect",
            body = "They call me the Architect. I am your last hope of ever getting out of here.",
            duration = 3.8f,
            portraitId = "architect_portrait",
            cameraShot = DialogueCameraShot.Architect
        },
        new DialogueLine
        {
            speakerName = "Altair",
            body = "My last hope? You trapped me in this nightmare... Let me go back!",
            duration = 3.0f,
            portraitId = "altair_portrait",
            cameraShot = DialogueCameraShot.Player
        },
        new DialogueLine
        {
            speakerName = "Architect",
            body = "Your body still clings to life below, Altair... barely. Without me, there is nothing left for you.",
            duration = 3.8f,
            portraitId = "architect_portrait",
            cameraShot = DialogueCameraShot.Architect
        },
        new DialogueLine
        {
            speakerName = "Architect",
            body = "Take my hand, and I will pull you free from the pain.",
            duration = 3.4f,
            portraitId = "architect_portrait",
            cameraShot = DialogueCameraShot.Architect
        },
        new DialogueLine
        {
            speakerName = "Architect",
            body = "There is nowhere left to run. Take my hand... or step into the abyss.",
            duration = 3.4f,
            portraitId = "architect_portrait",
            cameraShot = DialogueCameraShot.Wide
        }
    };

    [Header("Decision Prompt")]
    [SerializeField] private string choicePrompt = "MAKE YOUR CHOICE";
    [SerializeField] private string optionALabel = "HOLD ARCHITECT'S HAND";
    [SerializeField] private string optionBLabel = "JUMP";

    [Header("ScriptableObject Ending Data (recommended)")]
    [SerializeField] private EndingDataSO badEndingData;
    [SerializeField] private EndingDataSO goodEndingData;

    [Header("Ending Music (fallback)")]
    [SerializeField] private AudioClip badEndingMusic;
    [SerializeField] private AudioClip goodEndingMusic;

    [Header("Bad Ending — Hold Architect's Hand (fallback)")]
    [SerializeField] private string endingATitle = "BAD ENDING\nECHOES WITHIN THE VOID";
    [TextArea(2, 5)]
    [SerializeField] private string[] endingAParagraphs = new[]
    {
        "As Altair reaches out and takes The Architect’s cold grasp, pitch darkness creeps upward, enveloping his body.",
        "In the real world, the line on the hospital monitor flattens with a long, continuous tone, marking the end of his life.",
        "Yet behind the veil of reality, Altair’s consciousness never truly fades...",
        "His form twists and elongates into a jagged, wire-bound silhouette, transforming into a Dweller stripped of all identity, trapped forever to haunt the silent corridors of the VOID."
    };

    [Header("Good Ending — Jump")]
    [SerializeField] private string endingBTitle = "GOOD ENDING\nA SECOND CHANCE";
    [TextArea(2, 5)]
    [SerializeField] private string[] endingBParagraphs = new[]
    {
        "Summoning the last of his resolve, Altair shakes his head, rejecting the fate laid out before him, and steps backward off the edge of the platform into the dark abyss below.",
        "The sensation of freefall is abruptly severed by a sharp, gasping breath.",
        "Altair’s eyelids flutter open, greeted by the stinging scent of antiseptic and the rhythmic beeping of a heart rate monitor inside a quiet hospital room.",
        "Morning sunlight filters through the gaps in the blinds, illuminating a cold metal coin and a sealed letter resting on the bedside nightstand—tangible proof that he has returned, granted a second chance to truly live."
    };

    [Header("Preview / Debug")]
    [Tooltip("When enabled, opens the Choice UI immediately after the intro finishes so you can preview both endings.")]
    [SerializeField] private bool showChoiceOnStart = false;
    [Tooltip("Hotkeys in Play Mode: F9 = Choice UI, F10 = Good Ending, F11 = Bad Ending.")]
    [SerializeField] private bool enableDebugHotkey = true;

    private bool _triggered = false;
    private bool _lineFinished = false;
    private Camera _previousGameplayCamera;
    private ArchitectAnimationController _architectAnim;

    private void Awake()
    {
        if (choiceUI == null)
            choiceUI = GetComponent<EndingChoiceUI>() ?? gameObject.AddComponent<EndingChoiceUI>();

        if (endingSequence == null)
            endingSequence = GetComponent<EndingScreenSequence>() ?? gameObject.AddComponent<EndingScreenSequence>();

        EnsureArchitectAnimator();
    }

    private void OnEnable()
    {
        GameEvents.PopupQueueFinished += HandleDialogueFinished;
        RooftopIntroSequence.IntroFinished += HandleIntroFinished;
    }

    private void OnDisable()
    {
        GameEvents.PopupQueueFinished -= HandleDialogueFinished;
        RooftopIntroSequence.IntroFinished -= HandleIntroFinished;
    }

    private void Start()
    {
        if (RooftopIntroSequence.IsIntroPlaying || RooftopIntroSequence.ShouldWaitForIntro)
            return;

        EvaluatePostIntroStart();
    }

    private void HandleIntroFinished()
    {
        EvaluatePostIntroStart();
    }

    private void EvaluatePostIntroStart()
    {
        if (_triggered) return;

        if (showChoiceOnStart)
        {
            _triggered = true;
            ShowDecision();
            return;
        }

        if (autoStartDialogueAfterIntro)
            TriggerSequence();
    }

    private void Update()
    {
        if (RooftopIntroSequence.IsIntroPlaying || RooftopIntroSequence.ShouldWaitForIntro)
            return;

        if (enableDebugHotkey && !EndingScreenSequence.IsActive && !EndingChoiceUI.IsActive)
        {
            if (KeyPressed(KeyCode.F9, Key.F9))
            {
                _triggered = true;
                ShowDecision();
                return;
            }
            if (KeyPressed(KeyCode.F10, Key.F10))
            {
                _triggered = true;
                PlayGoodEnding();
                return;
            }
            if (KeyPressed(KeyCode.F11, Key.F11))
            {
                _triggered = true;
                PlayBadEnding();
                return;
            }
        }

        if (_triggered || architectTarget == null) return;

        Transform player = FindPlayerTarget();
        if (player == null) return;

        float dist = Vector3.Distance(player.position, architectTarget.position);
        if (dist <= triggerDistance)
            TriggerSequence();
    }

    public void TriggerSequence()
    {
        if (_triggered) return;
        _triggered = true;

        if (PlayerDeath.Instance != null)
            PlayerDeath.Instance.IsInvulnerable = true;

        if (architectDialogue != null && architectDialogue.Length > 0 && GameEvents.ShowDialogueBox != null)
            StartCoroutine(RunDialogueSequenceRoutine());
        else
            ShowDecision();
    }

    public void EnsureDialogueCameras(bool keepDisabled = false, bool forceReposition = false)
    {
        Vector3 archPos = architectTarget != null ? architectTarget.position : new Vector3(11.18f, 0.92f, 6.2f);
        Transform pTarget = FindPlayerTarget();
        Vector3 playerPos = pTarget != null
            ? pTarget.position
            : archPos + (architectTarget != null ? architectTarget.forward : -Vector3.forward) * 3.2f;

        Vector3 archToPlayer = playerPos - archPos;
        archToPlayer.y = 0f;
        if (archToPlayer.sqrMagnitude < 0.01f)
            archToPlayer = new Vector3(-0.7f, 0f, -0.7f);

        Vector3 dirToPlayer = archToPlayer.normalized;
        Vector3 right = Vector3.Cross(Vector3.up, dirToPlayer).normalized;
        Vector3 midPoint = Vector3.Lerp(archPos, playerPos, 0.5f) + Vector3.up * 1.25f;

        Camera template = CameraSwitcher.Current != null ? CameraSwitcher.Current : Camera.main;

        if (wideCamera == null || forceReposition)
        {
            Vector3 widePos = midPoint + right * 4.0f - dirToPlayer * 0.35f + Vector3.up * 0.6f;
            wideCamera = CreateOrFindDialogueCamera("Cam_Dialogue_Wide", widePos, midPoint, 48f, template, keepDisabled, forceReposition);
        }

        if (architectCamera == null || forceReposition)
        {
            Vector3 archFocus = archPos + Vector3.up * 2.15f;
            Vector3 archCamPos = archPos + dirToPlayer * 2.4f + right * 0.75f + Vector3.up * 2.35f;
            architectCamera = CreateOrFindDialogueCamera("Cam_Dialogue_Architect", archCamPos, archFocus, 40f, template, keepDisabled, forceReposition);
        }

        if (playerCamera == null || forceReposition)
        {
            float scaleY = pTarget != null ? pTarget.lossyScale.y : 1f;
            float bustY = 1.48f * scaleY;
            Vector3 playerFocus = playerPos + Vector3.up * bustY;
            Vector3 playerCamPos = playerPos - dirToPlayer * 1.35f - right * 0.35f + Vector3.up * (bustY + 0.12f);
            playerCamera = CreateOrFindDialogueCamera("Cam_Dialogue_Player", playerCamPos, playerFocus, 36f, template, keepDisabled, forceReposition);
        }
    }

    private IEnumerator RunDialogueSequenceRoutine()
    {
        _previousGameplayCamera = CameraSwitcher.Current != null ? CameraSwitcher.Current : Camera.main;
        EnsureDialogueCameras(keepDisabled: true);
        EnsureArchitectAnimator();
        FaceCharactersTowardEachOther();

        GameEvents.IsInputBlocked = true;
        GameEvents.UIBlockingInput?.Invoke(true);

        for (int i = 0; i < architectDialogue.Length; i++)
        {
            var line = architectDialogue[i];
            Camera shotCam = ResolveCamera(line.cameraShot);
            if (shotCam != null)
                CameraSwitcher.Activate(shotCam);

            _lineFinished = false;
            string speaker = string.IsNullOrWhiteSpace(line.speakerName) ? "Architect" : line.speakerName;
            bool isArchitect = speaker.Equals("Architect", System.StringComparison.OrdinalIgnoreCase);

            if (_architectAnim != null)
            {
                if (isArchitect)
                {
                    bool offerHand = (i == architectDialogue.Length - 1) ||
                                     (!string.IsNullOrEmpty(line.body) &&
                                      line.body.IndexOf("hand", System.StringComparison.OrdinalIgnoreCase) >= 0);
                    _architectAnim.SetState(offerHand
                        ? ArchitectAnimationController.ArchitectAnimState.OfferHand
                        : ArchitectAnimationController.ArchitectAnimState.Talking);
                }
                else
                {
                    _architectAnim.SetState(ArchitectAnimationController.ArchitectAnimState.Idle);
                }
            }

            string portraitId = string.IsNullOrWhiteSpace(line.portraitId) && isArchitect
                ? "architect_portrait"
                : line.portraitId;
            GameEvents.ShowDialogueBox?.Invoke(speaker, line.body, line.duration, portraitId);

            while (!_lineFinished)
                yield return null;

            if (gapBetweenLines > 0f)
                yield return new WaitForSecondsRealtime(gapBetweenLines);
        }

        if (wideCamera != null)
            CameraSwitcher.Activate(wideCamera);

        ShowDecision();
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
            case DialogueCameraShot.Gameplay: return _previousGameplayCamera;
            default: return null;
        }
    }

    private Transform FindPlayerTarget()
    {
        if (playerTarget != null) return playerTarget;
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerTarget = player.transform;
        return playerTarget;
    }

    private static Camera CreateOrFindDialogueCamera(
        string camName,
        Vector3 position,
        Vector3 lookAtTarget,
        float fieldOfView,
        Camera template,
        bool keepDisabled,
        bool forceReposition)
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
            cam.enabled = !keepDisabled;
        }
        else if (forceReposition)
        {
            cam.transform.position = position;
            cam.transform.LookAt(lookAtTarget, Vector3.up);
            cam.enabled = !keepDisabled;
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

    public void PlayBadEnding()
    {
        AudioClip fallback = ResolveEndingMusic(badEndingMusic, "Bad Ending Song");
        if (badEndingData != null)
            endingSequence.PlayEnding(badEndingData, null, fallback);
        else
            endingSequence.PlayEnding(endingATitle, endingAParagraphs, null, fallback);
    }

    public void PlayGoodEnding()
    {
        AudioClip fallback = ResolveEndingMusic(goodEndingMusic, "Good Ending Song");
        if (goodEndingData != null)
            endingSequence.PlayEnding(goodEndingData, null, fallback);
        else
            endingSequence.PlayEnding(endingBTitle, endingBParagraphs, null, fallback);
    }

    private static AudioClip ResolveEndingMusic(AudioClip assigned, string resourceName)
    {
        return assigned != null ? assigned : AudioUtility.LoadClip(resourceName);
    }

    private void HandleDialogueFinished()
    {
        _lineFinished = true;
    }

    private void ShowDecision()
    {
        EnsureArchitectAnimator();
        if (_architectAnim != null)
            _architectAnim.SetState(ArchitectAnimationController.ArchitectAnimState.OfferHand);

        choiceUI.ShowChoices(choicePrompt, optionALabel, optionBLabel, OnChoiceSelected);
    }

    private void EnsureArchitectAnimator()
    {
        if (_architectAnim != null || architectTarget == null) return;
        _architectAnim = architectTarget.GetComponent<ArchitectAnimationController>()
                         ?? architectTarget.gameObject.AddComponent<ArchitectAnimationController>();
    }

    private void OnChoiceSelected(int choiceIndex)
    {
        if (IsJumpChoice(choiceIndex))
            PlayGoodEnding();
        else
            PlayBadEnding();
    }

    private bool IsJumpChoice(int choiceIndex)
    {
        bool aHasJump = !string.IsNullOrEmpty(optionALabel) &&
                        optionALabel.IndexOf("JUMP", System.StringComparison.OrdinalIgnoreCase) >= 0;
        bool bHasJump = !string.IsNullOrEmpty(optionBLabel) &&
                        optionBLabel.IndexOf("JUMP", System.StringComparison.OrdinalIgnoreCase) >= 0;

        if (aHasJump || bHasJump)
            return choiceIndex == 0 ? aHasJump : bHasJump;

        return choiceIndex != 0;
    }

    private static bool KeyPressed(KeyCode legacy, Key modern)
    {
        var kb = Keyboard.current;
        if (kb != null && kb[modern].wasPressedThisFrame) return true;
        return Input.GetKeyDown(legacy);
    }
}
