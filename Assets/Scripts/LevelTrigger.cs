using UnityEngine;

/// <summary>Marco da fase que dispara uma única vez quando o jogador passa. Usado puro no início.</summary>
[RequireComponent(typeof(Animator), typeof(AudioSource))]
public class LevelTrigger : MonoBehaviour
{
    public AudioClip clip;

    private bool isTriggered;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isTriggered || !collision.TryGetComponent(out Player player)) return;

        isTriggered = true;
        GetComponent<Animator>().Play("Triggered");
        GetComponent<AudioSource>().PlayOneShot(clip);
        OnTriggered(player);
    }

    protected virtual void OnTriggered(Player player)
    {
    }
}
