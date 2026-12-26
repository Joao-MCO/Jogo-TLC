using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator), typeof(SpriteRenderer))]
[RequireComponent(typeof(AudioSource))]
public class Player : MonoBehaviour
{
    public int lives = 3;
    public float movementSpeed = 5f;
    public float jumpForce = 10f;
    [FormerlySerializedAs("dobuleJumpForce")]
    public float doubleJumpForce = 5f;
    public float invincibleSeconds = 1f;
    public float respawnTime = 0.25f;
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;
    public int extraJumpsValue = 1;
    public AudioClip jumpClip;
    public AudioClip hurtClip;
    public float wallSlideSpeed = 2f;
    [Tooltip("Tempo sem controle lateral depois do wall jump, para o impulso afastar da parede.")]
    public float wallJumpLockSeconds = 0.18f;

    public int Collectables { get; private set; }
    public Vector2 SpawnPosition { get; private set; }
    public int DamageTaken { get; private set; }

    private int extraJumps;
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private AudioSource audioSource;
    private LevelUI ui;
    private MovingPlatform platform;
    private bool isGrounded;
    private bool isDoubleJumping;
    private bool isRespawning;
    private bool isFinished;
    private float invincibleUntil;
    private Collider2D body;
    private CinemachineImpulseSource impulse;
    private float wallJumpUntil;
    private int wallSide;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();
        body = GetComponent<Collider2D>();
        impulse = GetComponent<CinemachineImpulseSource>();
        // Parado sobre um perigo, o corpo dormiria e OnCollisionStay2D deixaria de ser chamado.
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        SpawnPosition = transform.position;
    }

    private void Start()
    {
        ui = FindAnyObjectByType<LevelUI>();
        if (GameSettings.Hard) lives = 1;
        ui.SetLives(lives);
    }

    private void Update()
    {
        // Consumido sempre, para um toque feito na pausa não virar pulo depois.
        bool touchJump = TouchArea.ConsumeJump();
        // Update continua rodando com timeScale 0.
        if (Time.timeScale == 0f || isRespawning) return;

        if (isGrounded)
        {
            extraJumps = extraJumpsValue;
            isDoubleJumping = false;
        }

        if (!touchJump && !JumpPressed()) return;

        if (isGrounded)
        {
            Jump(jumpForce);
        }
        else if (wallSide != 0)
        {
            WallJump();
        }
        else if (extraJumps > 0)
        {
            isDoubleJumping = true;
            extraJumps--;
            Jump(doubleJumpForce);
        }
    }

    private void FixedUpdate()
    {
        if (isRespawning) return;

        Collider2D ground = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        isGrounded = ground != null;
        platform = isGrounded ? ground.GetComponentInParent<MovingPlatform>() : null;

        wallSide = isGrounded ? 0 : TouchingWall(-1) ? -1 : TouchingWall(1) ? 1 : 0;

        float moveInput = ReadMoveInput();
        bool locked = Time.time < wallJumpUntil;
        Vector2 velocity = new Vector2(locked ? rb.linearVelocityX : moveInput * movementSpeed, rb.linearVelocityY);
        // Empurrando contra a parede, a queda fica lenta.
        if (wallSide != 0 && moveInput == wallSide) velocity.y = Mathf.Max(velocity.y, -wallSlideSpeed);
        if (platform != null)
        {
            velocity.x += platform.Velocity.x;
            // Acompanha a descida; a subida quem resolve é a colisão.
            if (platform.Velocity.y < 0f && velocity.y <= 0f) velocity.y = platform.Velocity.y;
        }
        rb.linearVelocity = velocity;

        SetAnimation(locked ? Mathf.Sign(velocity.x) : moveInput);
    }

    public void Collect()
    {
        Collectables++;
        ui.SetCollectables(Collectables);
    }

    public void SetCheckpoint(Vector2 position)
    {
        SpawnPosition = position;
    }

    /// <summary>Fase vencida: o jogador não pode mais tomar dano.</summary>
    public void Finish()
    {
        isFinished = true;
    }

    private void OnCollisionEnter2D(Collision2D collision) => CheckHazard(collision);

    // Quem continua encostado volta a tomar dano quando a invencibilidade acaba.
    private void OnCollisionStay2D(Collision2D collision) => CheckHazard(collision);

    private void CheckHazard(Collision2D collision)
    {
        if (isFinished || isRespawning) return;

        bool fell = collision.gameObject.CompareTag("Die");
        bool hurt = collision.gameObject.CompareTag("Damage") && Time.time >= invincibleUntil;
        if (!fell && !hurt) return;

        lives--;
        DamageTaken++;
        if (impulse != null && GameSettings.Shake) impulse.GenerateImpulse();
        invincibleUntil = Time.time + invincibleSeconds;
        ui.SetLives(lives);
        if (hurt) audioSource.PlayOneShot(hurtClip);

        if (lives <= 0)
        {
            isFinished = true;
            ui.ShowDefeat();
        }
        else if (fell)
        {
            StartCoroutine(Respawn());
        }
        else
        {
            rb.linearVelocity = new Vector2(rb.linearVelocityX, jumpForce);
            StartCoroutine(BlinkRed());
        }
    }

    private void Jump(float force)
    {
        rb.linearVelocity = new Vector2(rb.linearVelocityX, force);
        audioSource.PlayOneShot(jumpClip);
    }

    private bool TouchingWall(int side)
    {
        Bounds bounds = body.bounds;
        var center = new Vector2(bounds.center.x + side * (bounds.extents.x + 0.05f), bounds.center.y);
        return Physics2D.OverlapBox(center, new Vector2(0.08f, bounds.size.y * 0.6f), 0f, groundLayer) != null;
    }

    private void WallJump()
    {
        wallJumpUntil = Time.time + wallJumpLockSeconds;
        extraJumps = extraJumpsValue;
        isDoubleJumping = false;
        rb.linearVelocity = new Vector2(-wallSide * movementSpeed, jumpForce);
        wallSide = 0;
        audioSource.PlayOneShot(jumpClip);
    }

    private bool JumpPressed()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        return (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
    }

    private float ReadMoveInput()
    {
        float move = TouchArea.Move;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move += 1f;
        }

        Gamepad gamepad = Gamepad.current;
        if (move == 0f && gamepad != null)
        {
            float stick = gamepad.leftStick.x.ReadValue() + gamepad.dpad.x.ReadValue();
            if (Mathf.Abs(stick) > 0.5f) move = Mathf.Sign(stick);
        }

        return move;
    }

    private void SetAnimation(float moveInput)
    {
        if (moveInput != 0f)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(moveInput);
            transform.localScale = scale;
        }

        if (isGrounded) animator.Play(moveInput == 0f ? "Idle" : "Walk");
        else if (wallSide != 0 && rb.linearVelocityY <= 0f) animator.Play("Wall Jump");
        else if (rb.linearVelocityY > 0f) animator.Play(isDoubleJumping ? "Double Jump" : "Jump");
        else animator.Play("Fall");
    }

    private IEnumerator BlinkRed()
    {
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        spriteRenderer.color = Color.white;
    }

    private IEnumerator Respawn()
    {
        isRespawning = true;
        yield return new WaitForSeconds(respawnTime);
        rb.linearVelocity = Vector2.zero;
        rb.position = SpawnPosition;
        transform.position = SpawnPosition;
        invincibleUntil = Time.time + invincibleSeconds;
        isRespawning = false;
    }
}
