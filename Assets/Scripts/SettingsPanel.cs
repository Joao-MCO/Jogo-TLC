using TMPro;
using UnityEngine;

/// <summary>Volume da música e dos efeitos e tremor de câmera.</summary>
public class SettingsPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text musicLabel;
    [SerializeField] private TMP_Text effectsLabel;
    [SerializeField] private TMP_Text shakeLabel;
    [SerializeField] private TMP_Text controlsLabel;

    private void OnEnable() => Refresh();

    public void CycleMusic()
    {
        GameSettings.MusicVolume = Next(GameSettings.MusicVolume);
        Music.ApplyVolume();
        Refresh();
    }

    public void CycleEffects()
    {
        GameSettings.EffectsVolume = Next(GameSettings.EffectsVolume);
        Refresh();
    }

    public void ToggleShake()
    {
        GameSettings.Shake = !GameSettings.Shake;
        Refresh();
    }

    public void ToggleControls()
    {
        GameSettings.TouchButtons = !GameSettings.TouchButtons;
        Refresh();
    }

    // 100% → 50% → desligado → 100%.
    private static float Next(float volume) => volume > 0.75f ? 0.5f : volume > 0.25f ? 0f : 1f;

    private static string Volume(float volume) =>
        volume <= 0f ? "NÃO" : Mathf.RoundToInt(volume * 100f) + "%";

    private void Refresh()
    {
        musicLabel.text = "MÚSICA: " + Volume(GameSettings.MusicVolume);
        effectsLabel.text = "EFEITOS: " + Volume(GameSettings.EffectsVolume);
        shakeLabel.text = "TREMOR: " + (GameSettings.Shake ? "SIM" : "NÃO");
        controlsLabel.text = "CELULAR: " + (GameSettings.TouchButtons ? "BOTÕES" : "TOQUE");
    }
}
