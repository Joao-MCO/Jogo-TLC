using UnityEngine;

/// <summary>Inimigo que patrulha entre pontos. Corpo cinemático: não é empurrado nem tomba.</summary>
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public class Enemy : MonoBehaviour
{
    public float speed = 2f;
    public Transform[] points;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Mob mob;
    private Vector2 lift;
    private int i;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        mob = GetComponentInParent<Mob>();
        if (mob != null && mob.TryGetShape(out Mob.Shape shape)) Fit(shape);
    }

    private void Start()
    {
        if (mob != null) GetComponent<Animator>().Play(mob.mob.ToString());
    }

    // As fases foram montadas com o colisor dos personagens: um maior sobe para a base ficar na mesma altura.
    private void Fit(Mob.Shape shape)
    {
        var box = GetComponent<BoxCollider2D>();
        float oldBottom = box.offset.y - box.size.y * 0.5f;
        box.size = shape.size;
        box.offset = shape.offset;
        lift = Vector2.up * ((oldBottom - (shape.offset.y - shape.size.y * 0.5f)) * transform.lossyScale.y);
        transform.position += (Vector3)lift;
    }

    private void FixedUpdate()
    {
        Vector2 target = (Vector2)points[i].position + lift;
        Vector2 next = Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);
        rb.MovePosition(next);
        // Os personagens olham para a direita; espelha quando anda para a esquerda.
        if (Mathf.Abs(target.x - rb.position.x) > 0.01f) spriteRenderer.flipX = target.x < rb.position.x;
        if (Vector2.Distance(next, target) < 0.05f) i = (i + 1) % points.Length;
    }
}
