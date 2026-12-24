using System;
using UnityEngine;

/// <summary>
/// Fundo em camadas que acompanha a câmera. Cada camada usa um SpriteRenderer em modo Tiled
/// com três larguras de sprite, então o deslocamento se repete sem deixar bordas à mostra.
/// </summary>
[DefaultExecutionOrder(1000)] // Depois do Cinemachine, para não tremer.
public class ParallaxBackground : MonoBehaviour
{
    [Serializable]
    private struct Layer
    {
        public SpriteRenderer renderer;
        [Tooltip("0 = parada em relação à câmera; 1 = presa ao mundo.")]
        public float factor;
    }

    [SerializeField] private Layer[] layers;
    [Tooltip("Deslocamento contínuo, para cenas com câmera parada (menu).")]
    [SerializeField] private float scrollSpeed;

    private Camera view;

    private void LateUpdate()
    {
        if (view == null) view = Camera.main;
        if (view == null) return;

        Vector3 center = view.transform.position;
        transform.position = new Vector3(center.x, center.y, 0f);

        foreach (Layer layer in layers)
        {
            Transform t = layer.renderer.transform;
            float width = layer.renderer.sprite.bounds.size.x * t.lossyScale.x;
            float travel = (center.x + scrollSpeed * Time.time) * layer.factor;
            t.localPosition = new Vector3(-Mathf.Repeat(travel + width * 0.5f, width) + width * 0.5f, 0f, 0f);
        }
    }
}
