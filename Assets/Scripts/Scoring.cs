using UnityEngine;

/// <summary>Regras de pontos, estrelas e tempo de uma fase.</summary>
public static class Scoring
{
    public const int MaxStars = 3;

    /// <summary>Uma estrela por terminar, outra por todas as frutas, outra por bater o tempo-alvo.</summary>
    public static int Stars(float seconds, float par, int fruits, int totalFruits) =>
        1 + (fruits >= totalFruits ? 1 : 0) + (seconds <= par ? 1 : 0);

    /// <summary>
    /// 1000 por terminar, 100 por fruta, 10 por segundo abaixo do dobro do alvo e 500 sem levar dano.
    /// O modo Difícil dobra o total.
    /// </summary>
    public static int Score(float seconds, float par, int fruits, int damageTaken, bool hard)
    {
        int score = 1000 + fruits * 100 + Mathf.Max(0, Mathf.FloorToInt(par * 2f - seconds)) * 10;
        if (damageTaken == 0) score += 500;
        return hard ? score * 2 : score;
    }

    /// <summary>Limite de tempo do modo Difícil.</summary>
    public static float TimeLimit(float par) => par * 1.5f;

    public static string TimeText(float seconds)
    {
        int tenths = Mathf.FloorToInt(seconds * 10f);
        return (tenths / 600) + ":" + (tenths / 10 % 60).ToString("00") + "." + tenths % 10;
    }

    public static string StarText(int stars) =>
        "<color=#FFD23F>" + new string('★', stars) + "</color><color=#6B5A4A>" + new string('★', MaxStars - stars) + "</color>";
}
