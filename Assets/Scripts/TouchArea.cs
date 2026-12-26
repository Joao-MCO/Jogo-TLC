using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Controle por toque na tela toda. Segurar anda para o lado em que o dedo está; um toque curto ou
/// arrastar para cima pula. Com um dedo andando, qualquer outro toque pula na hora.
/// </summary>
public class TouchArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const float HoldSeconds = 0.12f;
    private const float TapSeconds = 0.2f;
    private const float SwipeScreenFraction = 0.06f;

    /// <summary>-1, 0 ou 1.</summary>
    public static float Move { get; private set; }

    private static bool jumpQueued;

    private bool holding;
    private int finger;
    private float downAt;
    private float swipeFrom;
    private bool swiped;
    private Vector2 position;

    public static bool ConsumeJump()
    {
        bool jump = jumpQueued;
        jumpQueued = false;
        return jump;
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (holding)
        {
            jumpQueued = true;
            return;
        }
        holding = true;
        finger = data.pointerId;
        downAt = Time.unscaledTime;
        position = data.position;
        swipeFrom = position.y;
        swiped = false;
    }

    public void OnDrag(PointerEventData data)
    {
        if (!holding || data.pointerId != finger) return;
        position = data.position;
        // O ponto de partida desce junto com o dedo, para um novo arrasto valer outro pulo.
        swipeFrom = Mathf.Min(swipeFrom, position.y);
        if (position.y - swipeFrom < Screen.height * SwipeScreenFraction) return;
        swipeFrom = position.y;
        swiped = true;
        jumpQueued = true;
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (!holding || data.pointerId != finger) return;
        if (!swiped && Time.unscaledTime - downAt < TapSeconds) jumpQueued = true;
        Release();
    }

    private void Update()
    {
        if (holding && Time.unscaledTime - downAt >= HoldSeconds)
            Move = position.x < Screen.width * 0.5f ? -1f : 1f;
    }

    // Ao perder o foco o OnPointerUp pode não chegar, e o dedo ficaria preso andando.
    private void OnApplicationFocus(bool focused)
    {
        if (!focused) Cancel();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) Cancel();
    }

    private void OnDisable() => Cancel();

    /// <summary>Esquece o dedo em uso e o pulo pendente.</summary>
    public void Cancel()
    {
        Release();
        jumpQueued = false;
    }

    private void Release()
    {
        holding = false;
        Move = 0f;
    }
}
