using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour
{
    public float speed = 2f;
    public float waitSeconds = 1f;
    public Transform[] points;

    /// <summary>Velocidade do passo atual; quem está em cima soma à própria.</summary>
    public Vector2 Velocity { get; private set; }

    private Rigidbody2D rb;
    private int i;
    private float waitUntil;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        transform.position = points[0].position;
    }

    private void FixedUpdate()
    {
        if (Time.time < waitUntil)
        {
            Velocity = Vector2.zero;
            return;
        }

        Vector2 target = points[i].position;
        Vector2 next = Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);
        Velocity = (next - rb.position) / Time.fixedDeltaTime;
        rb.MovePosition(next);

        if (Vector2.Distance(next, target) < 0.001f)
        {
            waitUntil = Time.time + waitSeconds;
            i = (i + 1) % points.Length;
        }
    }
}
