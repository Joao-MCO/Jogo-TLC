using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Sons de clique e de navegação de um botão.</summary>
[RequireComponent(typeof(Button))]
public class ButtonSound : MonoBehaviour, ISelectHandler, IPointerEnterHandler
{
    [SerializeField] private AudioClip click;
    [SerializeField] private AudioClip focus;

    // Sobrevive à troca de cena, senão o clique que carrega uma fase seria cortado.
    private static AudioSource source;
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(() => Play(click));
    }

    // Só navegação por teclado/gamepad: a seleção feita por código não toca som.
    public void OnSelect(BaseEventData data)
    {
        if (data is AxisEventData) Play(focus);
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (button.interactable) Play(focus);
    }

    private static void Play(AudioClip clip)
    {
        if (source == null)
        {
            var host = new GameObject("UiAudio");
            DontDestroyOnLoad(host);
            source = host.AddComponent<AudioSource>();
        }
        source.PlayOneShot(clip);
    }
}
