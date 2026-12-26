using UnityEngine;

/// <summary>Música de fundo, única e contínua entre as cenas.</summary>
public static class Music
{
    // A trilha fica abaixo dos efeitos sonoros mesmo em 100%.
    private const float BaseVolume = 0.35f;

    private static AudioSource source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Play()
    {
        if (source != null) return;
        var clip = Resources.Load<AudioClip>("Music");
        if (clip == null) return;
        var host = new GameObject("Music");
        Object.DontDestroyOnLoad(host);
        source = host.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.ignoreListenerVolume = true;
        ApplyVolume();
        source.Play();
    }

    public static void ApplyVolume()
    {
        if (source != null) source.volume = BaseVolume * GameSettings.MusicVolume;
    }
}
