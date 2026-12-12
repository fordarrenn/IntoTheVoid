using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Collider))]
public class CameraArea : MonoBehaviour
{
    [SerializeField] Camera targetCamera;

    public Camera TargetCamera => targetCamera;

    void Reset()
    {
        // Auto-fill when you add the component in the editor
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[CameraArea] Trigger entered by '{other.name}' (tag: '{other.tag}')");
        if (!other.CompareTag("Player")) return;
        Debug.Log($"[CameraArea] Activating camera: {targetCamera}");
        CameraSwitcher.Activate(targetCamera);
    }
}