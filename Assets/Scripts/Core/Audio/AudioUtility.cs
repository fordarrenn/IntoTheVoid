using System.Collections;
using UnityEngine;

/// <summary>
/// Centralized 2D audio playback and AudioListener management.
/// Eliminates duplicated listener/coroutine boilerplate across intro, elevator, and ending scripts.
/// </summary>
public static class AudioUtility
{
    public static void EnsureActiveListener()
    {
        Camera cam = CameraSwitcher.Current;
        if (cam == null || !cam.isActiveAndEnabled)
            cam = Camera.main;

        if (cam == null || !cam.isActiveAndEnabled)
        {
            var cams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null && cams[i].enabled)
                {
                    cam = cams[i];
                    break;
                }
            }
        }

        if (cam == null) return;

        var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var keep = cam.GetComponent<AudioListener>();
        if (keep == null)
            keep = cam.gameObject.AddComponent<AudioListener>();

        for (int i = 0; i < listeners.Length; i++)
        {
            if (listeners[i] != null && listeners[i] != keep)
                listeners[i].enabled = false;
        }

        keep.enabled = true;
    }

    public static IEnumerator LoadClipRoutine(AudioClip clip)
    {
        if (clip == null || clip.loadState == AudioDataLoadState.Loaded) yield break;
        clip.LoadAudioData();
        while (clip.loadState == AudioDataLoadState.Loading)
            yield return null;
    }

    public static IEnumerator Play2DThroughRoutine(AudioClip clip, float volume = 1f, string objectName = "OneShot2DAudio")
    {
        if (clip == null) yield break;

        var go = new GameObject(objectName);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.ignoreListenerPause = true;
        src.loop = false;
        src.volume = volume;
        src.clip = clip;
        src.spatialBlend = 0f;
        src.dopplerLevel = 0f;
        src.Play();

        bool started = false;
        float silent = 0f;
        while (src != null)
        {
            if (src.isPlaying)
                started = true;
            else if (started)
                break;
            else
            {
                silent += Time.unscaledDeltaTime;
                if (silent > 1.5f)
                    break;
            }
            yield return null;
        }

        if (src != null)
            Object.Destroy(src.gameObject);
    }
}
