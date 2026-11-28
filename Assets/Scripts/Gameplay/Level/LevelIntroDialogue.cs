using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelIntroDialogue : MonoBehaviour
{
    [System.Serializable]
    public struct DialogueLine
    {
        public string speakerName;
        public string title;
        [TextArea(2, 4)]
        public string body;
        public float duration;
        public string portraitId;
    }

    [Header("Settings")]
    [SerializeField] private DialogueSequenceSO sequence;
    [SerializeField] private float initialDelay = 0.4f;
    [SerializeField] private bool onlyOncePerSession = false;

    [Header("Dialogue Sequence")]
    [SerializeField] private DialogueLine[] lines = new DialogueLine[]
    {
        new DialogueLine { speakerName = "Altair", title = "", body = "Ugh... my head...", duration = 2.5f, portraitId = "altair_portrait" },
        new DialogueLine { speakerName = "Altair", title = "", body = "Where... am I?", duration = 2.5f, portraitId = "altair_portrait" },
        new DialogueLine { speakerName = "Altair", title = "", body = "Is that a letter?", duration = 2.0f, portraitId = "altair_portrait" }
    };

    private static bool _hasPlayedInSession = false;
    private bool _sequenceActive = false;

    void Awake()
    {
        if (onlyOncePerSession && _hasPlayedInSession) return;
        GameEvents.IsInputBlocked = true;
    }

    void OnEnable()
    {
        GameEvents.PopupQueueFinished += OnDialogueComplete;
    }

    void OnDisable()
    {
        GameEvents.PopupQueueFinished -= OnDialogueComplete;
        if (_sequenceActive)
        {
            GameEvents.IsInputBlocked = false;
            _sequenceActive = false;
        }
    }

    IEnumerator Start()
    {
        if (onlyOncePerSession && _hasPlayedInSession) yield break;
        _hasPlayedInSession = true;
        _sequenceActive = true;

        GameEvents.IsInputBlocked = true;

        if (sequence == null)
            sequence = Resources.Load<DialogueSequenceSO>("Data/Dialogue_Level01_Intro");

        float delay = sequence != null ? sequence.initialDelay : initialDelay;
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        if (sequence != null && sequence.lines != null && sequence.lines.Length > 0)
        {
            foreach (var line in sequence.lines)
            {
                string speaker = string.IsNullOrWhiteSpace(line.speakerName) ? "Altair" : line.speakerName;
                string portrait = string.IsNullOrWhiteSpace(line.portraitId) ? "altair_portrait" : line.portraitId;
                GameEvents.ShowDialogueBox?.Invoke(speaker, line.body, line.duration, portrait);
            }
        }
        else if (lines != null && lines.Length > 0)
        {
            foreach (var line in lines)
            {
                string speaker = string.IsNullOrWhiteSpace(line.speakerName) ? "Altair" : line.speakerName;
                string portrait = string.IsNullOrWhiteSpace(line.portraitId) ? "altair_portrait" : line.portraitId;
                GameEvents.ShowDialogueBox?.Invoke(speaker, line.body, line.duration, portrait);
            }
        }
        else
        {
            OnDialogueComplete();
        }
    }

    void OnDialogueComplete()
    {
        if (!_sequenceActive) return;
        _sequenceActive = false;
        GameEvents.IsInputBlocked = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoEnsureOnLevelLoad()
    {
        var activeScene = SceneManager.GetActiveScene();
        if (activeScene.name == "Level_01")
            EnsureInScene();

        SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (scene.name == "Level_01")
            {
                EnsureInScene();
            }
        };
    }

    static void EnsureInScene()
    {
        if (FindAnyObjectByType<LevelIntroDialogue>() == null)
        {
            var levelManager = GameObject.Find("LevelManager");
            if (levelManager != null)
            {
                levelManager.AddComponent<LevelIntroDialogue>();
            }
            else
            {
                var go = new GameObject("LevelIntroDialogue");
                go.AddComponent<LevelIntroDialogue>();
            }
        }
    }
}
