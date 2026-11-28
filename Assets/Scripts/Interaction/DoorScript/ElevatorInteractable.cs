using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ElevatorInteractable : MonoBehaviour, IInteractable
{
    [Header("Key Requirement")]
    [SerializeField] string requiredKeyId = "Key_01";

    [Header("References")]
    [SerializeField] ElevatorDoors elevatorDoors;

    [Header("Popup Text")]
    [SerializeField] string lockedText   = "The elevator won't budge. I need a key.";
    [SerializeField] string promptText   = "Open Elevator";

    [Header("Level Sting")]
    [SerializeField] AudioClip elevatorDing;
    [SerializeField] AudioClip chainNoise;
    [SerializeField] AudioClip transitionSfx;
    [SerializeField] bool playChainNoise = true;
    [SerializeField] float fadeDuration = 1.5f;
    [SerializeField] string levelTitle = "LEVEL 2\nTHE CHAIN";
    [SerializeField] string targetScene = "Level_02";

    public static bool AcceptsMenuReturn { get; private set; }

    private static bool _sequenceRunning = false;

    private bool _unlocked = false;
    private bool _returnReady;
    private float _lastLockedPromptTime = -999f;
    private Canvas _stingCanvas;
    private Image _black;
    private TextMeshProUGUI _title;
    private CanvasGroup _menuHint;

    void Awake()
    {
        _sequenceRunning = false;
        AcceptsMenuReturn = false;

        if (elevatorDoors == null)
            elevatorDoors = GetComponent<ElevatorDoors>() ?? GetComponentInParent<ElevatorDoors>() ?? GetComponentInChildren<ElevatorDoors>();

        // If in Level_02, enforce defaults for Lobby transition
        if (SceneManager.GetActiveScene().name == "Level_02")
        {
            targetScene = "Lobby";
            if (string.IsNullOrEmpty(levelTitle) || levelTitle.Contains("LEVEL 2"))
                levelTitle = "LOBBY";
            playChainNoise = false;
            transitionSfx = null; // In Level 2 -> Lobby, audio plays in LobbyIntro (Option A)
        }
    }

    void OnDestroy()
    {
        if (_unlocked)
        {
            _sequenceRunning = false;
            AcceptsMenuReturn = false;
        }
    }

    public string GetPrompt() => (_unlocked || _sequenceRunning) ? "" : promptText;

    public bool CanInteract(GameObject _) => !_unlocked && !_sequenceRunning;

    public void Interact(GameObject interactor)
    {
        if (_unlocked || _sequenceRunning) return;

        if (PlayerInventory.Instance != null && PlayerInventory.Instance.Has(requiredKeyId))
            BeginSequence(true);
        else
        {
            if (Time.unscaledTime - _lastLockedPromptTime < 2.5f) return;
            _lastLockedPromptTime = Time.unscaledTime;
            GameEvents.ShowPopupWithDuration?.Invoke("", lockedText, 2.5f);
        }
    }

    void Update()
    {
        // Shortcut to trigger transition (works in Editor and standalone play)
        if (!_unlocked && !_sequenceRunning && (Input.GetKeyDown(KeyCode.F8) || (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)) && ShouldHandleF8Shortcut())
        {
            BeginSequence(false);
        }

        if (!_returnReady || !EscapePressed()) return;
        ReturnToMenu();
    }

    bool ShouldHandleF8Shortcut()
    {
        if (SceneManager.GetActiveScene().name != "Level_02" || requiredKeyId == "ElevatorCoin_02")
            return true;

        var elevators = Object.FindObjectsByType<ElevatorInteractable>(FindObjectsSortMode.None);
        for (int i = 0; i < elevators.Length; i++)
        {
            if (elevators[i] != null && elevators[i].isActiveAndEnabled && elevators[i].requiredKeyId == "ElevatorCoin_02")
                return false;
        }
        return true;
    }

    static bool EscapePressed()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;
        return Input.GetKeyDown(KeyCode.Escape);
    }

    void ReturnToMenu()
    {
        _returnReady = false;
        AcceptsMenuReturn = false;
        if (PauseManager.Instance != null)
            PauseManager.Instance.GoToMainMenu();
        else
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Main_menu");
        }
    }

    void BeginSequence(bool consumeKey)
    {
        if (_unlocked || _sequenceRunning) return;
        _unlocked = true;
        _sequenceRunning = true;

        if (consumeKey && PlayerInventory.Instance != null)
            PlayerInventory.Instance.Remove(requiredKeyId);

        if (elevatorDoors != null)
            elevatorDoors.Open();
        else
            Debug.LogWarning("[ElevatorInteractable] No ElevatorDoors assigned!");

        GameEvents.InteractPromptHidden?.Invoke();
        StartCoroutine(LevelSting());
    }

    IEnumerator LevelSting()
    {
        GameEvents.UIBlockingInput?.Invoke(true);
        if (PlayerDeath.Instance != null)
            PlayerDeath.Instance.IsInvulnerable = true;

        var triggers = Object.FindObjectsByType<ElevatorTrigger>(FindObjectsSortMode.None);
        for (int i = 0; i < triggers.Length; i++)
            triggers[i].enabled = false;

        string currentScene = SceneManager.GetActiveScene().name;
        string next = string.IsNullOrEmpty(targetScene)
            ? (currentScene == "Level_02" ? "Lobby" : "Level_02")
            : targetScene;

        ResolveClips();
        EnsureListener();
        yield return LoadClip(elevatorDing);
        yield return PlayThrough(elevatorDing, 1f);

        // Fade to black
        yield return FadeBlack(fadeDuration);

        // For Level 2 -> Lobby, hand off directly to LobbyIntro so title UI & transition SFX play once in Lobby
        if (next == "Lobby" || currentScene == "Level_02")
        {
            Debug.Log($"[ElevatorInteractable] Transitioning from {currentScene} to scene: '{next}'");
            _sequenceRunning = false;
            AcceptsMenuReturn = false;
            SceneManager.LoadScene(next);
            yield break;
        }

        // Show UI overlay (full screen) at end of Level
        yield return ShowTitle(0.45f);

        // Play transition SFX while UI is visible (e.g. chain noise for Level 2)
        AudioClip sfxToPlay = transitionSfx;
        if (sfxToPlay == null && playChainNoise)
            sfxToPlay = chainNoise;

        if (sfxToPlay != null)
        {
            yield return LoadClip(sfxToPlay);
            StartCoroutine(PlayThrough(sfxToPlay, 1f));
        }

        // Keep UI for 3 seconds
        yield return new WaitForSecondsRealtime(3f);

        Debug.Log($"[ElevatorInteractable] Transitioning from {currentScene} to scene: '{next}'");
        _sequenceRunning = false;
        AcceptsMenuReturn = false;
        SceneManager.LoadScene(next);
    }

    IEnumerator PlayThrough(AudioClip clip, float volume)
    {
        if (clip == null) yield break;

        var go = new GameObject("ElevatorSting");
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.ignoreListenerPause = true;
        src.loop = false;
        src.volume = volume;
        src.clip = clip;
        src.spatialBlend = 0f;
        src.dopplerLevel = 0f;
        src.Play();

        bool started = false;
        float silent = 0f;
        while (src != null)
        {
            if (src.isPlaying)
                started = true;
            else if (started)
                break;
            else
            {
                silent += Time.unscaledDeltaTime;
                if (silent > 1.5f)
                    break;
            }
            yield return null;
        }

        if (src != null)
            Destroy(src.gameObject);
    }

    void ResolveClips()
    {
        if (elevatorDing == null)
            elevatorDing = Resources.Load<AudioClip>("Audio/SFX/elevator_ding") ?? Resources.Load<AudioClip>("Audio/elevator_ding");
        if (playChainNoise && chainNoise == null)
            chainNoise = Resources.Load<AudioClip>("Audio/SFX/chain_noise") ?? Resources.Load<AudioClip>("Audio/chain_noise");

#if UNITY_EDITOR
        if (elevatorDing == null)
            elevatorDing = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/elevator_ding.MP3")
                           ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/elevator_ding.MP3");
        if (playChainNoise && chainNoise == null)
            chainNoise = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/chain_noise.MP3")
                         ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/chain_noise.MP3");
#endif
    }

    static IEnumerator LoadClip(AudioClip clip)
    {
        if (clip == null || clip.loadState == AudioDataLoadState.Loaded) yield break;
        clip.LoadAudioData();
        while (clip.loadState == AudioDataLoadState.Loading)
            yield return null;
    }

    static void EnsureListener()
    {
        Camera cam = CameraSwitcher.Current;
        if (cam == null || !cam.isActiveAndEnabled)
            cam = Camera.main;

        if (cam == null || !cam.isActiveAndEnabled)
        {
            var cams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null && cams[i].enabled)
                {
                    cam = cams[i];
                    break;
                }
            }
        }

        if (cam == null) return;

        var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var keep = cam.GetComponent<AudioListener>();
        if (keep == null)
            keep = cam.gameObject.AddComponent<AudioListener>();

        for (int i = 0; i < listeners.Length; i++)
        {
            if (listeners[i] != null && listeners[i] != keep)
                listeners[i].enabled = false;
        }

        keep.enabled = true;
    }

    void EnsureStingUi()
    {
        if (_stingCanvas != null) return;

        _stingCanvas = HorrorUI.Overlay("ElevatorSting", 320);
        var bg = HorrorUI.Bg;
        _black = HorrorUI.Image(_stingCanvas.transform, "Background", new Color(bg.r, bg.g, bg.b, 0f), true);
        _title = HorrorUI.Label(
            _stingCanvas.transform,
            "Title",
            levelTitle,
            30f,
            new Color(HorrorUI.Active.r, HorrorUI.Active.g, HorrorUI.Active.b, 0f),
            TextAlignmentOptions.Center,
            10f);

        var hint = HorrorMenuController.Hint(_stingCanvas.transform, "BackHint", "Esc", "Main Menu", true, 150f);
        _menuHint = hint.AddComponent<CanvasGroup>();
        _menuHint.alpha = 0f;
        _menuHint.blocksRaycasts = false;
    }

    IEnumerator FadeBlack(float duration)
    {
        EnsureStingUi();
        var bg = HorrorUI.Bg;
        float t = 0f;
        duration = Mathf.Max(0.01f, duration);
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            _black.color = new Color(bg.r, bg.g, bg.b, bg.a * Mathf.Clamp01(t / duration));
            yield return null;
        }
        _black.color = bg;
    }

    IEnumerator ShowTitle(float duration)
    {
        EnsureStingUi();
        _title.text = levelTitle;
        _returnReady = true;
        AcceptsMenuReturn = true;
        var ink = HorrorUI.Active;
        float t = 0f;
        duration = Mathf.Max(0.01f, duration);
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / duration);
            _title.color = new Color(ink.r, ink.g, ink.b, ink.a * a);
            if (_menuHint != null) _menuHint.alpha = a;
            yield return null;
        }
        _title.color = ink;
        if (_menuHint != null) _menuHint.alpha = 1f;
    }
}
