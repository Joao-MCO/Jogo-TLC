using UnityEngine;

/// <summary>Inimigo que patrulha entre pontos. Corpo cinemático: não é empurrado nem tomba.</summary>
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public class Enemy : MonoBehaviour
{
    public float speed = 2f;
    public Transform[] points;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private int i;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void FixedUpdate()
    {
        Vector2 target = points[i].position;
        Vector2 next = Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);
        rb.MovePosition(next);
        // O sprite olha para a esquerda; espelha quando anda para a direita.
        if (Mathf.Abs(target.x - rb.position.x) > 0.01f) spriteRenderer.flipX = target.x > rb.position.x;
        if (Vector2.Distance(next, target) < 0.05f) i = (i + 1) % points.Length;
    }
}
