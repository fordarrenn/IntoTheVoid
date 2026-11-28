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

    public static AudioClip LoadClip(string resourceName)
    {
        if (string.IsNullOrEmpty(resourceName)) return null;

        AudioClip clip = Resources.Load<AudioClip>("Audio/SFX/" + resourceName)
                         ?? Resources.Load<AudioClip>("Audio/" + resourceName);
#if UNITY_EDITOR
        if (clip == null)
        {
            clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/SFX/{resourceName}.MP3")
                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/SFX/{resourceName}.mp3")
                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/SFX/{resourceName}.wav")
                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/SFX/{resourceName}.WAV")
                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{resourceName}.MP3")
                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{resourceName}.mp3")
                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{resourceName}.wav")
                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{resourceName}.WAV")
                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Resources/Audio/SFX/{resourceName}.mp3")
                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Resources/Audio/SFX/{resourceName}.wav");
        }
#endif
        return clip;
    }

    public static AudioClip[] LoadClipsByFolder(string resourcesSubfolder, string[] editorFolders, string nameFilter = null)
    {
        AudioClip[] clips = null;
        if (!string.IsNullOrEmpty(resourcesSubfolder))
        {
            clips = Resources.LoadAll<AudioClip>("Audio/SFX/" + resourcesSubfolder);
            if (clips == null || clips.Length == 0)
                clips = Resources.LoadAll<AudioClip>("Audio/" + resourcesSubfolder);
        }

#if UNITY_EDITOR
        if ((clips == null || clips.Length == 0) && editorFolders != null && editorFolders.Length > 0)
        {
            var guids = UnityEditor.AssetDatabase.FindAssets("t:AudioClip", editorFolders);
            if (guids != null && guids.Length > 0)
            {
                var list = new System.Collections.Generic.List<AudioClip>();
                foreach (var g in guids)
                {
                    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
                    if (string.IsNullOrEmpty(nameFilter) ||
                        path.IndexOf(nameFilter, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        var c = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                        if (c != null) list.Add(c);
                    }
                }
                if (list.Count > 0) clips = list.ToArray();
            }
        }
#endif

        if (clips != null && clips.Length > 1)
            System.Array.Sort(clips, (a, b) => string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));

        return clips;
    }

    public static void PlaySFX(AudioClip clip, Vector3 fallbackPosition)
    {
        if (clip == null) return;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(clip);
        else
            AudioSource.PlayClipAtPoint(clip, fallbackPosition);
    }
}
