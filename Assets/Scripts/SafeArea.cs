using UnityEngine;

/// <summary>Mantém o conteúdo fora do notch e dos cantos arredondados do celular.</summary>
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private Rect applied;

    private void Update()
    {
        // A área muda quando o aparelho é virado.
        if (Screen.safeArea == applied) return;
        applied = Screen.safeArea;
        var rect = (RectTransform)transform;
        var screen = new Vector2(Screen.width, Screen.height);
        rect.anchorMin = applied.min / screen;
        rect.anchorMax = applied.max / screen;
    }
}
