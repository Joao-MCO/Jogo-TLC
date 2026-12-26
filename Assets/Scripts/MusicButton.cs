using TMPro;
using UnityEngine;

/// <summary>Botão que alterna o volume da música entre 100%, 50% e desligada.</summary>
public class MusicButton : MonoBehaviour
{
    [SerializeField] private TMP_Text label;

    private void OnEnable() => Refresh();

    public void Cycle()
    {
        float volume = GameSettings.MusicVolume;
        GameSettings.MusicVolume = volume > 0.75f ? 0.5f : volume > 0.25f ? 0f : 1f;
        Music.ApplyVolume();
        Refresh();
    }

    private void Refresh()
    {
        float volume = GameSettings.MusicVolume;
        label.text = volume <= 0f ? "MÚSICA: DESLIGADA" : "MÚSICA: " + Mathf.RoundToInt(volume * 100f) + "%";
    }
}
