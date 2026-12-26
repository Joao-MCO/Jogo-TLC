using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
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
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text starsText;
    [SerializeField] private TMP_Text statsText;
    [Tooltip("Cena aberta pelo botão NextLevel.")]
    public string nextSceneName;
    [Tooltip("Tempo-alvo da fase: vale uma estrela, e o limite do modo Difícil sai dele.")]
    public float parSeconds = 30f;

    public bool IsPaused => pausePanel.activeSelf;
    public bool HasEnded => endingPanel.activeSelf;
    public float Elapsed { get; private set; }

    private Player player;
    private int totalFruits;
    private bool clockStopped;

    private void Start()
    {
        player = FindAnyObjectByType<Player>();
        totalFruits = FindObjectsByType<Collectable>().Length;
        if (player != null) SetCollectables(player.Collectables);
    }

    private void Update()
    {
        if (player != null && !clockStopped) Tick(Time.deltaTime);

        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        bool pressed = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            || (gamepad != null && gamepad.startButton.wasPressedThisFrame);

        // Com um painel aberto, Esc ou o botão leste só fecham o painel; o jogo segue pausado.
        if (Popup.Current != null)
        {
            if (pressed || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame)) Popup.Current.Close();
        }
        else if (pressed && !HasEnded) SetPaused(!IsPaused);
    }

    public void SetLives(int lives)
    {
        livesText.text = Mathf.Max(lives, 0) + "x";
    }

    public void SetCollectables(int amount)
    {
        collectablesText.text = "Frutas: " + amount + "/" + totalFruits;
    }

    public void StopClock() => clockStopped = true;

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) PauseOnFocusLoss();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) PauseOnFocusLoss();
    }

    /// <summary>Uma ligação ou troca de app não pode deixar o jogo correndo sozinho.</summary>
    public void PauseOnFocusLoss()
    {
        // No Editor a janela perde o foco o tempo todo, inclusive durante os testes.
        if (!Application.isEditor) AutoPause();
    }

    public void AutoPause()
    {
        if (player != null && !HasEnded && !clockStopped) SetPaused(true);
    }

    public void SetPaused(bool paused)
    {
        if (!paused && Popup.Current != null) Popup.Current.Close();
        pausePanel.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
        Select(paused ? resumeButton : null);
    }

    public void ShowVictory()
    {
        StopClock();
        string level = SceneManager.GetActiveScene().name;
        bool hard = GameSettings.Hard;
        int fruits = player.Collectables;
        var run = new LevelRecord
        {
            level = level,
            hard = hard,
            time = Elapsed,
            fruits = fruits,
            stars = Scoring.Stars(Elapsed, parSeconds, fruits, totalFruits),
            score = Scoring.Score(Elapsed, parSeconds, fruits, player.DamageTaken, hard),
        };
        LevelRecord previous = LevelProgress.Record(level, hard);
        bool newBest = previous == null || run.score > previous.score;
        int best = newBest ? run.score : previous.score;
        LevelProgress.Complete(level, run);

        starsText.text = Scoring.StarText(run.stars);
        statsText.text = "Tempo: " + Scoring.TimeText(run.time) + "  (alvo " + Scoring.TimeText(parSeconds) + ")\n"
            + "Frutas: " + fruits + "/" + totalFruits + "   Dano: " + player.DamageTaken + "\n"
            + "Pontos: " + run.score + (hard ? "  (difícil x2)" : "") + "\n"
            + (newBest ? "Novo recorde!" : "Recorde: " + best);
        ShowEnding("VOCÊ VENCEU", true);
    }

    public void ShowDefeat() => ShowDefeat("VOCÊ PERDEU");

    public void Pause() => SetPaused(true);
    public void Resume() => SetPaused(false);
    public void Restart() => SceneLoader.Reload();
    public void NextLevel() => SceneLoader.Load(nextSceneName);
    public void MainMenu() => SceneLoader.Load(SceneLoader.MainMenuScene);

    private void ShowDefeat(string message)
    {
        StopClock();
        starsText.text = "";
        statsText.text = "";
        ShowEnding(message, false);
    }

    private void Tick(float delta)
    {
        Elapsed += delta;
        if (!GameSettings.Hard)
        {
            timerText.text = Scoring.TimeText(Elapsed);
            return;
        }

        float left = Scoring.TimeLimit(parSeconds) - Elapsed;
        timerText.text = Scoring.TimeText(Mathf.Max(left, 0f));
        if (left > 0f) return;
        player.Finish();
        ShowDefeat("TEMPO ESGOTADO");
    }

    private void ShowEnding(string message, bool won)
    {
        if (Popup.Current != null) Popup.Current.Close();
        pausePanel.SetActive(false);
        endingText.text = message;
        // A última fase não tem próxima: resta o botão de menu do painel.
        bool hasNext = nextSceneName != SceneLoader.MainMenuScene;
        nextLevelButton.gameObject.SetActive(hasNext);
        nextLevelButton.interactable = won;
        endingPanel.SetActive(true);
        Time.timeScale = 0f;
        // Na derrota o foco vai para o primeiro botão do painel, o de reiniciar.
        Select(won && hasNext ? nextLevelButton : endingPanel.GetComponentInChildren<Button>());
    }

    // Seleção só com gamepad: com teclado, a barra de espaço acionaria o botão sem querer.
    private static void Select(Button button)
    {
        if (EventSystem.current == null) return;
        bool useSelection = button != null && Gamepad.current != null;
        EventSystem.current.SetSelectedGameObject(useSelection ? button.gameObject : null);
    }
}
