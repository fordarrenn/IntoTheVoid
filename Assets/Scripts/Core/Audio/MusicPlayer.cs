using UnityEngine;

public class MusicPlayer : MonoBehaviour
{
    [SerializeField] private AudioClip sceneMusic;

    void Start()
    {
        if (sceneMusic == null) return;
        if (AudioManager.Instance == null) return;
        AudioManager.Instance.PlayMusic(sceneMusic);
    }

    void OnDestroy()
    {
        if (sceneMusic == null || AudioManager.Instance == null) return;
        if (AudioManager.Instance.CurrentMusic == sceneMusic)
            AudioManager.Instance.StopMusic();
    }
}