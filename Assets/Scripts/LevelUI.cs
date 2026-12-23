using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>HUD, pause e tela de fim de uma fase.</summary>
public class LevelUI : MonoBehaviour
{
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private TMP_Text collectablesText;
    [SerializeField] private TMP_Text endingText;
    [SerializeField] private GameObject endingPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button nextLevelButton;
    [Tooltip("Cena aberta pelo botão NextLevel.")]
    public string nextSceneName;

    public bool IsPaused => pausePanel.activeSelf;
    public bool HasEnded => endingPanel.activeSelf;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        bool pressed = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            || (gamepad != null && gamepad.startButton.wasPressedThisFrame);

        if (pressed && !HasEnded) SetPaused(!IsPaused);
    }

    public void SetLives(int lives)
    {
        livesText.text = Mathf.Max(lives, 0) + "x";
    }

    public void SetCollectables(int amount)
    {
        collectablesText.text = "Frutas: " + amount;
    }

    public void SetPaused(bool paused)
    {
        pausePanel.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
        Select(paused ? resumeButton : null);
    }

    public void ShowVictory()
    {
        ShowEnding("YOU WIN", true);
    }

    public void ShowDefeat()
    {
        ShowEnding("YOU LOSE", false);
    }

    public void Resume() => SetPaused(false);
    public void Restart() => SceneLoader.Reload();
    public void NextLevel() => SceneLoader.Load(nextSceneName);
    public void MainMenu() => SceneLoader.Load(SceneLoader.MainMenuScene);

    private void ShowEnding(string message, bool won)
    {
        pausePanel.SetActive(false);
        endingText.text = message;
        nextLevelButton.interactable = won;
        endingPanel.SetActive(true);
        Time.timeScale = 0f;
        // Na derrota o primeiro botão ativo do painel é o de reiniciar.
        Select(won ? nextLevelButton : endingPanel.GetComponentInChildren<Button>());
    }

    // Seleção só com gamepad: com teclado, a barra de espaço acionaria o botão sem querer.
    private static void Select(Button button)
    {
        if (EventSystem.current == null) return;
        bool useSelection = button != null && Gamepad.current != null;
        EventSystem.current.SetSelectedGameObject(useSelection ? button.gameObject : null);
    }
}
