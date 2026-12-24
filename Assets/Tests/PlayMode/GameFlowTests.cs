using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class GameFlowTests : InputTestFixture
{
    private Keyboard keyboard;
    private string savedOwner;
    private int savedProgress;

    public override void Setup()
    {
        base.Setup();
        // Os testes rodam como visitante, sem rede; a conta e o progresso voltam no fim.
        savedOwner = LevelProgress.Owner;
        PlayerPrefs.SetString(LevelProgress.OwnerPref, "");
        savedProgress = PlayerPrefs.GetInt(LevelProgress.Key, 0);
        PlayerPrefs.DeleteKey(LevelProgress.Key);
        keyboard = InputSystem.AddDevice<Keyboard>();
    }

    public override void TearDown()
    {
        Time.timeScale = 1f;
        // O teclado virtual dos botões de toque precisa sair antes de o input de teste ser desfeito.
        var touch = Object.FindAnyObjectByType<TouchOnly>();
        if (touch != null) touch.gameObject.SetActive(false);
        PlayerPrefs.SetString(LevelProgress.OwnerPref, "");
        PlayerPrefs.SetInt(LevelProgress.Key, savedProgress);
        PlayerPrefs.SetString(LevelProgress.OwnerPref, savedOwner);
        base.TearDown();
    }

    private static IEnumerator Load(string scene)
    {
        SceneLoader.Load(scene);
        yield return null;
        yield return new WaitForSeconds(0.6f);
    }

    private static Player ThePlayer => Object.FindAnyObjectByType<Player>();
    private static LevelUI UI => Object.FindAnyObjectByType<LevelUI>();
    private static string Scene => SceneManager.GetActiveScene().name;

    private static void Teleport(Vector2 position)
    {
        var body = ThePlayer.GetComponent<Rigidbody2D>();
        body.linearVelocity = Vector2.zero;
        body.position = position;
        ThePlayer.transform.position = position;
        Physics2D.SyncTransforms();
    }

    private IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl key)
    {
        Press(key);
        yield return null;
        Release(key);
        yield return null;
    }

    private static GameObject Hazard(string tag)
    {
        var hazard = new GameObject(tag) { tag = tag };
        hazard.AddComponent<BoxCollider2D>();
        hazard.transform.position = ThePlayer.transform.position;
        return hazard;
    }

    [UnityTest]
    public IEnumerator MenuToLevelAndBackNeverStaysFrozen()
    {
        yield return Load(SceneLoader.MainMenuScene);
        var quit = GameObject.Find("Quit").GetComponent<Button>().onClick;
        Assert.IsNotNull(quit.GetPersistentTarget(0));
        Assert.AreEqual("QuitGame", quit.GetPersistentMethodName(0));
        yield return PlayFirstLevel();
        Assert.AreEqual("Level1", Scene);

        UI.SetPaused(true);
        UI.MainMenu();
        yield return null;
        yield return null;
        Assert.AreEqual(SceneLoader.MainMenuScene, Scene);
        Assert.AreEqual(1f, Time.timeScale);

        yield return PlayFirstLevel();
        Assert.AreEqual("Level1", Scene);
        Assert.AreEqual(1f, Time.timeScale);
    }

    private static Button Find(string name) => GameObject.Find(name).GetComponent<Button>();

    private static IEnumerator PlayFirstLevel()
    {
        Find("Start").onClick.Invoke();
        Find("Level1Button").onClick.Invoke();
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator WinningALevelUnlocksTheNext()
    {
        yield return Load(SceneLoader.MainMenuScene);
        Find("Start").onClick.Invoke();
        Assert.IsTrue(Find("Level1Button").interactable);
        Assert.IsFalse(Find("Level2Button").interactable);
        Find("Back").onClick.Invoke();
        Assert.IsNotNull(GameObject.Find("Start"));

        yield return Load("Level1");
        UI.ShowVictory();

        yield return Load(SceneLoader.MainMenuScene);
        Find("Start").onClick.Invoke();
        Assert.IsTrue(Find("Level2Button").interactable);
        Find("Level2Button").onClick.Invoke();
        yield return null;
        yield return null;
        Assert.AreEqual("Level2", Scene);
    }

    [Test]
    public void GuestProgressMovesToTheFirstAccountOnly()
    {
        const string first = "teste-a", second = "teste-b";
        try
        {
            LevelProgress.Complete("Level1");
            LevelProgress.SetOwner(first);
            Assert.AreEqual(1, LevelProgress.Completed);
            Assert.IsFalse(LevelProgress.Raise(0), "a nuvem atrasada não pode apagar o avanço");
            LevelProgress.Raise(99);
            Assert.AreEqual(LevelProgress.Levels.Length, LevelProgress.Completed);

            LevelProgress.SetOwner("");
            Assert.AreEqual(0, LevelProgress.Completed);
            LevelProgress.SetOwner(second);
            Assert.AreEqual(0, LevelProgress.Completed);
            LevelProgress.SetOwner(first);
            Assert.AreEqual(LevelProgress.Levels.Length, LevelProgress.Completed);
        }
        finally
        {
            foreach (var id in new[] { first, second })
            {
                PlayerPrefs.SetString(LevelProgress.OwnerPref, id);
                LevelProgress.Forget();
            }
        }
    }

    [Test]
    public void SignUpRulesAreChecked()
    {
        Assert.IsNull(CloudAccount.Validate("jogador_1", "Abcdef1!"));
        Assert.IsNotNull(CloudAccount.Validate("ab", "Abcdef1!"));
        Assert.IsNotNull(CloudAccount.Validate("joão", "Abcdef1!"));
        Assert.IsNotNull(CloudAccount.Validate("jogador", "abcdef1!"));
        Assert.IsNotNull(CloudAccount.Validate("jogador", "Abcdefg1"));
    }

    [UnityTest]
    public IEnumerator AccountPanelOpensAndCloses()
    {
        yield return Load(SceneLoader.MainMenuScene);
        Find("Account").onClick.Invoke();
        Assert.IsNotNull(GameObject.Find("SignIn"));
        Assert.IsNull(GameObject.Find("Start"));
        Find("AccountBack").onClick.Invoke();
        Assert.IsNotNull(GameObject.Find("Start"));
    }

    [UnityTest]
    public IEnumerator DefeatOnFirstLevelAllowsMenu()
    {
        yield return Load("Level1");
        UI.ShowDefeat();
        Assert.IsFalse(Find("NextLevel").interactable);
        Find("EndMenuButton").onClick.Invoke();
        yield return null;
        yield return null;
        Assert.AreEqual(SceneLoader.MainMenuScene, Scene);
    }

    [UnityTest]
    public IEnumerator DefeatOnLastLevelStillAllowsMenu()
    {
        yield return Load("Level2");
        UI.ShowDefeat();
        Assert.IsNull(GameObject.Find("NextLevel"), "a última fase não tem próxima");
        Find("EndMenuButton").onClick.Invoke();
        yield return null;
        yield return null;
        Assert.AreEqual(SceneLoader.MainMenuScene, Scene);
    }

    [UnityTest]
    public IEnumerator LevelsAreWired([Values("Level1", "Level2")] string level)
    {
        yield return Load(level);
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            foreach (var component in t.GetComponents<Component>())
                Assert.IsNotNull(component, "script ausente em " + t.name);
        foreach (var button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            Assert.AreEqual(1, button.onClick.GetPersistentEventCount(), button.name);
            Assert.IsNotNull(button.onClick.GetPersistentTarget(0), button.name);
        }
        Assert.IsNotNull(ThePlayer.jumpClip);
        Assert.IsNotNull(ThePlayer.hurtClip);
        Assert.AreEqual(1, ThePlayer.GetComponents<AudioSource>().Length);
        foreach (var trigger in Object.FindObjectsByType<LevelTrigger>())
        {
            Assert.IsNotNull(trigger.clip, trigger.name);
            Assert.AreEqual(1, trigger.GetComponents<AudioSource>().Length, trigger.name);
        }
        var camera = GameObject.Find("CinemachineCamera").transform.position;
        Assert.Less(Vector2.Distance(camera, ThePlayer.transform.position), 3f, "câmera não segue o jogador");
    }

    [UnityTest]
    public IEnumerator EscapeTogglesPauseAndJumpIsIgnoredWhilePaused()
    {
        yield return Load("Level1");
        yield return Tap(keyboard.escapeKey);
        Assert.IsTrue(UI.IsPaused);
        Assert.AreEqual(0f, Time.timeScale);

        yield return Tap(keyboard.spaceKey);
        Assert.LessOrEqual(ThePlayer.GetComponent<Rigidbody2D>().linearVelocityY, 0.1f);

        yield return Tap(keyboard.escapeKey);
        Assert.IsFalse(UI.IsPaused);
        Assert.AreEqual(1f, Time.timeScale);

        UI.ShowDefeat();
        yield return Tap(keyboard.escapeKey);
        Assert.IsFalse(UI.IsPaused);
        Assert.AreEqual(0f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator TouchControlsPressKeysAndPause()
    {
        // O InputTestFixture liga uma checagem interna do cache de leitura (que o jogo não usa)
        // e ela acusa o teclado virtual. As asserções abaixo continuam valendo.
        LogAssert.ignoreFailingMessages = true;
        yield return Load("Level1");
        // Escondidos fora do celular; o teste os liga para exercitar o caminho do toque.
        var controls = Object.FindAnyObjectByType<TouchOnly>(FindObjectsInactive.Include).gameObject;
        Assert.IsFalse(controls.activeSelf);
        controls.SetActive(true);
        yield return null;
        var pointer = new PointerEventData(EventSystem.current);

        // O Player lê Keyboard.current: basta cada botão pressionar a sua tecla nele.
        foreach (var (name, key) in new[] { ("TouchLeft", Key.LeftArrow), ("TouchRight", Key.RightArrow), ("TouchJump", Key.Space) })
        {
            var button = GameObject.Find(name);
            ExecuteEvents.Execute(button, pointer, ExecuteEvents.pointerDownHandler);
            InputSystem.Update();
            Assert.IsTrue(Keyboard.current[key].isPressed, name);
            ExecuteEvents.Execute(button, pointer, ExecuteEvents.pointerUpHandler);
            InputSystem.Update();
            Assert.IsFalse(Keyboard.current[key].isPressed, name);
        }

        Find("TouchPause").onClick.Invoke();
        Assert.IsTrue(UI.IsPaused);
    }

    [UnityTest]
    public IEnumerator OnlyOneExtraJump()
    {
        yield return Load("Level2");
        var body = ThePlayer.GetComponent<Rigidbody2D>();

        yield return Tap(keyboard.spaceKey);
        Assert.Greater(body.linearVelocityY, 1f, "o pulo não aconteceu");
        yield return new WaitForSeconds(0.5f);
        float falling = body.linearVelocityY;
        yield return Tap(keyboard.spaceKey);
        Assert.Greater(body.linearVelocityY, falling + 1f, "o pulo extra não aconteceu");
        yield return new WaitForSeconds(0.25f);
        float before = body.linearVelocityY;
        yield return Tap(keyboard.spaceKey);
        Assert.Less(body.linearVelocityY, before + 0.01f, "houve um terceiro pulo");
    }

    [UnityTest]
    public IEnumerator DamageEventuallyKills()
    {
        yield return Load("Level2");
        var player = ThePlayer;
        player.invincibleSeconds = 0.05f;
        for (int i = 0; i < 3; i++)
        {
            yield return new WaitForSeconds(0.2f);
            var hazard = Hazard("Damage");
            yield return new WaitForSecondsRealtime(0.1f);
            Object.Destroy(hazard);
        }
        Assert.AreEqual(0, player.lives);
        Assert.IsTrue(UI.HasEnded);
        Assert.AreEqual("VOCÊ PERDEU", GameObject.Find("EndPhaseText").GetComponent<TMP_Text>().text);
    }

    [UnityTest]
    public IEnumerator FallingCostsOneLifeAndRespawnsAtCheckpoint()
    {
        yield return Load("Level2");
        var checkpoint = Object.FindAnyObjectByType<Checkpoint>().transform.position;
        Teleport(checkpoint);
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual((Vector2)checkpoint, ThePlayer.SpawnPosition);

        Teleport((Vector2)checkpoint + Vector2.right * 3f);
        yield return new WaitForSeconds(0.2f);
        Hazard("Die");
        yield return new WaitForSeconds(0.05f);
        Hazard("Die");
        yield return new WaitForSeconds(ThePlayer.respawnTime + 0.3f);
        Assert.AreEqual(2, ThePlayer.lives);
        Assert.Less(Vector2.Distance(ThePlayer.transform.position, checkpoint), 1.5f);
    }

    [UnityTest]
    public IEnumerator FruitsAreCounted()
    {
        yield return Load("Level1");
        Teleport(Object.FindAnyObjectByType<Collectable>().transform.position);
        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(1, ThePlayer.Collectables);
        Assert.AreEqual("Frutas: 1", GameObject.Find("Fruits").GetComponent<TMP_Text>().text);
    }

    [UnityTest]
    public IEnumerator GoalWinsAndNextButtonLoads(
        [Values("Level1", "Level2")] string level)
    {
        yield return Load(level);
        Teleport(Object.FindAnyObjectByType<Goal>().transform.position);
        yield return new WaitForSecondsRealtime(1.5f);
        Assert.IsTrue(UI.HasEnded);
        var next = Find(level == "Level1" ? "NextLevel" : "EndMenuButton");
        Assert.IsTrue(next.interactable);

        next.onClick.Invoke();
        yield return null;
        yield return null;
        Assert.AreEqual(level == "Level1" ? "Level2" : SceneLoader.MainMenuScene, Scene);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator MovingPlatformCarriesPlayer()
    {
        yield return Load("Level1");
        var platform = Object.FindAnyObjectByType<MovingPlatform>();
        var collider = platform.GetComponent<Collider2D>();
        var body = ThePlayer.GetComponent<Rigidbody2D>();
        Teleport(new Vector2(collider.bounds.center.x, collider.bounds.max.y + 1.1f));
        yield return new WaitForSeconds(0.5f);

        float offset = body.position.x - platform.transform.position.x;
        Vector2 start = platform.transform.position;
        float farthest = 0f;
        for (float t = 0f; t < 6f; t += 0.25f)
        {
            yield return new WaitForSeconds(0.25f);
            farthest = Mathf.Max(farthest, Vector2.Distance(start, platform.transform.position));
            Assert.AreEqual(offset, body.position.x - platform.transform.position.x, 0.4f, "escorregou");
            Assert.Less(Mathf.Abs(body.position.y - collider.bounds.max.y - 1f), 0.6f, "saiu de cima");
        }
        Assert.Greater(farthest, 1f, "a plataforma não se moveu");
    }
}
