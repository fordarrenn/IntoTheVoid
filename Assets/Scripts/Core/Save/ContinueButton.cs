using UnityEngine;
using UnityEngine.UI;

// FEEL FREE TO EDIT GNG

public class ContinueButton : MonoBehaviour
{
    [SerializeField] private string slot = "Slot1";
    [SerializeField] private Button button;

    void Awake()
    {
        if (button == null) button = GetComponent<Button>();
    }

    void Start()
    {
        Refresh();
    }

    void OnEnable()
    {
        Refresh();
    }

    private void Refresh()
    {
        if (button == null) return;
        button.interactable = SaveManager.Instance != null &&
                              SaveManager.Instance.SaveExists(slot);
    }

    public void OnClickContinue()
    {
        if (SaveManager.Instance == null)
        {
            Debug.LogError("[ContinueButton] SaveManager.Instance is null.");
            return;
        }
        SaveManager.Instance.Load(slot);
    }
}