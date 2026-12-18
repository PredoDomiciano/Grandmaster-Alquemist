using System.Collections.Generic;
using UnityEngine;

public class PlayerAxe : MonoBehaviour
{
    [Header("Área compartilhada")]
    [SerializeField] private PlayerActionArea actionArea;

    [Header("Alvos")]
    [SerializeField] private LayerMask treeLayers;

    private void Awake()
    {
        ResolveReferences();
    }

    // Animation Event no frame exato do impacto da animação do machado.
    public void UseAxeHit()
    {
        if (!ResolveReferences())
        {
            return;
        }

        Collider2D[] hits =
            actionArea.GetToolHits(treeLayers);

        HashSet<TreeObject> damagedTrees =
            new HashSet<TreeObject>();

        foreach (Collider2D hit in hits)
        {
            TreeObject tree =
                hit.GetComponentInParent<TreeObject>();

            if (tree != null && damagedTrees.Add(tree))
            {
                tree.TakeHit(FerramentaNaMao.Dano(this, TipoFerramenta.Machado));
            }
        }

        // som só quando acerta uma árvore (machado no ar não faz "toc")
        if (damagedTrees.Count > 0) Sons.Tocar("ferr_machado", 0.8f);
    }

    private bool ResolveReferences()
    {
        if (actionArea == null)
        {
            actionArea = GetComponent<PlayerActionArea>();
        }

        if (actionArea != null)
        {
            return true;
        }

        Debug.LogWarning(
            "PlayerAxe: PlayerActionArea não configurado.",
            gameObject
        );

        return false;
    }
}