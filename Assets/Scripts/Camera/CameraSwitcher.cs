using UnityEngine;

public class CameraSwitcher : MonoBehaviour
{
    // The currently active camera. Static so any trigger can read/write it.
    public static Camera Current { get; private set; }

    void Awake()
    {
        EnsureSingleListener();
    }

    // Called by CameraArea triggers when the player enters them.
    public static void Activate(Camera cam)
    {
        if (cam == null) return;
        if (Current == cam) return;    // already active, do nothing

        foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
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
        var cams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include);
        Camera target = Current;
        if (target == null || !target.isActiveAndEnabled)
        {
            foreach (var c in cams)
            {
                if (c.isActiveAndEnabled)
                {
                    target = c;
                    break;
                }
            }
        }

        foreach (var c in cams)
        {
            var listener = c.GetComponent<AudioListener>();
            if (listener != null)
                listener.enabled = (c == target);
        }

        if (target != null)
            Current = target;
    }
}
