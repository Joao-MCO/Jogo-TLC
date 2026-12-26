using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Melhores marcas de uma fase em um modo. Cada campo guarda o melhor já feito.</summary>
[Serializable]
public class LevelRecord
{
    public string level;
    public bool hard;
    public int score;
    public float time;
    public int fruits;
    public int stars;
}

/// <summary>Fases do jogo, em ordem, quantas o jogador já completou e os recordes de cada uma.</summary>
public static class LevelProgress
{
    private const string GuestKey = "CompletedLevels";
    public const string OwnerPref = "AccountId";

    // Fase nova: acrescente aqui, no Build Settings e um botão na seleção do menu.
    public static readonly string[] Levels =
        { "Level1", "Level2", "Level3", "Level4", "Level5", "Level6", "Level7", "Level8", "Level9", "Level10" };

    [Serializable]
    private class RecordList
    {
        public List<LevelRecord> items = new List<LevelRecord>();
    }

    /// <summary>Disparado quando o jogador avança ou melhora um recorde.</summary>
    public static event Action Changed;

    /// <summary>Id da conta dona do progresso neste aparelho; vazio para visitante.</summary>
    public static string Owner => PlayerPrefs.GetString(OwnerPref, "");

    /// <summary>Onde o progresso atual fica gravado: cada conta tem o seu.</summary>
    public static string Key => Scoped(GuestKey);

    public static string RecordsKey => Scoped("Records");

    /// <summary>Recordes do dono atual, no formato que vai para a nuvem.</summary>
    public static string RecordsJson => PlayerPrefs.GetString(RecordsKey, "");

    public static int Completed => PlayerPrefs.GetInt(Key, 0);

    /// <summary>A primeira fase é livre; as demais abrem quando a anterior é completada.</summary>
    public static bool IsUnlocked(int index) => index <= Completed;

    public static void Complete(string scene, LevelRecord run = null)
    {
        bool changed = Raise(Array.IndexOf(Levels, scene) + 1);
        if (run != null) changed |= Merge(new[] { run });
        if (changed) Changed?.Invoke();
    }

    /// <summary>Recorde da fase no modo pedido, ou nulo se ela nunca foi completada nele.</summary>
    public static LevelRecord Record(string level, bool hard) =>
        Parse(RecordsJson).items.Find(r => r.level == level && r.hard == hard);

    /// <summary>Junta recordes vindos de fora (nuvem ou visitante), campo a campo.</summary>
    public static bool MergeRecords(string json) => Merge(Parse(json).items);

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
        string guestRecords = PlayerPrefs.GetString("Records", "");
        PlayerPrefs.SetString(OwnerPref, id);
        if (id.Length > 0)
        {
            Raise(guest);
            MergeRecords(guestRecords);
            PlayerPrefs.DeleteKey(GuestKey);
            PlayerPrefs.DeleteKey("Records");
        }
        PlayerPrefs.Save();
    }

    /// <summary>Apaga o progresso local da conta atual e volta ao visitante.</summary>
    public static void Forget()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.DeleteKey(RecordsKey);
        SetOwner("");
    }

    private static string Scoped(string key) => Owner.Length == 0 ? key : key + "." + Owner;

    private static RecordList Parse(string json) =>
        (string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<RecordList>(json)) ?? new RecordList();

    private static bool Merge(IEnumerable<LevelRecord> incoming)
    {
        RecordList records = Parse(RecordsJson);
        bool changed = false;
        foreach (LevelRecord other in incoming)
        {
            LevelRecord mine = records.items.Find(r => r.level == other.level && r.hard == other.hard);
            if (mine == null)
            {
                records.items.Add(other);
                changed = true;
                continue;
            }
            if (other.score > mine.score) { mine.score = other.score; changed = true; }
            if (other.time < mine.time) { mine.time = other.time; changed = true; }
            if (other.fruits > mine.fruits) { mine.fruits = other.fruits; changed = true; }
            if (other.stars > mine.stars) { mine.stars = other.stars; changed = true; }
        }
        if (!changed) return false;
        PlayerPrefs.SetString(RecordsKey, JsonUtility.ToJson(records));
        PlayerPrefs.Save();
        return true;
    }
}
