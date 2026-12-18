using System.Collections.Generic;
using UnityEngine;

public class PlayerPickaxe : MonoBehaviour
{
    [Header("Área compartilhada")]
    [SerializeField] private PlayerActionArea actionArea;

    [Header("Alvos")]
    [SerializeField] private LayerMask stoneLayers;

    private void Awake()
    {
        ResolveReferences();
    }

    // Animation Event no frame exato do impacto da animação da picareta.
    public void UsePickaxeHit()
    {
        if (!ResolveReferences())
        {
            return;
        }

        Collider2D[] hits =
            actionArea.GetToolHits(stoneLayers);

        HashSet<Stone> damagedStones =
            new HashSet<Stone>();

        foreach (Collider2D hit in hits)
        {
            Stone stone =
                hit.GetComponentInParent<Stone>();

            if (stone != null && damagedStones.Add(stone))
            {
                stone.TakeHit(FerramentaNaMao.Dano(this, TipoFerramenta.Picareta));
            }
        }

        if (damagedStones.Count > 0) Sons.Tocar("ferr_picareta", 0.75f);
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
            "PlayerPickaxe: PlayerActionArea não configurado.",
            gameObject
        );

        return false;
    }
}