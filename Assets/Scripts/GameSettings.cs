using UnityEngine;

/// <summary>Preferências do aparelho, independentes da conta.</summary>
public static class GameSettings
{
    public const string HardPref = "HardMode";
    public const string MusicPref = "MusicVolume";

    /// <summary>Modo Difícil: uma vida só e tempo limitado.</summary>
    public static bool Hard
    {
        get => PlayerPrefs.GetInt(HardPref, 0) == 1;
        set => PlayerPrefs.SetInt(HardPref, value ? 1 : 0);
    }

    /// <summary>De 0 a 1.</summary>
    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicPref, 1f);
        set
        {
            PlayerPrefs.SetFloat(MusicPref, value);
            PlayerPrefs.Save();
        }
    }
}
