using System.Collections;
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

    public int Collectables { get; private set; }
    public Vector2 SpawnPosition { get; private set; }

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

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();
        SpawnPosition = transform.position;
    }

    private void Start()
    {
        ui = FindAnyObjectByType<LevelUI>();
        ui.SetLives(lives);
        ui.SetCollectables(Collectables);
    }

    private void Update()
    {
        // Update continua rodando com timeScale 0.
        if (Time.timeScale == 0f || isRespawning) return;

        if (isGrounded)
        {
            extraJumps = extraJumpsValue;
            isDoubleJumping = false;
        }

        if (!JumpPressed()) return;

        if (isGrounded)
        {
            Jump(jumpForce);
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

        float moveInput = ReadMoveInput();
        Vector2 velocity = new Vector2(moveInput * movementSpeed, rb.linearVelocityY);
        if (platform != null)
        {
            velocity.x += platform.Velocity.x;
            // Acompanha a descida; a subida quem resolve é a colisão.
            if (platform.Velocity.y < 0f && velocity.y <= 0f) velocity.y = platform.Velocity.y;
        }
        rb.linearVelocity = velocity;

        SetAnimation(moveInput);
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

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isFinished || isRespawning) return;

        bool fell = collision.gameObject.CompareTag("Die");
        bool hurt = collision.gameObject.CompareTag("Damage") && Time.time >= invincibleUntil;
        if (!fell && !hurt) return;

        lives--;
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

    private bool JumpPressed()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        return (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
    }

    private float ReadMoveInput()
    {
        float move = 0f;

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
