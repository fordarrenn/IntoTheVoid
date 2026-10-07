using UnityEngine;
using UnityEngine.SceneManagement; // Required to change scenes

public class LevelUIManager : MonoBehaviour
{
    public void GoToMainMenu()
    {
        SceneManager.LoadScene("Main_menu");
    }
}