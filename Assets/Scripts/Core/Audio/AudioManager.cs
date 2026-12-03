using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Sources")]
    [SerializeField] private AudioSource musicSource; // looping music
    [SerializeField] private AudioSource sfxSource; // one-shots

    [Header("Volume")]
    [Range(0f, 1f)][SerializeField] private float musicVolume = 0.6f;
    [Range(0f, 1f)][SerializeField] private float sfxVolume = 0.8f;

    [Header("Debug")]
    [SerializeField] private bool logAudioEvents = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (GetComponents<MonoBehaviour>().Length > 1)
                Destroy(this);
            else
                Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Auto-create sources if not assigned
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
        }
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }

        musicSource.volume = musicVolume;
        sfxSource.volume = sfxVolume;
    }

    public AudioClip CurrentMusic => musicSource != null ? musicSource.clip : null;

    public void PlayMusic(AudioClip clip, bool fadeIfSame = true)
    {
        if (clip == null) return;
        if (musicSource.clip == clip && musicSource.isPlaying) return;

        if (fadeIfSame) StopMusic();

        musicSource.clip = clip;
        musicSource.Play();

        if (logAudioEvents) Debug.Log($"[AudioManager] Playing music: {clip.name}");
    }

    public void StopMusic()
    {
        if (musicSource == null) return;
        musicSource.Stop();
        musicSource.clip = null;
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume);

        if (logAudioEvents) Debug.Log($"[AudioManager] Playing SFX: {clip.name}");
    }

    public void PlaySFXAt(AudioClip clip, Vector3 worldPos)
    {
        if (clip == null) return;
        AudioSource.PlayClipAtPoint(clip, worldPos, sfxVolume);
    }
}
