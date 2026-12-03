using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Procedurally configures and runs a URP-compatible rain ParticleSystem with
/// collision-triggered floor splashes for the RooftopNight scene.
/// </summary>
[DisallowMultipleComponent]
public class RooftopRainEffect : MonoBehaviour
{
    private const string RooftopSceneName = "RooftopNight";

    [Header("Area & Tracking")]
    [SerializeField] private Vector2 rainAreaSize = new Vector2(32f, 32f);
    [SerializeField] private float rainHeight = 16f;
    [SerializeField] private float floorY = 0f;
    [SerializeField] private bool followActiveCamera = true;

    [Header("Rain Behaviour")]
    [SerializeField] private float emissionRate = 900f;
    [SerializeField] private int maxParticles = 3000;
    [SerializeField] private float fallSpeed = 22f;
    [SerializeField] private Vector3 windVelocity = new Vector3(1.8f, 0f, -0.8f);

    [Header("Rain Appearance")]
    [SerializeField] private Color rainColor = new Color(0.14f, 0.19f, 0.26f, 0.42f);
    [SerializeField] private float dropWidth = 0.014f;
    [SerializeField] private float streakVelocityScale = 0.038f;
    [SerializeField] private float streakLengthScale = 1.6f;

    [Header("Floor Splash Sub-Emitter")]
    [SerializeField] private bool enableSplash = true;
    [SerializeField] private Color splashColor = new Color(0.20f, 0.26f, 0.34f, 0.25f);
    [SerializeField] private float splashLifetime = 0.22f;

    [Header("Optional Material Overrides")]
    [SerializeField] private Material rainMaterialOverride;
    [SerializeField] private Material splashMaterialOverride;

    private ParticleSystem _rainPs;
    private ParticleSystem _splashPs;
    private Material _generatedRainMat;
    private Material _generatedSplashMat;
    private Texture2D _generatedRainTex;
    private Texture2D _generatedSplashTex;
    private float _intensity = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoEnsureOnSceneLoad()
    {
        EnsureForScene(SceneManager.GetActiveScene().name);
        SceneManager.sceneLoaded += (scene, _) => EnsureForScene(scene.name);
    }

    private static void EnsureForScene(string sceneName)
    {
        if (sceneName != RooftopSceneName) return;
        if (FindAnyObjectByType<RooftopRainEffect>() != null) return;

        var go = new GameObject("RooftopRain");
        go.AddComponent<RooftopRainEffect>();
    }

    private void Awake()
    {
        BuildOrRebuild();
    }

    private void LateUpdate()
    {
        if (!followActiveCamera) return;

        Camera cam = CameraSwitcher.Current != null && CameraSwitcher.Current.isActiveAndEnabled
            ? CameraSwitcher.Current
            : Camera.main;

        if (cam == null) return;

        Vector3 camPos = cam.transform.position;
        transform.position = new Vector3(camPos.x, floorY + rainHeight, camPos.z);
    }

    private void OnDestroy()
    {
        CleanupGeneratedAssets();
    }

    /// <summary>
    /// Scales rain emission smoothly between 0 (stopped) and 1 (full configured emissionRate).
    /// </summary>
    public void SetIntensity(float normalized01)
    {
        _intensity = Mathf.Clamp01(normalized01);
        if (_rainPs == null) return;

        var emission = _rainPs.emission;
        emission.rateOverTime = emissionRate * _intensity;
    }

    /// <summary>
    /// Creates or refreshes the rain ParticleSystem, collision module, and splash sub-emitter.
    /// Safe to call in both Edit Mode and Play Mode.
    /// </summary>
    [ContextMenu("Rebuild Rain Effect")]
    public void BuildOrRebuild()
    {
        CleanupGeneratedAssets();

        transform.position = new Vector3(transform.position.x, floorY + rainHeight, transform.position.z);

        _rainPs = GetComponent<ParticleSystem>();
        if (_rainPs == null)
            _rainPs = gameObject.AddComponent<ParticleSystem>();

        _rainPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ConfigureRainSystem(_rainPs);

        if (enableSplash)
        {
            _splashPs = EnsureSplashChild();
            ConfigureSplashSystem(_splashPs);
            AttachSplashSubEmitter(_rainPs, _splashPs);
        }
        else
        {
            var sub = _rainPs.subEmitters;
            sub.enabled = false;
        }

        SetIntensity(_intensity);
        _rainPs.Play(true);
    }

