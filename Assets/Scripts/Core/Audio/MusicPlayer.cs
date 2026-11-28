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
}