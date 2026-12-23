using System.Collections;
using UnityEngine;

public class Goal : LevelTrigger
{
    public float victoryDelay = 1f;

    protected override void OnTriggered(Player player)
    {
        player.Finish();
        StartCoroutine(ShowVictory());
    }

    private IEnumerator ShowVictory()
    {
        yield return new WaitForSeconds(victoryDelay);
        FindAnyObjectByType<LevelUI>().ShowVictory();
    }
}
