using UnityEngine;

// Os nomes devem bater com os estados do Animator.
public enum CollectableType
{
    Apple,
    Banana,
    Cherry,
    Kiwi,
    Melon,
    Orange,
    Pineapple,
    Strawberry
}

public class Collectable : MonoBehaviour
{
    public CollectableType collectable;
    public AudioClip collectedClip;

    private Animator animator;
    private bool isCollected;

    private void Start()
    {
        animator = GetComponent<Animator>();
        animator.Play(collectable.ToString());
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isCollected || !collision.TryGetComponent(out Player player)) return;

        isCollected = true;
        GetComponent<Collider2D>().enabled = false;
        player.Collect();
        GetComponent<AudioSource>().PlayOneShot(collectedClip);
        animator.Play("Collected");
        Destroy(gameObject, 0.5f);
    }
}
