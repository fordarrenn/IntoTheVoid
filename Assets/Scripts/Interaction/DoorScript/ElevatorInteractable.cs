using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Attach this to the elevator panel/button (a child object with a Collider).
/// When the player presses [E] nearby, it checks if they have the required key.
/// If yes: consumes key, opens the ElevatorDoors, then plays the level sting.
/// If no: shows a "locked" popup instead.
public class ElevatorInteractable : MonoBehaviour, IInteractable
{
    [Header("Key Requirement")]
    [Tooltip("The itemId of the key the player needs. Must match the key's Item Id in ItemPickup.")]
    [SerializeField] string requiredKeyId = "Key_01";

    [Header("References")]
    [Tooltip("The ElevatorDoors component on the elevator root.")]
    [SerializeField] ElevatorDoors elevatorDoors;

    [Header("Popup Text")]
    [SerializeField] string lockedText   = "The elevator won't budge. I need a key.";
    [SerializeField] string promptText   = "Open Elevator";

    [Header("Level Sting")]
    [Tooltip("Assets/Audio/SFX/elevator_ding. Played when the doors open.")]
    [SerializeField] AudioClip elevatorDing;
    [Tooltip("Assets/Audio/SFX/chain_noise. Played after the level title appears.")]
    [SerializeField] AudioClip chainNoise;
    [SerializeField] float fadeDuration = 1.5f;
    [SerializeField] string levelTitle = "LEVEL 2\nTHE CHAIN";

    public static bool AcceptsMenuReturn { get; private set; }

    private bool _unlocked = false;
    private bool _returnReady;
    private float _lastLockedPromptTime = -999f;
    private Canvas _stingCanvas;
    private Image _black;
    private TextMeshProUGUI _title;
    private CanvasGroup _menuHint;

    void Awake()
    {
        if (elevatorDoors == null)
            elevatorDoors = GetComponent<ElevatorDoors>() ?? GetComponentInParent<ElevatorDoors>() ?? GetComponentInChildren<ElevatorDoors>();
    }

    public string GetPrompt() => _unlocked ? "" : promptText;

    public bool CanInteract(GameObject _) => !_unlocked;

    public void Interact(GameObject interactor)
    {
        if (_unlocked) return;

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
#if UNITY_EDITOR
        if (!_unlocked && Input.GetKeyDown(KeyCode.F8))
            BeginSequence(false);
#endif
        if (!_returnReady || !EscapePressed()) return;
        ReturnToMenu();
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
        if (_unlocked) return;
        _unlocked = true;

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

        var triggers = Object.FindObjectsByType<ElevatorTrigger>(FindObjectsSortMode.None);
        for (int i = 0; i < triggers.Length; i++)
            triggers[i].enabled = false;

        ResolveClips();
        if (elevatorDing == null)
            Debug.LogWarning("[ElevatorInteractable] elevator_ding is not assigned. Expected Assets/Audio/SFX/elevator_ding.");
        if (chainNoise == null)
            Debug.LogWarning("[ElevatorInteractable] chain_noise is not assigned. Expected Assets/Audio/SFX/chain_noise.");

        EnsureListener();
        yield return LoadClip(elevatorDing);
        yield return PlayThrough(elevatorDing, 1f);

        yield return FadeBlack(fadeDuration);
        yield return ShowTitle(0.45f);

        yield return LoadClip(chainNoise);
        yield return PlayThrough(chainNoise, 1f);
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
        if (chainNoise == null)
            chainNoise = Resources.Load<AudioClip>("Audio/SFX/chain_noise") ?? Resources.Load<AudioClip>("Audio/chain_noise");

#if UNITY_EDITOR
        if (elevatorDing == null)
            elevatorDing = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/elevator_ding.MP3")
                           ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/elevator_ding.MP3");
        if (chainNoise == null)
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
