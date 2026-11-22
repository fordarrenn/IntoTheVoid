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

    [SerializeField] Light targetLight;
    [SerializeField] Settings settings = new Settings
    {
        mode = Mode.Flicker,
        minMultiplier = 0.85f,
        maxMultiplier = 1f,
        speed = 2.5f,
        seed = 1
    };

    float baseIntensity;

    void Awake()
    {
        if (targetLight == null)
            targetLight = GetComponent<Light>();

        if (targetLight != null)
            baseIntensity = targetLight.intensity;
    }

    void Update()
    {
        if (targetLight == null)
            return;

        targetLight.intensity = baseIntensity * Evaluate(settings, Time.time);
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
