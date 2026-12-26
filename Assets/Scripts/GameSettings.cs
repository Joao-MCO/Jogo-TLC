using UnityEngine;

/// <summary>Preferências do aparelho, independentes da conta.</summary>
public static class GameSettings
{
    public const string HardPref = "HardMode";
    public const string MusicPref = "MusicVolume";
    public const string EffectsPref = "EffectsVolume";
    public const string ShakePref = "CameraShake";
    public const string ButtonsPref = "TouchButtons";

    public static event System.Action ControlsChanged;

    /// <summary>No celular: botões na tela em vez de toques e gestos.</summary>
    public static bool TouchButtons
    {
        get => PlayerPrefs.GetInt(ButtonsPref, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(ButtonsPref, value ? 1 : 0);
            PlayerPrefs.Save();
            ControlsChanged?.Invoke();
        }
    }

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

    /// <summary>De 0 a 1. Vale para tudo o que não é música.</summary>
    public static float EffectsVolume
    {
        get => PlayerPrefs.GetFloat(EffectsPref, 1f);
        set
        {
            PlayerPrefs.SetFloat(EffectsPref, value);
            PlayerPrefs.Save();
            ApplyEffectsVolume();
        }
    }

    public static bool Shake
    {
        get => PlayerPrefs.GetInt(ShakePref, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(ShakePref, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // Os efeitos saem de várias fontes: o volume do ouvinte alcança todas. A música o ignora.
    [RuntimeInitializeOnLoadMethod]
    public static void ApplyEffectsVolume() => AudioListener.volume = EffectsVolume;
}
