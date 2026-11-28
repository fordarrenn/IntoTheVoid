using UnityEngine;

/// <summary>
/// Central coordinator for Popup, Note/Letter, and RPG Dialogue Box UIs.
/// Delegates rendering & input handling to ModalPopupView, NoteViewerView, and DialogueBoxView (SRP).
/// </summary>
public class PopupUI : MonoBehaviour
{
    public static PopupUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    [Header("RPG Dialogue Box Settings")]
    [SerializeField] float holdDuration = 2.5f;
    [SerializeField] float gapBetweenSubtitles = 0.15f;
    [SerializeField] string defaultSpeaker = "Altair";
    [SerializeField] string defaultPortraitId = "altair_portrait";
    [SerializeField] int dialogueFontSize = 24;
    [SerializeField] int speakerNameFontSize = 22;

    private ModalPopupView _modalView;
    private NoteViewerView _noteView;
    private DialogueBoxView _dialogueView;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("[PopupUI]");
        go.AddComponent<PopupUI>();
        DontDestroyOnLoad(go);
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        IsOpen = false;

        if (transform.parent == null)
            DontDestroyOnLoad(gameObject);

        _modalView = new ModalPopupView(transform, PlayClickSfx);
        _noteView = new NoteViewerView(transform, PlayClickSfx);
        _dialogueView = new DialogueBoxView(this, gapBetweenSubtitles, dialogueFontSize, speakerNameFontSize);

        _modalView.Build();
        _noteView.Build();
        _dialogueView.Build();

        GameEvents.ShowPopup += OnShowPopup;
        GameEvents.ShowPopupWithDuration += OnShowPopupWithDuration;
        GameEvents.ShowNote += OnShowNote;
        GameEvents.ShowDialogueBox += OnShowDialogueBox;
    }

    void OnDestroy()
    {
        GameEvents.ShowPopup -= OnShowPopup;
        GameEvents.ShowPopupWithDuration -= OnShowPopupWithDuration;
        GameEvents.ShowNote -= OnShowNote;
        GameEvents.ShowDialogueBox -= OnShowDialogueBox;

        _modalView?.Dispose();
        _noteView?.Dispose();
        _dialogueView?.Dispose();
        IsOpen = false;

        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (_noteView != null && _noteView.UpdateCloseInput())
        {
            SyncIsOpen();
            return;
        }

        if (_modalView != null)
        {
            _modalView.UpdateCloseInput();
            SyncIsOpen();
        }
    }

    void SyncIsOpen()
    {
        IsOpen = (_modalView != null && _modalView.IsOpen) || (_noteView != null && _noteView.IsOpen);
    }

    void OnShowPopup(string title, string body)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Equals("Locked", System.StringComparison.OrdinalIgnoreCase))
        {
            _dialogueView.Enqueue(defaultSpeaker, body, holdDuration, defaultPortraitId);
        }
        else if (title.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 (body != null && body.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0 && title.Equals("Item Acquired", System.StringComparison.OrdinalIgnoreCase)))
        {
            _dialogueView.Enqueue(defaultSpeaker, "This must be the key", 2.4f, defaultPortraitId);
            _dialogueView.Enqueue(defaultSpeaker, "I should head back to the elevator.", 2.8f, defaultPortraitId);
        }
        else
        {
            _modalView.Enqueue(title, body);
            SyncIsOpen();
        }
    }

    void OnShowPopupWithDuration(string title, string body, float duration)
    {
        float dur = duration > 0f ? duration : holdDuration;
        _dialogueView.Enqueue(defaultSpeaker, body, dur, defaultPortraitId);
    }

    void OnShowDialogueBox(string speaker, string body, float duration, string portraitId)
    {
        float dur = duration > 0f ? duration : holdDuration;
        string spk = string.IsNullOrWhiteSpace(speaker) ? defaultSpeaker : speaker;
        string pid = string.IsNullOrWhiteSpace(portraitId) ? defaultPortraitId : portraitId;
        _dialogueView.Enqueue(spk, body, dur, pid);
    }

    void OnShowNote(string title, string body)
    {
        _noteView.Open(title, body);
        SyncIsOpen();
    }

    public void CloseModalWindow()
    {
        _modalView?.Close();
        SyncIsOpen();
    }

    public void CloseNoteWindow()
    {
        _noteView?.Close();
        SyncIsOpen();
    }

    void PlayClickSfx()
    {
        var clip = AudioUtility.LoadClip("click_sfx");
        AudioUtility.PlaySFX(clip, Vector3.zero);
    }
}
