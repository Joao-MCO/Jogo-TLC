using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class GameFlowTests : InputTestFixture
{
    private Keyboard keyboard;

    public override void Setup()
    {
        base.Setup();
        keyboard = InputSystem.AddDevice<Keyboard>();
    }

    public override void TearDown()
    {
        Time.timeScale = 1f;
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
        GameObject.Find("Start").GetComponent<Button>().onClick.Invoke();
        yield return null;
        yield return null;
        Assert.AreEqual("Level1", Scene);

        UI.SetPaused(true);
        UI.MainMenu();
        yield return null;
        yield return null;
        Assert.AreEqual(SceneLoader.MainMenuScene, Scene);
        Assert.AreEqual(1f, Time.timeScale);

        GameObject.Find("Start").GetComponent<Button>().onClick.Invoke();
        yield return null;
        yield return null;
        Assert.AreEqual("Level1", Scene);
        Assert.AreEqual(1f, Time.timeScale);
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
        Assert.AreEqual("YOU LOSE", GameObject.Find("EndPhaseText").GetComponent<TMP_Text>().text);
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
        var next = GameObject.Find("NextLevel").GetComponent<Button>();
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
