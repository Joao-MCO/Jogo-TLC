using UnityEngine;

/// <summary>Liga os botões na tela ou a área de toque, conforme a configuração.</summary>
public class TouchScheme : MonoBehaviour
{
    [SerializeField] private GameObject gestures;
    [SerializeField] private GameObject buttons;

    private void OnEnable()
    {
        GameSettings.ControlsChanged += Apply;
        Apply();
    }

    private void OnDisable() => GameSettings.ControlsChanged -= Apply;

    private void Apply()
    {
        gestures.SetActive(!GameSettings.TouchButtons);
        buttons.SetActive(GameSettings.TouchButtons);
    }
}
