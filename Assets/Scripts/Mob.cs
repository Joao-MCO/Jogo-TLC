using System;
using UnityEngine;

// Os nomes devem bater com os estados do Animator. O primeiro é o padrão das fases.
public enum MobType
{
    MaskDude,
    NinjaFrog,
    PinkMan,
    Saw,
    RockHead,
    SpikeHead
}

/// <summary>Escolhe, na raiz do prefab, qual inimigo aparece.</summary>
public class Mob : MonoBehaviour
{
    [Serializable]
    public struct Shape
    {
        public MobType mob;
        public Vector2 size;
        public Vector2 offset;
    }

    public MobType mob;

    [Tooltip("Colisor dos inimigos cujo desenho não tem o tamanho dos personagens.")]
    [SerializeField] private Shape[] shapes;

    public bool TryGetShape(out Shape shape)
    {
        int index = Array.FindIndex(shapes ?? Array.Empty<Shape>(), s => s.mob == mob);
        shape = index < 0 ? default : shapes[index];
        return index >= 0;
    }
}
