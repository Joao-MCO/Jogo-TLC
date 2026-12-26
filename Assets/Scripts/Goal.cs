using System.Collections;
using UnityEngine;

public class Goal : LevelTrigger
{
    public float victoryDelay = 1f;

    protected override void OnTriggered(Player player)
    {
        player.Finish();
        // O tempo vale o toque na chegada, não a tela que abre depois.
        FindAnyObjectByType<LevelUI>().StopClock();
        StartCoroutine(ShowVictory());
    }

    private IEnumerator ShowVictory()
    {
        yield return new WaitForSeconds(victoryDelay);
        FindAnyObjectByType<LevelUI>().ShowVictory();
    }
}
