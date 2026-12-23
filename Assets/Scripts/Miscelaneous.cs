using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Miscelaneous : MonoBehaviour
{
    public bool endpoint;
    public bool checkpoint;
    public GameObject endingUi;
    public GameObject endingTextGameObject;
    public GameObject nextLevelGameObject;
    public GameObject player;
    public AudioClip startClip;

    public AudioClip checkpointClip;
    public AudioClip endpointClip;
    private bool isTriggered;
    private Animator animator;
    private Button nextLevelButton;
    private TMP_Text endingText;
    private AudioSource audioSource;



    void Start()
    {
        animator = GetComponent<Animator>();
        nextLevelButton = nextLevelGameObject.GetComponent<Button>();
        endingText = endingTextGameObject.GetComponent<TMP_Text>();
        audioSource = GetComponent<AudioSource>();


    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player") && !isTriggered)
        {
            StartCoroutine(Trigger());
            if (checkpoint)
            {
                PlaySFX(checkpointClip);
                player.GetComponent<Player>().spawnPosition = new Vector2(this.transform.position.x, this.transform.position.y);
            } 
            else if (endpoint)
            {
                PlaySFX(endpointClip);
            }
            else
            {
                PlaySFX(startClip);
            }
        }
    }

    private void PlaySFX(AudioClip audioClip, float volume=1f)
    {
        audioSource.clip = audioClip;
        audioSource.volume = volume;
        audioSource.Play();
    }

    IEnumerator Trigger()
    {
        animator.Play("Triggered");
        isTriggered = true;
        yield return new WaitForSeconds(1f);
        if (endpoint)
        {
            endingText.text = "YOU WIN";
            nextLevelButton.interactable = true;
            endingUi.SetActive(true);
            Time.timeScale = 0;
        }
    }
}
