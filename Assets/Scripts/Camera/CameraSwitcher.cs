using UnityEngine;

public class CameraSwitcher : MonoBehaviour
{
    // The currently active camera. Static so any trigger can read/write it.
    public static Camera Current { get; private set; }

    // Called by CameraArea triggers when the player enters them.
    public static void Activate(Camera cam)
    {
        if (cam == null) return;
        if (Current == cam) return;    // already active, do nothing

       
        foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            c.enabled = false;
        }

        cam.enabled = true;
        Current = cam;
    }
}