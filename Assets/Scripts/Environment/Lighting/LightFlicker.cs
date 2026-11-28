using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class LightFlicker : MonoBehaviour
{
    public enum Mode
    {
        Steady,
        Flicker
    }

    [Serializable]
    public struct Settings
    {
        public Mode mode;
        public float minMultiplier;
        public float maxMultiplier;
        public float speed;
        public int seed;
    }

    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] Light targetLight;
    [SerializeField] Renderer emissionTarget;
    [SerializeField] int emissionMaterialIndex;
    [SerializeField] Settings settings = new Settings
    {
        mode = Mode.Flicker,
        minMultiplier = 0.85f,
        maxMultiplier = 1f,
        speed = 2.5f,
        seed = 1
    };

    float baseIntensity;
    Color baseEmission;
    MaterialPropertyBlock emissionBlock;

    void Awake()
    {
        if (targetLight == null)
            targetLight = GetComponent<Light>();

        if (targetLight != null)
            baseIntensity = targetLight.intensity;

        if (emissionTarget != null)
        {
            var materials = emissionTarget.sharedMaterials;
            if (emissionMaterialIndex >= 0 && emissionMaterialIndex < materials.Length && materials[emissionMaterialIndex] != null)
                baseEmission = materials[emissionMaterialIndex].GetColor(EmissionColorId);
        }
    }

    void Update()
    {
        float multiplier = Evaluate(settings, Time.time);

        if (targetLight != null)
            targetLight.intensity = baseIntensity * multiplier;

        if (emissionTarget != null)
        {
            if (emissionBlock == null)
                emissionBlock = new MaterialPropertyBlock();

            emissionTarget.GetPropertyBlock(emissionBlock, emissionMaterialIndex);
            emissionBlock.SetColor(EmissionColorId, baseEmission * multiplier);
            emissionTarget.SetPropertyBlock(emissionBlock, emissionMaterialIndex);
        }
    }

    public static float Evaluate(Settings settings, float time)
    {
        if (settings.mode == Mode.Steady)
            return 1f;

        float t = time * Mathf.Max(0f, settings.speed);
        int index = Mathf.FloorToInt(t);
        float fraction = t - index;
        float smooth = fraction * fraction * (3f - 2f * fraction);
        float noise = Mathf.Lerp(Hash01(settings.seed, index), Hash01(settings.seed, index + 1), smooth);

        if (settings.minMultiplier <= 0.1f)
            noise = noise < 0.38f ? 0f : (noise > 0.62f ? 1f : (noise - 0.38f) / 0.24f);

        return Mathf.Lerp(settings.minMultiplier, settings.maxMultiplier, noise);
    }

    static float Hash01(int seed, int index)
    {
        uint hash = (uint)(seed * 374761393 + index * 668265263);
        hash = (hash ^ (hash >> 13)) * 1274126177u;
        hash ^= hash >> 16;
        return (hash & 0xFFFFFFu) / 16777215f;
    }
}
