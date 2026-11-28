using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Orchestrates the RooftopNight finale:
/// 1. Player walks near the Architect -> triggers dialogue via GameEvents.ShowDialogueBox.
/// 2. When dialogue finishes -> opens EndingChoiceUI ("Hold Architect's Hand" vs "Jump").
/// 3. Plays the chosen EndingScreenSequence (per-paragraph screens with "tack" SFX) -> THE END. -> Main_menu.
/// </summary>
public class RooftopEndingController : MonoBehaviour
{
    [System.Serializable]
    public struct DialogueLine
    {
        public string speakerName;
        [TextArea(2, 4)] public string body;
        public float duration;
        public string portraitId;
    }

    [Header("Architect Proximity Trigger")]
    [SerializeField] private Transform architectTarget;
    [SerializeField] private Transform playerTarget;
    [SerializeField] private float triggerDistance = 3.5f;

    [Header("Components (auto-created if empty)")]
    [SerializeField] private EndingChoiceUI choiceUI;
    [SerializeField] private EndingScreenSequence endingSequence;

    [Header("Architect Dialogue")]
    [SerializeField] private DialogueLine[] architectDialogue = new[]
    {
        new DialogueLine
        {
            speakerName = "Architect",
            body = "You made it all the way up here.",
            duration = 3.0f,
            portraitId = ""
        },
        new DialogueLine
        {
            speakerName = "Architect",
            body = "There is nowhere left to run. Take my hand... or step into the abyss.",
            duration = 3.8f,
            portraitId = ""
        }
    };

    [Header("Decision Prompt")]
    [SerializeField] private string choicePrompt = "MAKE YOUR CHOICE";
    [SerializeField] private string optionALabel = "HOLD ARCHITECT'S HAND";
    [SerializeField] private string optionBLabel = "JUMP";

    [Header("ScriptableObject Ending Data (recommended)")]
    [SerializeField] private EndingDataSO badEndingData;
    [SerializeField] private EndingDataSO goodEndingData;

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
    [Tooltip("When enabled, opens the Choice UI immediately on Start so you can preview both endings right away.")]
    [SerializeField] private bool showChoiceOnStart = false;
    [Tooltip("Hotkeys in Play Mode: F9 = Choice UI, F10 = Good Ending, F11 = Bad Ending.")]
    [SerializeField] private bool enableDebugHotkey = true;

    private bool _triggered = false;
    private bool _waitingForDialogue = false;

    private void Awake()
    {
        if (choiceUI == null)
            choiceUI = GetComponent<EndingChoiceUI>() ?? gameObject.AddComponent<EndingChoiceUI>();

        if (endingSequence == null)
            endingSequence = GetComponent<EndingScreenSequence>() ?? gameObject.AddComponent<EndingScreenSequence>();
    }

    private void Start()
    {
        if (showChoiceOnStart && !_triggered)
        {
            _triggered = true;
            ShowDecision();
        }
    }

    private void OnEnable()
    {
        GameEvents.PopupQueueFinished += HandleDialogueFinished;
    }

    private void OnDisable()
    {
        GameEvents.PopupQueueFinished -= HandleDialogueFinished;
    }

    private void Update()
    {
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

        if (playerTarget == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTarget = player.transform;
        }

        if (playerTarget == null) return;

        float dist = Vector3.Distance(playerTarget.position, architectTarget.position);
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
        {
            _waitingForDialogue = true;
            GameEvents.IsInputBlocked = true;
            GameEvents.UIBlockingInput?.Invoke(true);

            foreach (var line in architectDialogue)
            {
                string speaker = string.IsNullOrWhiteSpace(line.speakerName) ? "Architect" : line.speakerName;
                GameEvents.ShowDialogueBox.Invoke(speaker, line.body, line.duration, line.portraitId);
            }
        }
        else
        {
            ShowDecision();
        }
    }

    public void PlayBadEnding()
    {
        if (badEndingData != null)
            endingSequence.PlayEnding(badEndingData);
        else
            endingSequence.PlayEnding(endingATitle, endingAParagraphs);
    }

    public void PlayGoodEnding()
    {
        if (goodEndingData != null)
            endingSequence.PlayEnding(goodEndingData);
        else
            endingSequence.PlayEnding(endingBTitle, endingBParagraphs);
    }

    private void HandleDialogueFinished()
    {
        if (!_waitingForDialogue) return;
        _waitingForDialogue = false;
        ShowDecision();
    }

    private void ShowDecision()
    {
        choiceUI.ShowChoices(choicePrompt, optionALabel, optionBLabel, OnChoiceSelected);
    }

    private void OnChoiceSelected(int choiceIndex)
    {
        if (choiceIndex == 0)
            PlayBadEnding();
        else
            PlayGoodEnding();
    }

    private static bool KeyPressed(KeyCode legacy, Key modern)
    {
        var kb = Keyboard.current;
        if (kb != null && kb[modern].wasPressedThisFrame) return true;
        return Input.GetKeyDown(legacy);
    }
}
