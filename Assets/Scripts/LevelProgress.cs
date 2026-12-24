using System;
using UnityEngine;

/// <summary>Fases do jogo, em ordem, e quantas o jogador já completou.</summary>
public static class LevelProgress
{
    private const string GuestKey = "CompletedLevels";
    public const string OwnerPref = "AccountId";

    // Fase nova: acrescente aqui, no Build Settings e um botão na seleção do menu.
    public static readonly string[] Levels = { "Level1", "Level2" };

    /// <summary>Disparado quando o jogador avança.</summary>
    public static event Action Advanced;

    /// <summary>Id da conta dona do progresso neste aparelho; vazio para visitante.</summary>
    public static string Owner => PlayerPrefs.GetString(OwnerPref, "");

    /// <summary>Onde o progresso atual fica gravado: cada conta tem o seu.</summary>
    public static string Key => Owner.Length == 0 ? GuestKey : GuestKey + "." + Owner;

    public static int Completed => PlayerPrefs.GetInt(Key, 0);

    /// <summary>A primeira fase é livre; as demais abrem quando a anterior é completada.</summary>
    public static bool IsUnlocked(int index) => index <= Completed;

    public static void Complete(string scene)
    {
        if (Raise(Array.IndexOf(Levels, scene) + 1)) Advanced?.Invoke();
    }

    /// <summary>Aplica um progresso vindo de fora. O maior valor sempre vence.</summary>
    public static bool Raise(int completed)
    {
        completed = Math.Min(completed, Levels.Length);
        if (completed <= Completed) return false;
        PlayerPrefs.SetInt(Key, completed);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>
    /// Passa o aparelho para uma conta, ou para o visitante (vazio). O progresso de
    /// visitante é movido para a conta, para não reaparecer na próxima que entrar.
    /// </summary>
    public static void SetOwner(string id)
    {
        int guest = PlayerPrefs.GetInt(GuestKey, 0);
        PlayerPrefs.SetString(OwnerPref, id);
        if (id.Length > 0)
        {
            Raise(guest);
            PlayerPrefs.DeleteKey(GuestKey);
        }
        PlayerPrefs.Save();
    }

    /// <summary>Apaga o progresso local da conta atual e volta ao visitante.</summary>
    public static void Forget()
    {
        PlayerPrefs.DeleteKey(Key);
        SetOwner("");
    }
}
