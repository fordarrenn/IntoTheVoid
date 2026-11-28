using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Handles the player death sequence: freeze input, fade to black,
/// show "You're Dead" text, then reload the target scene.
/// Attach to the Player GameObject.
/// </summary>
public class PlayerDeath : MonoBehaviour
{
    public static PlayerDeath Instance { get; private set; }

    [Header("Death Screen")]
    [SerializeField] string deathMessage = "YOU'RE DEAD";
    [SerializeField] float fadeDuration = 1.2f;
    [SerializeField] float holdDuration = 2.5f;

    [Header("Reload")]
    [Tooltip("Scene to load after death. Leave empty to reload the current scene.")]
    [SerializeField] string reloadScene = "Level_01";

    [Header("Audio (optional)")]
    [SerializeField] AudioClip deathSfx;

    private bool _isDead = false;
    private bool _isInvulnerable = false;
    private Canvas _deathCanvas;
    private Image _black;
    private TextMeshProUGUI _text;

    public bool IsDead => _isDead;
    public bool IsInvulnerable
    {
        get => _isInvulnerable;
        set => _isInvulnerable = value;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (deathSfx == null)
            deathSfx = Resources.Load<AudioClip>("Audio/SFX/death_sfx") ?? Resources.Load<AudioClip>("Audio/death_sfx");
#if UNITY_EDITOR
        if (deathSfx == null)
            deathSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/death_sfx.mp3")
                      ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/death_sfx.mp3");
#endif
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// Call this from any script to kill the player.
    /// Safe to call multiple times — only the first call takes effect.
    /// </summary>
    public void Die()
    {
        if (_isDead || _isInvulnerable) return;
        _isDead = true;

        StartCoroutine(DeathSequence());
    }

    IEnumerator DeathSequence()
    {
        // 1. Block all player input
        GameEvents.UIBlockingInput?.Invoke(true);
        GameEvents.IsInputBlocked = true;

        // 2. Play death SFX
        if (deathSfx != null)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(deathSfx);
            else
                AudioSource.PlayClipAtPoint(deathSfx, transform.position);
        }

        // 3. Build the death screen UI
        EnsureDeathUI();

        // 4. Fade to black
        float t = 0f;
        float safeDuration = Mathf.Max(0.01f, fadeDuration);
        while (t < safeDuration)
        {
            t += Time.unscaledDeltaTime;
            float alpha = Mathf.Clamp01(t / safeDuration);
            _black.color = new Color(0f, 0f, 0f, alpha);
            yield return null;
        }
        _black.color = Color.black;

        // 5. Fade in the death text
        float textFade = 0f;
        float textDuration = 0.5f;
        Color textColor = HorrorUI.Active;
        while (textFade < textDuration)
        {
            textFade += Time.unscaledDeltaTime;
            float alpha = Mathf.Clamp01(textFade / textDuration);
            _text.color = new Color(textColor.r, textColor.g, textColor.b, textColor.a * alpha);
            yield return null;
        }
        _text.color = textColor;

        // 6. Hold the death screen
        yield return new WaitForSecondsRealtime(holdDuration);

        // 7. Reload the scene
        GameEvents.UIBlockingInput?.Invoke(false);
        GameEvents.IsInputBlocked = false;

        Time.timeScale = 1f;

        string target = string.IsNullOrEmpty(reloadScene)
            ? SceneManager.GetActiveScene().name
            : reloadScene;

        SceneManager.LoadScene(target);
    }

    void EnsureDeathUI()
    {
        if (_deathCanvas != null) return;

        _deathCanvas = HorrorUI.Overlay("DeathScreen", 350);

        _black = HorrorUI.Image(
            _deathCanvas.transform,
            "DeathBackground",
            new Color(0f, 0f, 0f, 0f),
            false
        );

        _text = HorrorUI.Label(
            _deathCanvas.transform,
            "DeathText",
            deathMessage,
            42f,
            new Color(HorrorUI.Active.r, HorrorUI.Active.g, HorrorUI.Active.b, 0f),
            TextAlignmentOptions.Center,
            14f
        );
    }
}