    private void ConfigureRainSystem(ParticleSystem ps)
    {
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = 1.6f;
        main.startSpeed = 0f;
        main.startSize = dropWidth;
        main.startColor = rainColor;
        main.maxParticles = Mathf.Max(100, maxParticles);
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = emissionRate * _intensity;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(rainAreaSize.x, 1f, rainAreaSize.y);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(windVelocity.x);
        vel.y = new ParticleSystem.MinMaxCurve(-Mathf.Abs(fallSpeed));
        vel.z = new ParticleSystem.MinMaxCurve(windVelocity.z);

        var col = ps.collision;
        col.enabled = true;
        col.type = ParticleSystemCollisionType.World;
        col.mode = ParticleSystemCollisionMode.Collision3D;
        col.dampen = 1f;
        col.bounce = 0f;
        col.lifetimeLoss = 1f;
        col.quality = ParticleSystemCollisionQuality.Medium;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = streakVelocityScale;
        renderer.lengthScale = streakLengthScale;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = rainMaterialOverride != null ? rainMaterialOverride : CreateRainMaterial();
    }

    private ParticleSystem EnsureSplashChild()
    {
        Transform child = transform.Find("RainSplash");
        if (child == null)
        {
            var go = new GameObject("RainSplash");
            go.transform.SetParent(transform, false);
            child = go.transform;
        }

        var ps = child.GetComponent<ParticleSystem>();
        if (ps == null)
            ps = child.gameObject.AddComponent<ParticleSystem>();

        return ps;
    }

    private void ConfigureSplashSystem(ParticleSystem ps)
    {
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(splashLifetime * 0.7f, splashLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.startColor = splashColor;
        main.gravityModifier = 0.6f;
        main.maxParticles = 1500;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, 1, 2)
        });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.03f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var colOverLife = ps.colorOverLifetime;
        colOverLife.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = splashMaterialOverride != null ? splashMaterialOverride : CreateSplashMaterial();
    }

    private static void AttachSplashSubEmitter(ParticleSystem rainPs, ParticleSystem splashPs)
    {
        var sub = rainPs.subEmitters;
        sub.enabled = true;
        while (sub.subEmittersCount > 0)
            sub.RemoveSubEmitter(0);

        sub.AddSubEmitter(splashPs, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing);
    }

    private Material CreateRainMaterial()
    {
        _generatedRainTex = CreateRainStreakTexture();
        _generatedRainMat = CreateTransparentParticleMaterial("RooftopRain_Mat", _generatedRainTex);
        return _generatedRainMat;
    }

    private Material CreateSplashMaterial()
    {
        _generatedSplashTex = CreateRadialDotTexture();
        _generatedSplashMat = CreateTransparentParticleMaterial("RooftopRainSplash_Mat", _generatedSplashTex);
        return _generatedSplashMat;
    }

    private static Material CreateTransparentParticleMaterial(string matName, Texture2D tex)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Particles/Standard Unlit")
                        ?? Shader.Find("Sprites/Default");

        var mat = new Material(shader) { name = matName };
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        return mat;
    }

    private static Texture2D CreateRainStreakTexture()
    {
        const int w = 16;
        const int h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = "RooftopRainStreak_Tex",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / (h - 1);
            float verticalAlpha = Mathf.Sin(v * Mathf.PI);
            for (int x = 0; x < w; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                float horizontalAlpha = Mathf.Pow(Mathf.Clamp01(1f - u), 2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, verticalAlpha * horizontalAlpha));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateRadialDotTexture()
    {
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "RooftopRainSplash_Tex",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.8f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return tex;
    }

    private void CleanupGeneratedAssets()
    {
        DestroyRuntimeAsset(_generatedRainMat);
        DestroyRuntimeAsset(_generatedSplashMat);
        DestroyRuntimeAsset(_generatedRainTex);
        DestroyRuntimeAsset(_generatedSplashTex);
        _generatedRainMat = null;
        _generatedSplashMat = null;
        _generatedRainTex = null;
        _generatedSplashTex = null;
    }

    private static void DestroyRuntimeAsset(Object asset)
    {
        if (asset == null) return;
        if (Application.isPlaying)
            Destroy(asset);
        else
            DestroyImmediate(asset);
    }
}
