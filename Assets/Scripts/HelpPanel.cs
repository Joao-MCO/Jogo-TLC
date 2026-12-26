using TMPro;
using UnityEngine;

/// <summary>Instruções do jogo, com os controles do aparelho em uso.</summary>
public class HelpPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text body;

    private void OnEnable() => body.text = Text(Application.isMobilePlatform, GameSettings.TouchButtons);

    public static string Text(bool touch, bool buttons = false) =>
        "Chegue ao troféu sem perder todas as vidas.\nSe cair, você volta ao último ponto salvo.\n\n"
        + (touch
            ? (buttons
                ? "Andar: botões de seta.\n"
                  + "Pular: botão de pulo.\n"
                : "Andar: segure um lado da tela.\n"
                  + "Pular: toque rápido ou arraste para cima.\nAndando, toque com outro dedo.\n")
              + "Pulo duplo: pule de novo no ar.\n"
              + "Parede: ande contra ela para deslizar\ne pule para subir.\n"
              + "Pausar: botão II."
            : "Andar: A/D ou setas (gamepad: analógico ou D-pad).\n"
              + "Pular: Espaço (gamepad: botão A).\n"
              + "Pulo duplo: pule de novo no ar.\n"
              + "Parede: ande contra ela para deslizar\ne pule para subir.\n"
              + "Pausar: Esc (gamepad: Start).")
        + "\n\nEstrelas: terminar, pegar todas as frutas\ne bater o tempo-alvo.\n"
        + "Modo Difícil: 1 vida, tempo limitado e mais pontos.";
}
