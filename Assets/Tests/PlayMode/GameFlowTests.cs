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
    private string savedRecords;
    private bool savedHard;
    private float savedMusic;
    private float savedEffects;
    private bool savedShake;
    private bool savedButtons;

    public override void Setup()
    {
        base.Setup();
        // Os testes rodam como visitante, sem rede; a conta e o progresso voltam no fim.
        savedOwner = LevelProgress.Owner;
        PlayerPrefs.SetString(LevelProgress.OwnerPref, "");
        savedProgress = PlayerPrefs.GetInt(LevelProgress.Key, 0);
        PlayerPrefs.DeleteKey(LevelProgress.Key);
        savedRecords = LevelProgress.RecordsJson;
        PlayerPrefs.DeleteKey(LevelProgress.RecordsKey);
        savedHard = GameSettings.Hard;
        GameSettings.Hard = false;
        savedMusic = GameSettings.MusicVolume;
        savedEffects = GameSettings.EffectsVolume;
        savedShake = GameSettings.Shake;
        savedButtons = GameSettings.TouchButtons;
        // Os testes de toque partem do padrão, seja qual for a escolha salva.
        GameSettings.TouchButtons = false;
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
        PlayerPrefs.SetString(LevelProgress.RecordsKey, savedRecords);
        GameSettings.Hard = savedHard;
        GameSettings.MusicVolume = savedMusic;
        GameSettings.EffectsVolume = savedEffects;
        GameSettings.Shake = savedShake;
        GameSettings.TouchButtons = savedButtons;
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
        yield return Load("Level10");
        UI.ShowDefeat();
        Assert.IsNull(GameObject.Find("NextLevel"), "a última fase não tem próxima");
        Find("EndMenuButton").onClick.Invoke();
        yield return null;
        yield return null;
        Assert.AreEqual(SceneLoader.MainMenuScene, Scene);
    }

    [UnityTest]
    public IEnumerator LevelsAreWired([ValueSource(nameof(AllLevels))] string level)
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
        int index = System.Array.IndexOf(LevelProgress.Levels, level);
        Assert.AreEqual(index + 1 < LevelProgress.Levels.Length ? LevelProgress.Levels[index + 1] : SceneLoader.MainMenuScene,
            UI.nextSceneName);
        Assert.IsTrue(Application.CanStreamedLevelBeLoaded(level));
        Assert.Greater(UI.parSeconds, 0f);
        Assert.AreEqual(3, ThePlayer.lives, "o jogador nasceu sobre um perigo");
        Assert.Less(Mathf.Abs(ThePlayer.GetComponent<Rigidbody2D>().linearVelocityY), 0.1f, "o jogador nasceu sem chão");
        Assert.IsNotNull(Object.FindAnyObjectByType<Unity.Cinemachine.CinemachineImpulseListener>());
        // A colisão do terreno é gravada na cena: precisa bater com os tiles que aparecem.
        var ground = Object.FindAnyObjectByType<CompositeCollider2D>();
        var map = ground.GetComponent<UnityEngine.Tilemaps.Tilemap>();
        foreach (var cell in map.cellBounds.allPositionsWithin)
            if (map.HasTile(cell))
                Assert.IsTrue(ground.OverlapPoint((Vector2)map.GetCellCenterWorld(cell)), "tile sem colisão em " + cell);
        // Espinhos e zona de queda não usam o composto: cada tile precisa estar no próprio colisor.
        foreach (var hazard in Object.FindObjectsByType<UnityEngine.Tilemaps.TilemapCollider2D>())
        {
            if (!hazard.CompareTag("Damage") && !hazard.CompareTag("Die")) continue;
            var tiles = hazard.GetComponent<UnityEngine.Tilemaps.Tilemap>();
            foreach (var cell in tiles.cellBounds.allPositionsWithin)
                if (tiles.HasTile(cell))
                    Assert.Contains(hazard, Physics2D.OverlapBoxAll(tiles.GetCellCenterWorld(cell), Vector2.one * 0.9f, 0f),
                        "perigo sem colisão em " + cell);
        }
        // A parede do começo existe, mas não aparece nem serve de apoio para wall jump.
        var wall = GameObject.Find("Invisible Wall");
        Assert.IsFalse(wall.GetComponent<UnityEngine.Tilemaps.TilemapRenderer>().enabled);
        Assert.AreNotEqual(LayerMask.NameToLayer("Ground"), wall.layer);
        Assert.IsTrue(System.Array.Exists(Physics2D.RaycastAll(ThePlayer.transform.position, Vector2.left, 6f),
            hit => hit.collider.gameObject == wall), "dá para sair da fase pela esquerda");
        // A zona de queda também não aparece.
        foreach (var renderer in Object.FindObjectsByType<UnityEngine.Tilemaps.TilemapRenderer>())
            if (renderer.CompareTag("Die")) Assert.IsFalse(renderer.enabled, "zona de queda visível");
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
    public IEnumerator TouchHoldMovesAndTapOrSwipeJumps()
    {
        yield return Load("Level2");
        // Escondidos fora do celular; o teste os liga para exercitar o caminho do toque.
        var controls = Object.FindAnyObjectByType<TouchOnly>(FindObjectsInactive.Include).gameObject;
        Assert.IsFalse(controls.activeSelf);
        controls.SetActive(true);
        yield return null;
        var area = GameObject.Find("TouchArea");
        var body = ThePlayer.GetComponent<Rigidbody2D>();
        var right = new PointerEventData(EventSystem.current) { pointerId = 1, position = new Vector2(Screen.width * 0.8f, 100f) };
        var other = new PointerEventData(EventSystem.current) { pointerId = 2, position = new Vector2(Screen.width * 0.2f, 100f) };

        // Segurar na direita anda para a direita, sem pular.
        ExecuteEvents.Execute(area, right, ExecuteEvents.pointerDownHandler);
        yield return new WaitForSeconds(0.4f);
        Assert.Greater(body.linearVelocityX, 1f);
        Assert.Less(body.linearVelocityY, 1f);

        // Um segundo dedo pula sem interromper o movimento.
        ExecuteEvents.Execute(area, other, ExecuteEvents.pointerDownHandler);
        yield return new WaitForSeconds(0.1f);
        Assert.Greater(body.linearVelocityY, 1f);
        Assert.Greater(body.linearVelocityX, 1f);
        ExecuteEvents.Execute(area, other, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(area, right, ExecuteEvents.pointerUpHandler);
        yield return new WaitForSeconds(2.5f);
        Assert.AreEqual(0f, body.linearVelocityX, 0.1f);

        // Arrastar para cima pula.
        ExecuteEvents.Execute(area, right, ExecuteEvents.pointerDownHandler);
        right.position += Vector2.up * Screen.height * 0.2f;
        ExecuteEvents.Execute(area, right, ExecuteEvents.dragHandler);
        yield return new WaitForSeconds(0.05f);
        Assert.Greater(body.linearVelocityY, 1f);
        ExecuteEvents.Execute(area, right, ExecuteEvents.pointerUpHandler);
        yield return new WaitForSeconds(2.5f);

        // Toque curto pula.
        ExecuteEvents.Execute(area, right, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(area, right, ExecuteEvents.pointerUpHandler);
        yield return new WaitForSeconds(0.05f);
        Assert.Greater(body.linearVelocityY, 1f);

        // Perder o foco com o dedo na tela não pode deixar o personagem andando.
        ExecuteEvents.Execute(area, right, ExecuteEvents.pointerDownHandler);
        yield return new WaitForSeconds(0.3f);
        area.GetComponent<TouchArea>().Cancel();
        Assert.AreEqual(0f, TouchArea.Move);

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
        // Maior que o tempo de vida de cada perigo, para cada um acertar uma vez só.
        player.invincibleSeconds = 0.15f;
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
        Assert.AreEqual("Frutas: 1/3", GameObject.Find("Fruits").GetComponent<TMP_Text>().text);
    }

    [UnityTest]
    public IEnumerator GoalWinsAndNextButtonLoads(
        [Values("Level1", "Level10")] string level)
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
        Assert.IsNotNull(LevelProgress.Record(level, false), "o recorde não foi salvo");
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

    private static string[] AllLevels => LevelProgress.Levels;

    [Test]
    public void ScoreAndStarsFollowTheRules()
    {
        Assert.AreEqual(1, Scoring.Stars(40f, 30f, 2, 3));
        Assert.AreEqual(3, Scoring.Stars(30f, 30f, 3, 3));
        Assert.AreEqual(1000 + 300 + 400 + 500, Scoring.Score(20f, 30f, 3, 0, false));
        Assert.AreEqual(1000, Scoring.Score(90f, 30f, 0, 1, false));
        Assert.AreEqual(2000, Scoring.Score(90f, 30f, 0, 1, true));
        Assert.AreEqual("1:05.4", Scoring.TimeText(65.45f));
    }

    [Test]
    public void RecordsKeepTheBestOfEachFieldAndFollowTheAccount()
    {
        const string account = "teste-recorde";
        try
        {
            LevelProgress.Complete("Level1", new LevelRecord { level = "Level1", score = 100, time = 20f, fruits = 1, stars = 1 });
            LevelProgress.Complete("Level1", new LevelRecord { level = "Level1", score = 50, time = 10f, fruits = 3, stars = 2 });
            var record = LevelProgress.Record("Level1", false);
            Assert.AreEqual(100, record.score);
            Assert.AreEqual(10f, record.time);
            Assert.AreEqual(3, record.fruits);
            Assert.AreEqual(2, record.stars);
            Assert.IsNull(LevelProgress.Record("Level1", true), "o modo Difícil tem recorde próprio");

            LevelProgress.SetOwner(account);
            Assert.AreEqual(100, LevelProgress.Record("Level1", false).score);
            string cloud = LevelProgress.RecordsJson;
            Assert.IsFalse(LevelProgress.MergeRecords(cloud), "recordes iguais não mudam nada");
            LevelProgress.SetOwner("");
            Assert.IsNull(LevelProgress.Record("Level1", false));
        }
        finally
        {
            PlayerPrefs.SetString(LevelProgress.OwnerPref, account);
            LevelProgress.Forget();
        }
    }

    [UnityTest]
    public IEnumerator HazardKeepsHurtingWhileTouched()
    {
        yield return Load("Level2");
        var player = ThePlayer;
        player.invincibleSeconds = 0.2f;
        player.jumpForce = 0f; // Sem o empurrão, o jogador continua encostado.
        var hazard = Hazard("Damage");
        hazard.GetComponent<BoxCollider2D>().size = new Vector2(4f, 0.5f);
        hazard.transform.position = player.transform.position + Vector3.down * 0.9f;
        // Em tempo real: a derrota zera o timeScale.
        yield return new WaitForSecondsRealtime(1.2f);
        Assert.AreEqual(0, player.lives);
    }

    [UnityTest]
    public IEnumerator EnemyPatrolsWithoutBeingPushed()
    {
        yield return Load("Level2");
        var enemy = Object.FindAnyObjectByType<Enemy>();
        var body = enemy.GetComponent<Rigidbody2D>();
        Assert.AreEqual(RigidbodyType2D.Kinematic, body.bodyType);
        Vector2 start = body.position;
        yield return new WaitForSeconds(1f);
        Assert.Greater(Mathf.Abs(body.position.x - start.x), 1f);
        Assert.AreEqual(start.y, body.position.y, 0.05f);
        Assert.AreEqual(0f, body.rotation, 0.01f);
    }

    [UnityTest]
    public IEnumerator EveryMobAnimatesFacesForwardAndHurts([Values] MobType type)
    {
        yield return Load("Level2");
        var original = Object.FindAnyObjectByType<Mob>();
        // O tipo é lido ao nascer: escolhe no original e cria uma cópia.
        original.mob = type;
        var copy = Object.Instantiate(original.gameObject);
        original.gameObject.SetActive(false);
        var enemy = copy.GetComponentInChildren<Enemy>();
        var sprite = enemy.GetComponent<SpriteRenderer>();
        var animator = enemy.GetComponent<Animator>();
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(animator.HasState(0, Animator.StringToHash(type.ToString())), "sem estado no Animator");
        Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName(type.ToString()));

        foreach (float side in new[] { -5f, 5f })
        {
            float target = enemy.transform.position.x + side;
            foreach (var point in enemy.points)
                point.position = new Vector3(target, point.position.y);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(side < 0f, sprite.flipX, "olhando para trás");
        }

        ThePlayer.lives = 3;
        Teleport(enemy.transform.position);
        yield return new WaitForSeconds(0.2f);
        Assert.Less(ThePlayer.lives, 3, "não causou dano");
    }

#if UNITY_EDITOR
    // Nenhuma fase tem armadilha ainda: o teste cria a partir do prefab, sobre o chão do início.
    private IEnumerator PlaceTrap(TrapType type, System.Action<Trap> created)
    {
        yield return Load("Level2");
        foreach (var enemy in Object.FindObjectsByType<Enemy>()) enemy.gameObject.SetActive(false);
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Trap.prefab");
        var start = ThePlayer.transform.position;
        float floor = Physics2D.Raycast(start + Vector3.right * 3f, Vector2.down, 10f, LayerMask.GetMask("Ground")).point.y;
        // A raiz fica no centro de um bloco: é assim que se posiciona na cena.
        var trap = Object.Instantiate(prefab, new Vector3(start.x + 3f, floor + 0.5f), Quaternion.identity).GetComponent<Trap>();
        trap.trap = type;
        created(trap);
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(trap.GetComponent<Animator>().HasState(0, Animator.StringToHash(type.ToString())), "sem estado no Animator");
        var box = trap.GetComponent<BoxCollider2D>();
        if (box.enabled) Assert.AreEqual(floor, box.bounds.min.y, 0.03f, "base fora do chão");
    }

    private IEnumerator DropOn(Trap trap)
    {
        Teleport((Vector2)trap.transform.position + Vector2.up * 2f);
        yield return new WaitForSeconds(0.8f);
    }

    [UnityTest]
    public IEnumerator TrapHurtsOnContact(
        [Values(TrapType.Spikes, TrapType.Saw, TrapType.SpikedBall, TrapType.SpikeHead)] TrapType type)
    {
        Trap trap = null;
        yield return PlaceTrap(type, created => trap = created);
        ThePlayer.lives = 3;
        yield return DropOn(trap);
        Assert.Less(ThePlayer.lives, 3);
    }

    [UnityTest]
    public IEnumerator FireOnlyHurtsWhileLit([Values] bool lit)
    {
        Trap trap = null;
        yield return PlaceTrap(TrapType.Fire, created =>
        {
            trap = created;
            trap.offSeconds = lit ? 0f : 100f;
            trap.warnSeconds = 0f;
            trap.onSeconds = 100f;
        });
        ThePlayer.lives = 3;
        yield return DropOn(trap);
        if (lit) Assert.Less(ThePlayer.lives, 3);
        else Assert.AreEqual(3, ThePlayer.lives);
    }

    [UnityTest]
    public IEnumerator TrampolineLaunchesWithoutHurting()
    {
        Trap trap = null;
        yield return PlaceTrap(TrapType.Trampoline, created => trap = created);
        var body = ThePlayer.GetComponent<Rigidbody2D>();
        ThePlayer.lives = 3;
        Teleport((Vector2)trap.transform.position + Vector2.up * 2f);
        float fastest = 0f;
        for (float end = Time.time + 1f; Time.time < end;)
        {
            fastest = Mathf.Max(fastest, body.linearVelocityY);
            yield return new WaitForFixedUpdate();
        }
        Assert.Greater(fastest, ThePlayer.jumpForce * 1.2f);
        Assert.AreEqual(3, ThePlayer.lives);
    }
#endif

    // Prova de que nada colocado nas fases fecha o caminho: cada perigo parado dá para passar pulando.
    // Fire fica aceso e os mobs ficam parados, um de cada vez, num trecho da patrulha com altura para pular: andando,
    // eles passam por lá. Sem nenhum trecho assim, o teste falha.
    [UnityTest]
    public IEnumerator EveryHazardCanBeJumped([Values(1, 2, 3, 4, 5, 6, 7, 8, 9, 10)] int level)
    {
        yield return Load("Level" + level);
        var traps = Object.FindObjectsByType<Trap>();
        var enemies = Object.FindObjectsByType<Enemy>();
        foreach (var trap in traps)
        {
            trap.offSeconds = trap.warnSeconds = 0f;
            trap.onSeconds = 999f;
        }
        // O Fire já começou apagado: reinicia o ciclo com os tempos acima.
        foreach (var trap in traps)
            if (trap.trap == TrapType.Fire)
            {
                trap.StopAllCoroutines();
                trap.GetComponent<BoxCollider2D>().enabled = true;
            }
        yield return new WaitForSeconds(0.2f);

        var hazards = new System.Collections.Generic.List<GameObject>();
        foreach (var trap in traps)
        {
            float bottom = trap.GetComponent<BoxCollider2D>().bounds.min.y;
            float floor = Physics2D.Raycast(new Vector2(trap.transform.position.x, bottom + 0.3f), Vector2.down, 2f,
                LayerMask.GetMask("Ground")).point.y;
            Assert.AreEqual(floor, bottom, 0.03f, trap.trap + " fora do chão em " + trap.transform.position);
            if (trap.trap != TrapType.Trampoline) hazards.Add(trap.gameObject);
        }
        foreach (var enemy in enemies)
        {
            var points = enemy.points;
            float min = Mathf.Min(points[0].position.x, points[1].position.x);
            float max = Mathf.Max(points[0].position.x, points[1].position.x);
            enemy.speed = 0f;
            var body = enemy.GetComponent<Rigidbody2D>();
            float middleX = (min + max) * 0.5f;
            float feet = enemy.GetComponent<Collider2D>().bounds.min.y;
            float spot = float.NaN;
            // Do meio para as pontas, procura onde nada impede o pulo.
            for (float away = 0f; away <= (max - min) * 0.5f && float.IsNaN(spot); away += 1f)
                foreach (float x in new[] { middleX - away, middleX + away })
                    if (float.IsNaN(spot) && Physics2D.OverlapBox(new Vector2(x - 1f, feet + 2.5f), new Vector2(5f, 4.4f), 0f,
                            LayerMask.GetMask("Ground")) == null)
                        spot = x;
            Assert.IsFalse(float.IsNaN(spot), "sem altura para pular o mob em toda a patrulha " + min + ".." + max);
            var middle = new Vector2(spot, body.position.y);
            body.position = middle;
            enemy.transform.position = middle;
            foreach (var point in points) point.position = new Vector3(middle.x, point.position.y);
            hazards.Add(enemy.gameObject);
        }

        Object.FindAnyObjectByType<TouchOnly>(FindObjectsInactive.Include).gameObject.SetActive(true);
        yield return null;
        var area = GameObject.Find("TouchArea");
        var right = new PointerEventData(EventSystem.current) { pointerId = 1, position = new Vector2(Screen.width * 0.8f, 100f) };
        var tap = new PointerEventData(EventSystem.current) { pointerId = 2, position = new Vector2(Screen.width * 0.2f, 100f) };
        var rb = ThePlayer.GetComponent<Rigidbody2D>();
        foreach (var hazard in hazards) hazard.SetActive(false);
        // Da esquerda para a direita: o perigo perto do troféu fica por último, e a vitória não atrapalha os outros.
        hazards.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

        foreach (var hazard in hazards)
        {
            hazard.SetActive(true);
            yield return new WaitForFixedUpdate();
            var box = hazard.GetComponent<Collider2D>().bounds;
            float floor = Physics2D.Raycast(new Vector2(box.center.x, box.min.y + 0.3f), Vector2.down, 2f,
                LayerMask.GetMask("Ground")).point.y;
            Teleport(new Vector2(box.min.x - 3f, floor + 0.8f));
            // Em tempo real: se a partida acabar, o timeScale zera e o teste ficaria preso.
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(UI.HasEnded, "a partida acabou antes de " + hazard.name + " x " + box.center.x + ", jogador em " + rb.position);
            ThePlayer.lives = 3;
            int damage = ThePlayer.DamageTaken;
            ExecuteEvents.Execute(area, right, ExecuteEvents.pointerDownHandler);
            bool jumped = false, again = false;
            float end = Time.time + 3f;
            while (Time.time < end && !UI.HasEnded && rb.position.x < box.max.x + 1f)
            {
                // Pula perto do perigo e usa o pulo duplo no alto.
                if (!jumped && box.min.x - rb.position.x < 1.8f)
                {
                    ExecuteEvents.Execute(area, tap, ExecuteEvents.pointerDownHandler);
                    ExecuteEvents.Execute(area, tap, ExecuteEvents.pointerUpHandler);
                    jumped = true;
                }
                else if (jumped && !again && rb.linearVelocityY < 1f)
                {
                    ExecuteEvents.Execute(area, tap, ExecuteEvents.pointerDownHandler);
                    ExecuteEvents.Execute(area, tap, ExecuteEvents.pointerUpHandler);
                    again = true;
                }
                yield return null;
            }
            ExecuteEvents.Execute(area, right, ExecuteEvents.pointerUpHandler);
            Assert.AreEqual(damage, ThePlayer.DamageTaken, "tomou dano em " + hazard.name + " x " + box.center.x);
            Assert.GreaterOrEqual(rb.position.x, box.max.x + 1f, "não passou de " + hazard.name + " x " + box.center.x);
            hazard.SetActive(false);
        }
    }

    [UnityTest]
    public IEnumerator InvisibleWallDoesNotHoldThePlayer()
    {
        yield return Load("Level1");
        var body = ThePlayer.GetComponent<Rigidbody2D>();
        Object.FindAnyObjectByType<TouchOnly>(FindObjectsInactive.Include).gameObject.SetActive(true);
        yield return null;
        var area = GameObject.Find("TouchArea");
        var left = new PointerEventData(EventSystem.current) { pointerId = 1, position = new Vector2(Screen.width * 0.2f, 100f) };
        Teleport(new Vector2(-7f, 1f));
        ExecuteEvents.Execute(area, left, ExecuteEvents.pointerDownHandler);
        yield return new WaitForSeconds(1.5f);
        Assert.Less(body.position.x, -7f, "não encostou na parede");
        Assert.Less(body.position.y, -0.8f, "ficou grudado na parede invisível");
        ExecuteEvents.Execute(area, left, ExecuteEvents.pointerUpHandler);
    }

    [UnityTest]
    public IEnumerator WallSlidesAndJumpsAway()
    {
        yield return Load("Level2");
        // O toque segura a direção: neste teste a tecla mantida chegou como solta ao FixedUpdate
        // (causa não confirmada; suspeita: Editor sem foco).
        Object.FindAnyObjectByType<TouchOnly>(FindObjectsInactive.Include).gameObject.SetActive(true);
        yield return null;
        var area = GameObject.Find("TouchArea");
        var right = new PointerEventData(EventSystem.current) { pointerId = 1, position = new Vector2(Screen.width * 0.8f, 100f) };
        var other = new PointerEventData(EventSystem.current) { pointerId = 2, position = new Vector2(Screen.width * 0.2f, 100f) };

        var wall = new GameObject("Wall") { layer = LayerMask.NameToLayer("Ground") };
        wall.AddComponent<BoxCollider2D>().size = new Vector2(1f, 30f);
        var body = ThePlayer.GetComponent<Rigidbody2D>();
        wall.transform.position = new Vector3(body.position.x + 1.17f, body.position.y + 8f);
        Teleport(body.position + Vector2.up * 6f);

        ExecuteEvents.Execute(area, right, ExecuteEvents.pointerDownHandler);
        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual(-ThePlayer.wallSlideSpeed, body.linearVelocityY, 0.5f, "não deslizou");
        ExecuteEvents.Execute(area, other, ExecuteEvents.pointerDownHandler);
        yield return new WaitForSeconds(0.05f);
        Assert.Greater(body.linearVelocityY, 5f, "não subiu");
        Assert.Less(body.linearVelocityX, -1f, "não se afastou da parede");
        ExecuteEvents.Execute(area, right, ExecuteEvents.pointerUpHandler);
    }

    // Paredes obrigatórias das fases: sem subir nelas, as fases seguintes nunca são liberadas.
    [UnityTest]
    public IEnumerator RequiredWallsCanBeClimbed(
        [Values("Level5:13:-2:15:7", "Level5:49:0:52:10", "Level9:29:-2:31:7", "Level10:26:-2:29:7", "Level10:75:0:78:11")]
        string wall)
    {
        var parts = wall.Split(':');
        float x = float.Parse(parts[1]), floor = float.Parse(parts[2]), face = float.Parse(parts[3]), top = float.Parse(parts[4]);
        yield return Load(parts[0]);
        foreach (var enemy in Object.FindObjectsByType<Enemy>()) enemy.gameObject.SetActive(false);
        Object.FindAnyObjectByType<TouchOnly>(FindObjectsInactive.Include).gameObject.SetActive(true);
        yield return null;
        var area = GameObject.Find("TouchArea");
        var right = new PointerEventData(EventSystem.current) { pointerId = 1, position = new Vector2(Screen.width * 0.8f, 100f) };
        var other = new PointerEventData(EventSystem.current) { pointerId = 2, position = new Vector2(Screen.width * 0.2f, 100f) };
        Teleport(new Vector2(x, floor + 1f));
        yield return new WaitForSeconds(0.3f);

        ExecuteEvents.Execute(area, right, ExecuteEvents.pointerDownHandler);
        var body = ThePlayer.GetComponent<Rigidbody2D>();
        bool climbed = false;
        float nextTap = 0f, highest = floor;
        // Tempo real: se o jogador morrer, o timeScale zera e o Time.time para.
        float deadline = Time.realtimeSinceStartup + 12f;
        while (Time.realtimeSinceStartup < deadline && !climbed && !UI.HasEnded)
        {
            highest = Mathf.Max(highest, body.position.y);
            climbed = body.position.x > face + 0.3f && body.position.y > top;
            if (Time.time >= nextTap)
            {
                nextTap = Time.time + 0.4f;
                ExecuteEvents.Execute(area, other, ExecuteEvents.pointerDownHandler);
            }
            yield return null;
        }
        ExecuteEvents.Execute(area, right, ExecuteEvents.pointerUpHandler);
        Assert.IsTrue(climbed, "não subiu; altura máxima " + highest + ", x " + body.position.x);
    }

    [UnityTest]
    public IEnumerator HardModeHasOneLifeAndATimeLimit()
    {
        GameSettings.Hard = true;
        yield return Load("Level2");
        Assert.AreEqual(1, ThePlayer.lives);
        Assert.IsFalse(UI.HasEnded);
        UI.parSeconds = 0.5f;
        yield return new WaitForSecondsRealtime(0.5f);
        Assert.IsTrue(UI.HasEnded);
        Assert.AreEqual("TEMPO ESGOTADO", GameObject.Find("EndPhaseText").GetComponent<TMP_Text>().text);
    }

    [UnityTest]
    public IEnumerator LosingFocusPauses()
    {
        yield return Load("Level2");
        UI.AutoPause();
        Assert.IsTrue(UI.IsPaused);
        Assert.AreEqual(0f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator SettingsChangeMusicAndEffectsSeparately()
    {
        GameSettings.MusicVolume = 1f;
        GameSettings.EffectsVolume = 1f;
        yield return Load(SceneLoader.MainMenuScene);
        var music = GameObject.Find("Music").GetComponent<AudioSource>();
        Assert.IsNotNull(music.clip);
        Assert.IsTrue(music.loop);
        Assert.IsTrue(music.ignoreListenerVolume, "o volume dos efeitos não pode mexer na música");
        float full = music.volume;

        Find("SettingsButton").onClick.Invoke();
        Assert.IsNull(GameObject.Find("Start"), "o menu não pode ficar navegável atrás do painel");
        Find("EffectsButton").onClick.Invoke();
        Assert.AreEqual(0.5f, AudioListener.volume);
        Assert.AreEqual(full, music.volume);
        Find("MusicButton").onClick.Invoke();
        Find("MusicButton").onClick.Invoke();
        Assert.AreEqual(0f, music.volume);
        Assert.AreEqual(0.5f, AudioListener.volume);
        Find("ShakeButton").onClick.Invoke();
        Assert.IsFalse(GameSettings.Shake);

        Find("SettingsBack").onClick.Invoke();
        Assert.IsNotNull(GameObject.Find("Start"));
        Assert.IsNull(GameObject.Find("SettingsBack"));
    }

    [UnityTest]
    public IEnumerator TouchControlsCanUseOnScreenButtons()
    {
        yield return Load("Level1");
        // O TouchOnly esconde os controles fora do celular.
        var controls = Object.FindAnyObjectByType<TouchScheme>(FindObjectsInactive.Include);
        controls.gameObject.SetActive(true);
        var area = controls.transform.Find("TouchArea").gameObject;
        var buttons = controls.transform.Find("TouchButtons").gameObject;
        Assert.IsTrue(area.activeSelf);
        Assert.IsFalse(buttons.activeSelf);

        // Trocar pelas configurações da pausa vale sem recarregar a fase.
        UI.SetPaused(true);
        Find("SettingsButton").onClick.Invoke();
        Find("ControlsButton").onClick.Invoke();
        Assert.IsTrue(GameSettings.TouchButtons);
        Assert.IsFalse(area.activeSelf);
        Assert.IsTrue(buttons.activeSelf);
        Assert.AreEqual(3, buttons.GetComponentsInChildren<UnityEngine.InputSystem.OnScreen.OnScreenButton>(true).Length);
        StringAssert.Contains("botão de pulo", HelpPanel.Text(true, true));

        Find("ControlsButton").onClick.Invoke();
        Assert.IsTrue(area.activeSelf);
        Assert.IsFalse(buttons.activeSelf);
    }

    [UnityTest]
    public IEnumerator HelpOpensFromTheMenuAndEscapeClosesIt()
    {
        yield return Load(SceneLoader.MainMenuScene);
        Find("HelpButton").onClick.Invoke();
        StringAssert.Contains("Espaço", GameObject.Find("Body").GetComponent<TMP_Text>().text);
        yield return Tap(keyboard.escapeKey);
        Assert.IsNull(Popup.Current);
        Assert.IsNotNull(GameObject.Find("Start"));
        StringAssert.Contains("segure um lado", HelpPanel.Text(true));
    }

    [UnityTest]
    public IEnumerator EscapeClosesThePanelBeforeUnpausing([Values("SettingsButton", "HelpButton")] string button)
    {
        yield return Load("Level2");
        UI.SetPaused(true);
        Find(button).onClick.Invoke();
        Assert.IsNotNull(Popup.Current);
        Assert.IsNull(GameObject.Find("ResumeButton"));

        yield return Tap(keyboard.escapeKey);
        Assert.IsNull(Popup.Current);
        Assert.IsTrue(UI.IsPaused);
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsNotNull(GameObject.Find("ResumeButton"));

        // Continuar o jogo por fora também fecha o painel.
        Find(button).onClick.Invoke();
        UI.Resume();
        Assert.IsNull(Popup.Current);
        UI.SetPaused(true);
        Assert.IsNotNull(GameObject.Find("ResumeButton"));
    }
}
