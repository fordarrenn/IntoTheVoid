using UnityEngine;

/// <summary>
/// Handles distance-attenuated enemy footstep audio playback (SRP).
/// </summary>
public class EnemyFootstepAudio
{
    private static readonly string[] EditorWalkFolders =
    {
        "Assets/Audio/SFX/walk_sfx",
        "Assets/Audio/walk_sfx",
        "Assets/Audio/SFX"
    };

    private AudioSource _source;
    private AudioClip[] _clips;
    private int _stepIndex = 0;
    private float _stepTimer = 0f;
    private float _idleTime = 0f;

    public void Initialize(GameObject host, AudioClip[] serializedClips)
    {
        _clips = serializedClips;
        _source = host.GetComponent<AudioSource>();
        if (_source == null)
            _source = host.AddComponent<AudioSource>();

        _source.playOnAwake = false;
        _source.loop = false;
        _source.spatialBlend = 0f;

        EnsureClipsLoaded();
    }

    public void Update(
        bool isMoving,
        Transform self,
        Transform listenerTarget,
        float stepInterval,
        float maxVolume,
        float pitch,
        float minHearingDist,
        float maxHearingDist,
        float deltaTime)
    {
        if (isMoving)
        {
            _idleTime = 0f;
            _stepTimer -= deltaTime;
            if (_stepTimer <= 0f)
                PlayNextStep(self, listenerTarget, stepInterval, maxVolume, pitch, minHearingDist, maxHearingDist);
        }
        else
        {
            _idleTime += deltaTime;
            if (_idleTime > 1.5f)
                _stepIndex = 0;

            if (_stepTimer > 0.08f)
                _stepTimer = 0.08f;
        }
    }

    private void EnsureClipsLoaded()
    {
        if (_clips != null && _clips.Length > 0) return;
        _clips = AudioUtility.LoadClipsByFolder("walk_sfx", EditorWalkFolders, "Steps_floor");
    }

    private void PlayNextStep(
        Transform self,
        Transform listenerTarget,
        float stepInterval,
        float maxVolume,
        float pitch,
        float minHearingDist,
        float maxHearingDist)
    {
        EnsureClipsLoaded();
        if (_clips == null || _clips.Length == 0) return;

        var clip = _clips[_stepIndex];
        _stepIndex = (_stepIndex + 1) % _clips.Length;
        _stepTimer = stepInterval;

        if (clip == null || _source == null) return;

        float volume = maxVolume;
        if (listenerTarget != null)
        {
            float dist = Vector3.Distance(self.position, listenerTarget.position);
            if (dist >= maxHearingDist) return;

            float t = Mathf.InverseLerp(maxHearingDist, minHearingDist, dist);
            volume = maxVolume * (t * t);
        }

        if (volume > 0.001f)
        {
            _source.pitch = pitch * Random.Range(0.96f, 1.04f);
            _source.PlayOneShot(clip, volume);
        }
    }
}
