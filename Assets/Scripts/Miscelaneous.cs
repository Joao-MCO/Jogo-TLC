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
    private bool isTriggered;
    private Animator animator;
    private Button nextLevelButton;
    private TMP_Text endingText;

    void Start()
    {
        animator = GetComponent<Animator>();
        nextLevelButton = nextLevelGameObject.GetComponent<Button>();
        endingText = endingTextGameObject.GetComponent<TMP_Text>();

    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player") && !isTriggered)
        {
            StartCoroutine(Trigger());
            if (checkpoint)
            {
                player.GetComponent<Player>().spawnPosition = new Vector2(this.transform.position.x, this.transform.position.y);
            }
        }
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
