using UnityEngine;
using UnityEngine.SceneManagement;

public class CameraSwitcher : MonoBehaviour
{
    // The currently active camera. Static so any trigger can read/write it.
    public static Camera Current { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoEnsureOnSceneLoad()
    {
        EnsureSingleListener();
        SceneManager.sceneLoaded += (_, __) => EnsureSingleListener();
    }

    void Awake()
    {
        EnsureSingleListener();
    }

    // Called by CameraArea triggers when the player enters them.
    public static void Activate(Camera cam)
    {
        if (cam == null) return;
        if (Current == cam) return;    // already active, do nothing

        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            c.enabled = false;
            var listener = c.GetComponent<AudioListener>();
            if (listener != null)
                listener.enabled = false;
        }

        cam.enabled = true;
        var activeListener = cam.GetComponent<AudioListener>();
        if (activeListener != null)
            activeListener.enabled = true;

        Current = cam;
    }

    public static void EnsureSingleListener()
    {
        var cams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Camera target = Current;
        if (target == null || !target.isActiveAndEnabled)
        {
            target = Camera.main != null && Camera.main.isActiveAndEnabled ? Camera.main : null;
            if (target == null)
            {
                foreach (var c in cams)
                {
                    if (c != null && c.isActiveAndEnabled)
                    {
                        target = c;
                        break;
                    }
                }
            }
        }

        var keepListener = target != null ? target.GetComponent<AudioListener>() : null;
        var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var listener in listeners)
        {
            if (listener != null)
                listener.enabled = (keepListener != null && listener == keepListener);
        }

        if (target != null)
            Current = target;
    }
}
