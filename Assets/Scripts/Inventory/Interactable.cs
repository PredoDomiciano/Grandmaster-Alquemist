using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Qualquer coisa com que o jogador possa interagir apertando E.
/// </summary>
public interface IInteractable
{
    void Interact(GameObject interactor);
}

/// <summary>
/// Componente pronto para NPCs, lojas, placas, etc.
/// Coloque num objeto que tenha Collider2D e ligue a ação no campo On Interact.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Interactable : MonoBehaviour, IInteractable
{
    [Tooltip("O que acontece quando o jogador aperta E perto deste objeto.")]
    [SerializeField] private UnityEvent onInteract;

    public void Interact(GameObject interactor)
    {
        onInteract?.Invoke();
    }
}