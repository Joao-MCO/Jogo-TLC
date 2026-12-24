using UnityEngine;

/// <summary>Esconde o objeto em aparelhos sem tela de toque como entrada principal.</summary>
public class TouchOnly : MonoBehaviour
{
    private void Awake() => gameObject.SetActive(Application.isMobilePlatform);
}
