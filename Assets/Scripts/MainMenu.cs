using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private GameObject[] mainButtons;
    [SerializeField] private GameObject levelSelect;
    [SerializeField] private GameObject accountPanel;
    [SerializeField] private GameObject accountButton;
    [SerializeField] private GameObject quitButton;
    [SerializeField] private RectTransform helpButton;
    [Tooltip("Na mesma ordem de LevelProgress.Levels.")]
    [SerializeField] private Button[] levelButtons;
    [SerializeField] private TMP_Text modeLabel;

    private void Awake()
    {
        // No navegador não há o que encerrar.
        if (Application.platform != RuntimePlatform.WebGLPlayer) return;
        quitButton.SetActive(false);
        // Sem o SAIR ao lado, o AJUDA fica no meio.
        helpButton.anchoredPosition = new Vector2(0f, helpButton.anchoredPosition.y);
        mainButtons = mainButtons.Where(button => button != quitButton).ToArray();
    }

    private async void Start()
    {
        // Traz o progresso da nuvem antes de o jogador abrir a seleção de fases.
        await CloudAccount.Restore();
        if (this != null && levelSelect.activeSelf) StartGame();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        bool back = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);
        if (!back) return;
        if (Popup.Current != null) Popup.Current.Close();
        else if (levelSelect.activeSelf || accountPanel.activeSelf) Back();
    }

    public void StartGame()
    {
        ShowLevelSelect(true);
        Button latest = levelButtons[0];
        for (int i = 0; i < levelButtons.Length; i++)
        {
            bool unlocked = LevelProgress.IsUnlocked(i);
            levelButtons[i].interactable = unlocked;
            levelButtons[i].GetComponentInChildren<TMP_Text>().text = Label(i, unlocked);
            if (unlocked) latest = levelButtons[i];
        }
        modeLabel.text = GameSettings.Hard ? "MODO: DIFÍCIL" : "MODO: NORMAL";
        Select(latest.gameObject);
    }

    public void ToggleHard()
    {
        GameSettings.Hard = !GameSettings.Hard;
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        StartGame();
        Select(selected);
    }

    private static string Label(int index, bool unlocked)
    {
        string title = "FASE " + (index + 1);
        if (!unlocked) return title + "\n<size=60%>BLOQUEADA</size>";
        LevelRecord record = LevelProgress.Record(LevelProgress.Levels[index], GameSettings.Hard);
        return title + "\n" + Scoring.StarText(record?.stars ?? 0);
    }

    public void OpenAccount()
    {
        foreach (GameObject button in mainButtons) button.SetActive(false);
        accountPanel.SetActive(true);
    }

    public void Back()
    {
        bool fromAccount = accountPanel.activeSelf;
        accountPanel.SetActive(false);
        ShowLevelSelect(false);
        Select(fromAccount ? accountButton : mainButtons[0]);
    }

    public void LoadLevel(string sceneName)
    {
        SceneLoader.Load(sceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    private void ShowLevelSelect(bool show)
    {
        foreach (GameObject button in mainButtons) button.SetActive(!show);
        levelSelect.SetActive(show);
    }

    private static void Select(GameObject target)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(target);
    }
}
