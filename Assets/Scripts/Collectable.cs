using System.Collections;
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
    private Animator animator;
    private bool isCollected;
    private AudioSource audioSource;
    public AudioClip collectedClip;



    void Start()
    {
        animator = GetComponent<Animator>();
        animator.Play(collectable.ToString());
        audioSource = GetComponent<AudioSource>();
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (isCollected || !collision.gameObject.CompareTag("Player")) return;
        if (!collision.gameObject.TryGetComponent(out Player player)) return;

        isCollected = true;
        GetComponent<Collider2D>().enabled = false;
        player.collectables += 1;
        PlaySFX(collectedClip);
        StartCoroutine(Collected());
    }

    private void PlaySFX(AudioClip audioClip, float volume=1f)
    {
        audioSource.clip = audioClip;
        audioSource.volume = volume;
        audioSource.Play();
    }

    IEnumerator Collected()
    {
        animator.Play("Collected");
        yield return new WaitForSeconds(0.5f);
        Destroy(gameObject);
    }
}
