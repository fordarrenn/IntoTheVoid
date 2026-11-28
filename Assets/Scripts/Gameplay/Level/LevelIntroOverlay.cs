using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Reusable HorrorUI level intro sting runner (DRY/SRP).
/// Plays any LevelIntroConfigSO or inline parameters with AudioUtility.
/// </summary>
public class LevelIntroOverlay : MonoBehaviour
{
    [SerializeField] private LevelIntroConfigSO config;

    private void Start()
    {
        if (config != null)
            StartCoroutine(PlayRoutine(this, config, "LevelIntroOverlay"));
    }

    public static IEnumerator PlayRoutine(
        MonoBehaviour host,
        LevelIntroConfigSO cfg,
        string canvasName = "LevelIntroSting")
    {
        if (cfg == null) yield break;
        yield return PlayRoutine(
            host,
            cfg.levelTitle,
            cfg.introSfx,
            cfg.titleDisplayDuration,
            cfg.fadeInDuration,
            cfg.extraTitleDuration,
            canvasName);
    }

    public static IEnumerator PlayRoutine(
        MonoBehaviour host,
        string levelTitle,
        AudioClip introSfx,
        float titleDisplayDuration,
        float fadeInDuration,
        float extraTitleDuration,
        string canvasName = "LevelIntroSting")
    {
        GameEvents.UIBlockingInput?.Invoke(true);
        if (PlayerDeath.Instance != null)
            PlayerDeath.Instance.IsInvulnerable = true;

        AudioUtility.EnsureActiveListener();

        var canvas = HorrorUI.Overlay(canvasName, 320);
        var bg = HorrorUI.Bg;
        var ink = HorrorUI.Active;

        var black = HorrorUI.Image(canvas.transform, "Background", bg, true);
        var title = HorrorUI.Label(
            canvas.transform,
            "Title",
            levelTitle,
            30f,
            new Color(ink.r, ink.g, ink.b, 0f),
            TextAlignmentOptions.Center,
            10f);

        float t = 0f;
        const float showDur = 0.45f;
        while (t < showDur)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / showDur);
            title.color = new Color(ink.r, ink.g, ink.b, ink.a * a);
            yield return null;
        }
        title.color = ink;

        if (introSfx != null && host != null)
        {
            yield return AudioUtility.LoadClipRoutine(introSfx);
            host.StartCoroutine(AudioUtility.Play2DThroughRoutine(introSfx, 1f, $"{canvasName}SFX"));
        }

        yield return new WaitForSecondsRealtime(titleDisplayDuration);

        t = 0f;
        float fadeOut = Mathf.Max(0.01f, fadeInDuration);
        while (t < fadeOut)
        {
            t += Time.unscaledDeltaTime;
            float a = 1f - Mathf.Clamp01(t / fadeOut);
            black.color = new Color(bg.r, bg.g, bg.b, bg.a * a);
            yield return null;
        }

        black.color = new Color(bg.r, bg.g, bg.b, 0f);
        black.raycastTarget = false;

        GameEvents.UIBlockingInput?.Invoke(false);
        if (PlayerDeath.Instance != null)
            PlayerDeath.Instance.IsInvulnerable = false;

        yield return new WaitForSecondsRealtime(extraTitleDuration);

        t = 0f;
        const float titleFadeOut = 0.5f;
        while (t < titleFadeOut)
        {
            t += Time.unscaledDeltaTime;
            float a = 1f - Mathf.Clamp01(t / titleFadeOut);
            title.color = new Color(ink.r, ink.g, ink.b, ink.a * a);
            yield return null;
        }

        title.color = new Color(ink.r, ink.g, ink.b, 0f);
        if (canvas != null)
            Object.Destroy(canvas.gameObject);
    }
}
