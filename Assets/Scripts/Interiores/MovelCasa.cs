using System.Collections.Generic;
using UnityEngine;

// Marca um objeto da casa como móvel: pode ser pego e colocado em outro lugar.
public class MovelCasa : MonoBehaviour
{
    public static readonly List<MovelCasa> Todos = new List<MovelCasa>();

    public ItemMovel item;

    private void OnEnable() => Todos.Add(this);
    private void OnDisable() => Todos.Remove(this);
}
