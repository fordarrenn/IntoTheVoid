using UnityEngine;
using UnityEngine.SceneManagement; // Required to change scenes

public class LevelUIManager : MonoBehaviour
{
    public void GoToMainMenu()
    {
        // IMPORTANT: Make sure "GameScene" matches the EXACT name of your Main Menu scene
        SceneManager.LoadScene("GameScene");
    }
}