using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the introductory sequence when Level 1 begins.
/// Locks player movement and interaction, plays the player's inner dialogue,
/// and restores control once the thoughts conclude.
/// </summary>
public class LevelIntroDialogue : MonoBehaviour
{
    [System.Serializable]
    public struct DialogueLine
    {
        [Tooltip("Header/Category label, e.g. 'Thought', 'Awakening'")]
        public string title;

        [TextArea(2, 4)]
        [Tooltip("The inner dialogue line from the player's perspective")]
        public string body;

        [Tooltip("How long (in seconds) this line stays on screen before auto-advancing")]
        public float duration;
    }

    [Header("Settings")]
    [Tooltip("Small delay after scene loads before the first thought appears")]
    [SerializeField] private float initialDelay = 0.4f;

    [Tooltip("Should this sequence only trigger once per game session? (False = triggers every time Level 1 is loaded)")]
    [SerializeField] private bool onlyOncePerSession = false;

    [Header("Dialogue Sequence")]
    [SerializeField] private DialogueLine[] lines = new DialogueLine[]
    {
        new DialogueLine { title = "", body = "Ugh... my head...", duration = 2.5f },
        new DialogueLine { title = "", body = "Where... am I?", duration = 2.5f },
        new DialogueLine { title = "", body = "Is that a letter?", duration = 2.0f }
    };

    private static bool _hasPlayedInSession = false;
    private bool _sequenceActive = false;

    void Awake()
    {
        if (onlyOncePerSession && _hasPlayedInSession) return;

        // 1. Player terbangun di kamar hotel, tidak bisa bergerak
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

        // Pastikan input tetap terkunci dari awal
        GameEvents.IsInputBlocked = true;

        if (initialDelay > 0f)
            yield return new WaitForSecondsRealtime(initialDelay);

        // 2. Munculkan inner dialogue berurutan dengan durasi masing-masing
        if (lines != null && lines.Length > 0)
        {
            foreach (var line in lines)
            {
                GameEvents.ShowPopupWithDuration?.Invoke(line.title, line.body, line.duration);
            }
        }
        else
        {
            // Fallback jika tidak ada baris dialog
            OnDialogueComplete();
        }
    }

    void OnDialogueComplete()
    {
        if (!_sequenceActive) return;
        _sequenceActive = false;

        // 3. Baru player bisa bergerak setelah inner dialog selesai
        GameEvents.IsInputBlocked = false;
        Debug.Log("[LevelIntroDialogue] Inner dialogue complete. Player movement enabled.");
    }

    // Auto-init fallback whenever Level_01 loads
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoEnsureOnLevelLoad()
    {
        var activeScene = SceneManager.GetActiveScene();
        if (activeScene.name == "Level_01")
        {
            EnsureInScene();
        }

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
                Debug.Log("[LevelIntroDialogue] Attached to existing LevelManager.");
            }
            else
            {
                var go = new GameObject("LevelIntroDialogue");
                go.AddComponent<LevelIntroDialogue>();
                Debug.Log("[LevelIntroDialogue] Created auto GameObject in scene.");
            }
        }
    }
}
