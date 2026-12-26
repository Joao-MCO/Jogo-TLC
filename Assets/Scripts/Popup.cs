using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Painel aberto por cima de um menu (configurações e ajuda). Só um fica aberto por vez.</summary>
public class Popup : MonoBehaviour
{
    [Tooltip("Escondidos enquanto aberto, para a navegação por teclado ou gamepad não ir para trás do painel.")]
    [SerializeField] private GameObject[] hideWhileOpen;
    [SerializeField] private Button first;

    private readonly List<GameObject> hidden = new List<GameObject>();
    private GameObject opener;

    public static Popup Current { get; private set; }

    public void Open()
    {
        if (Current != null) Current.Close();
        opener = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        foreach (GameObject target in hideWhileOpen)
        {
            if (!target.activeSelf) continue;
            target.SetActive(false);
            hidden.Add(target);
        }
        gameObject.SetActive(true);
        Current = this;
        // Sem seleção anterior nem gamepad, o foco só atrapalharia: espaço acionaria o botão.
        Select(opener != null || Gamepad.current != null ? first.gameObject : null);
    }

    public void Close()
    {
        gameObject.SetActive(false);
        foreach (GameObject target in hidden) target.SetActive(true);
        hidden.Clear();
        Select(opener);
    }

    private void OnDisable()
    {
        if (Current == this) Current = null;
    }

    private static void Select(GameObject target)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(target);
    }
}
