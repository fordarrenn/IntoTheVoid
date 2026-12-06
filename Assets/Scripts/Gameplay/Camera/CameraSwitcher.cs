using UnityEngine;
using UnityEngine.SceneManagement;

public class CameraSwitcher : MonoBehaviour
{
    public static Camera Current { get; private set; }

    void Awake()
    {
        EnsureSingleListener();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoEnsureOnSceneLoad()
    {
        EnsureSingleListener();
        SceneManager.sceneLoaded += (_, __) => EnsureSingleListener();
    }

    public static void Activate(Camera cam)
    {
        if (cam == null) return;
        if (Current == cam) return;

        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c != null) c.enabled = false;

        cam.enabled = true;
        Current = cam;

        // Re-assert the player's listener after a camera switch
        EnsureSingleListener();
    }

    // Changed to public so SaveManager can call it without the CS0122 error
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
                    if (c != null && c.isActiveAndEnabled) { target = c; break; }
                }
            }
        }
        if (target != null) Current = target;

        // --- LISTENER FIX FOR LEVEL 3 ---
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        bool playerHasListener = false;

        // 1. Force the player's listener to be ON
        foreach (var l in listeners)
        {
            if (l == null) continue;
            if (l.gameObject == player)
            {
                l.enabled = true;
                playerHasListener = true;
            }
        }

        // 2. If the player has a listener, turn off all other listeners (like on cameras)
        if (playerHasListener)
        {
            foreach (var l in listeners)
            {
                if (l == null) continue;
                if (l.gameObject == player) continue;
                l.enabled = false;
            }
        }
    }
}