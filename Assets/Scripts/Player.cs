using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class Player : MonoBehaviour
{
    public int lives = 3;

    public Vector2 spawnPosition = new Vector2(-5.8f, -1f);
    public int collectables = 0;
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
    public GameObject endingUi;
    public GameObject lifeHud;
    public GameObject endingTextGameObject;
    public AudioClip jumpClip;
    public AudioClip hurtClip;

    private int extraJumps;
    private Rigidbody2D rb;
    private bool isGrounded;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private AudioSource audioSource;
    private bool isDoubleJumping;
    private float invincibleUntil;
    private TMP_Text lifeText;
    private TMP_Text endingText;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();
        lifeText = lifeHud.GetComponent<TMP_Text>();
        lifeText.text = lives.ToString() + "x";
        endingText = endingTextGameObject.GetComponent<TMP_Text>();
    }
    void Update()
    {
        lifeText.text = lives.ToString() + "x";

        if (isGrounded)
        {        
            extraJumps = extraJumpsValue;
            isDoubleJumping = false;
        }

        if (JumpPressed())
        {
            if (isGrounded)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocityX, jumpForce);
                PlaySFX(jumpClip);
            }
            else if(extraJumps > 0)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocityX, doubleJumpForce);
                PlaySFX(jumpClip);
                isDoubleJumping = true;
                extraJumps--;
            }
        }

    }

    private void FixedUpdate()
    {
        isGrounded = Physics2D.OverlapCircle(
            groundCheck.position,
            groundCheckRadius,
            groundLayer
        );

        float moveInput = ReadMoveInput();

        rb.linearVelocity = new Vector2(
            moveInput * movementSpeed,
            rb.linearVelocityY
        );

        SetAnimation(moveInput);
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
        if(isGrounded)
        {
            if(moveInput == 0)
            {
                animator.Play("Idle");
            }else
            {
                Vector3 scale = animator.transform.localScale;
                scale.x = Mathf.Abs(scale.x) * Mathf.Sign(moveInput);
                animator.transform.localScale = scale;
                animator.Play("Walk");
            }
        }
        else
        {
            if(rb.linearVelocityY > 0)
            {
                if(isDoubleJumping) animator.Play("Double Jump");
                else animator.Play("Jump");
                
            }
            else
            {
                animator.Play("Fall");
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Damage") && Time.time >= invincibleUntil)
        {
            lives--;
            invincibleUntil = Time.time + invincibleSeconds;
            rb.linearVelocity = new Vector2(rb.linearVelocityX, jumpForce);
            StartCoroutine(BlinkRed());
            PlaySFX(hurtClip);
        }

        if (collision.gameObject.CompareTag("Die"))
        {
            lives--;
            invincibleUntil = Time.time + invincibleSeconds;
            StartCoroutine(Respawn(invincibleSeconds));
        }

        if (lives <= 0)
        {
            Die();
        }
    }

    private IEnumerator BlinkRed()
    {
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        spriteRenderer.color = Color.white;
    }

    private IEnumerator Respawn(float duration)
    {
        yield return new WaitForSeconds(duration);
        transform.position = spawnPosition;
    }

    private void Die()
    {
        endingText.text = "YOU LOSE";
        endingUi.SetActive(true);
        Time.timeScale = 0;
    }

    private void PlaySFX(AudioClip audioClip, float volume=1f)
    {
        audioSource.clip = audioClip;
        audioSource.volume = volume;
        audioSource.Play();
    }
}
