using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Global URP gamma-based luminosity controller persisted via PlayerPrefs.
/// Auto-initializes across all scenes and ensures Base cameras have post-processing enabled.
/// </summary>
public class GlobalLuminosityController : MonoBehaviour
{
    private const string PrefKey = "Settings_Luminosity";
    public const float DefaultNormalized = 0.5f;
    private const float MinGammaOffset = -0.6f;
    private const float MaxGammaOffset = 0.9f;

    public static GlobalLuminosityController Instance { get; private set; }
    public static float NormalizedValue { get; private set; } = DefaultNormalized;
    public static event Action<float> LuminosityChanged;

    private Volume _volume;
    private VolumeProfile _profile;
    private LiftGammaGain _liftGammaGain;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        EnsureInitialized();
    }

    public static GlobalLuminosityController EnsureInitialized()
    {
        if (Instance != null) return Instance;

        var existing = FindAnyObjectByType<GlobalLuminosityController>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }

        var go = new GameObject("[GlobalLuminosity]");
        Instance = go.AddComponent<GlobalLuminosityController>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        gameObject.layer = 0;

        NormalizedValue = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKey, DefaultNormalized));
        SetupVolume();
        ApplyGamma();
        EnsureCamerasHavePostProcessing();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (_profile != null)
        {
            Destroy(_profile);
            _profile = null;
        }

        if (Instance == this)
            Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureCamerasHavePostProcessing();
    }

    private void SetupVolume()
    {
        _volume = GetComponent<Volume>();
        if (_volume == null)
            _volume = gameObject.AddComponent<Volume>();

        _volume.isGlobal = true;
        _volume.priority = 999f;
        _volume.weight = 1f;

        _profile = ScriptableObject.CreateInstance<VolumeProfile>();
        _profile.name = "GlobalLuminosityProfile";
        _volume.profile = _profile;

        if (!_profile.TryGet(out _liftGammaGain))
            _liftGammaGain = _profile.Add<LiftGammaGain>(true);

        _liftGammaGain.active = true;
        _liftGammaGain.gamma.overrideState = true;
    }

    public static void SetNormalized(float value, bool save = true)
    {
        var inst = EnsureInitialized();
        float clamped = Mathf.Clamp01(value);
        NormalizedValue = clamped;

        if (save)
        {
            PlayerPrefs.SetFloat(PrefKey, clamped);
            PlayerPrefs.Save();
        }

        inst.ApplyGamma();
        inst.EnsureCamerasHavePostProcessing();
        LuminosityChanged?.Invoke(clamped);
    }

    public static void Step(float delta)
    {
        SetNormalized(NormalizedValue + delta, true);
    }

    public static float GetGammaOffset()
    {
        float t = Mathf.Clamp01(NormalizedValue);
        return t < 0.5f
            ? Mathf.Lerp(MinGammaOffset, 0f, t / 0.5f)
            : Mathf.Lerp(0f, MaxGammaOffset, (t - 0.5f) / 0.5f);
    }

    private void ApplyGamma()
    {
        if (_liftGammaGain == null) return;
        _liftGammaGain.gamma.overrideState = true;
        _liftGammaGain.gamma.value = new Vector4(1f, 1f, 1f, GetGammaOffset());
    }

    public void EnsureCamerasHavePostProcessing()
    {
        int layerBit = 1 << gameObject.layer;
        var cams = FindObjectsByType<Camera>(FindObjectsInactive.Include);
        for (int i = 0; i < cams.Length; i++)
        {
            var cam = cams[i];
            if (cam == null) continue;
            if (cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData) &&
                camData.renderType == CameraRenderType.Base)
            {
                camData.renderPostProcessing = true;
                camData.volumeLayerMask |= layerBit;
            }
        }
    }
}
