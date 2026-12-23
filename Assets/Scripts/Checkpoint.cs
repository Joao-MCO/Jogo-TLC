public class Checkpoint : LevelTrigger
{
    protected override void OnTriggered(Player player)
    {
        player.SetCheckpoint(transform.position);
    }
}
