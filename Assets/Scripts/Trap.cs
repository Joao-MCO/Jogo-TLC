using System;
using System.Collections;
using UnityEngine;

// Os nomes devem bater com os estados do Animator. A base do primeiro serve de referência para os outros.
public enum TrapType
{
    Spikes,
    Saw,
    SpikedBall,
    SpikeHead,
    Fire,
    Trampoline
}

/// <summary>Armadilha parada: o campo <see cref="trap"/> escolhe qual aparece.</summary>
[RequireComponent(typeof(Animator), typeof(BoxCollider2D))]
public class Trap : MonoBehaviour
{
    [Serializable]
    public struct Shape
    {
        public Vector2 size;
        public Vector2 offset;
        [Tooltip("Os sprites têm resoluções diferentes: os espinhos ocupam um bloco, o resto segue os personagens.")]
        public float scale;
    }

    public TrapType trap;

    [Header("Fire")]
    public float offSeconds = 2f;
    public float warnSeconds = 0.5f;
    public float onSeconds = 2f;

    [Header("Trampoline")]
    [Tooltip("Força do lançamento, em múltiplos do pulo do jogador.")]
    public float bounce = 1.5f;

    [Tooltip("Colisor de cada tipo, na ordem do enum, com a base na base do desenho.")]
    [SerializeField] private Shape[] shapes;

    private Animator animator;
    private BoxCollider2D box;

    // Em Start, para o tipo poder ser escolhido logo depois de criar o objeto por código.
    private void Start()
    {
        animator = GetComponent<Animator>();
        box = GetComponent<BoxCollider2D>();

        Shape shape = shapes[(int)trap];
        box.size = shape.size;
        box.offset = shape.offset;
        // Todos apoiam a base onde a dos espinhos ficaria, também quando girados no teto ou na parede.
        float lift = Bottom(shapes[0]) - Bottom(shape);
        transform.position += transform.up * (lift * transform.lossyScale.y);
        transform.localScale *= shape.scale;

        tag = trap == TrapType.Trampoline ? "Untagged" : "Damage";
        animator.Play(trap.ToString());
        if (trap == TrapType.Fire) StartCoroutine(Burn());
    }

    private static float Bottom(Shape shape) => (shape.offset.y - shape.size.y * 0.5f) * shape.scale;

    private IEnumerator Burn()
    {
        while (true)
        {
            // Apagado não colide: parado em cima dele, o jogador não estaria "no chão" para pular.
            box.enabled = false;
            animator.Play("Fire");
            yield return new WaitForSeconds(offSeconds);
            animator.Play("Fire Hit");
            yield return new WaitForSeconds(warnSeconds);
            box.enabled = true;
            animator.Play("Fire On");
            yield return new WaitForSeconds(onSeconds);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (trap != TrapType.Trampoline || !collision.gameObject.TryGetComponent(out Player player)) return;
        // Só por cima: encostar de lado não lança.
        if (collision.collider.bounds.min.y < box.bounds.max.y - 0.15f) return;

        Rigidbody2D body = collision.rigidbody;
        body.linearVelocity = new Vector2(body.linearVelocityX, player.jumpForce * bounce);
        animator.Play("Trampoline Jump", 0, 0f);
    }
}
