using UnityEngine;

public class MainMenu : MonoBehaviour
{
    public void StartGame()
    {
        SceneLoader.Load("Level1");
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
