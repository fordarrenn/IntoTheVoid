using UnityEngine;

[RequireComponent(typeof(Collider))]
public class AreaIntroTrigger : MonoBehaviour
{
    [Header("Optional ScriptableObject Config")]
    [Tooltip("If assigned, uses this config's title, SFX, and timings.")]
    [SerializeField] private LevelIntroConfigSO config;

    [Header("Inline Settings (used if Config is empty)")]
    [SerializeField] private string areaTitle = "LEVEL 3";
    [SerializeField] private AudioClip introSfx;
    [SerializeField] private string defaultSfxResourceName = "lobby_transition_sfx";
    [SerializeField] private float titleDisplayDuration = 3f;
    [SerializeField] private float fadeInDuration = 2f;
    [SerializeField] private float extraTitleDuration = 2f;

    [Header("Trigger Behaviour")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool triggerOnce = true;

    [Header("Optional Save Persistence")]
    [Tooltip("Assign a SaveableObject if this shouldn't replay after loading a save.")]
    [SerializeField] private SaveableObject saveable;

    private bool _hasTriggered = false;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void Awake()
    {
        if (saveable == null)
            saveable = GetComponent<SaveableObject>();

        if (saveable != null)
            saveable.StateRestored += OnStateRestored;
    }

    void OnDestroy()
    {
        if (saveable != null)
            saveable.StateRestored -= OnStateRestored;
    }

    void OnStateRestored(SaveableObject restored)
    {
        if (restored.FlagBool)
            _hasTriggered = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (triggerOnce && _hasTriggered) return;
        if (!other.CompareTag(playerTag)) return;

        _hasTriggered = true;
        if (saveable != null)
            saveable.FlagBool = true;

        string title = config != null && !string.IsNullOrWhiteSpace(config.levelTitle)
            ? config.levelTitle
            : areaTitle;
        AudioClip clip = config != null && config.introSfx != null ? config.introSfx : introSfx;
        if (clip == null && !string.IsNullOrWhiteSpace(defaultSfxResourceName))
            clip = AudioUtility.LoadClip(defaultSfxResourceName);

        float displayDuration = config != null ? config.titleDisplayDuration : titleDisplayDuration;
        float fadeDuration = config != null ? config.fadeInDuration : fadeInDuration;
        float extraDuration = config != null ? config.extraTitleDuration : extraTitleDuration;

        StartCoroutine(LevelIntroOverlay.PlayRoutine(
            this,
            title,
            clip,
            displayDuration,
            fadeDuration,
            extraDuration,
            $"AreaIntro_{name}"
        ));
    }
}