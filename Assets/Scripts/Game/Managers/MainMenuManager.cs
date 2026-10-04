using UnityEngine;
using UnityEngine.SceneManagement; // Required to change scenes

public class MainMenuManager : MonoBehaviour
{
    public void LoadSettings()
    {
        // IMPORTANT: Change "LoadingScene" to the EXACT name of your loading scene file
        SceneManager.LoadScene("LoadingScene");
    }
}