using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Única porta de troca de cena: timeScale é global e sobrevive ao carregamento.</summary>
public static class SceneLoader
{
    public const string MainMenuScene = "Main Menu";

    public static void Load(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    public static void Reload()
    {
        Load(SceneManager.GetActiveScene().name);
    }
}
