using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Clique esquerdo = usar o que está selecionado na hotbar:
//  - machado, enxada, picareta, regador -> a ferramenta (ToolManager);
//  - espada -> ataque (o PlayerCombat cuida, só com a espada na mão);
//  - semente ou outro item -> interagir/plantar (o mesmo que a tecla E);
//  - móvel -> nada aqui: quem coloca é a DecoracaoCasa.
// As teclas antigas das ferramentas continuam funcionando como atalho.
public class UsarItemDaMao : MonoBehaviour
{
    private InventoryManager inventario;
    private ToolManager ferramentas;
    private PlayerFarmingController fazenda;

    private void Awake()
    {
        inventario = GetComponent<InventoryManager>();
        ferramentas = GetComponent<ToolManager>();
        fazenda = GetComponent<PlayerFarmingController>();
    }

    // O PlayerCombat pergunta isto antes de atacar com o clique.
    public static bool EspadaNaMao(GameObject jogadora)
    {
        var inv = jogadora.GetComponent<InventoryManager>();
        if (inv == null)
        {
            return true;   // sem inventário: comportamento antigo (clique sempre ataca)
        }
        return inv.SelectedItem is ItemFerramenta f && f.tipo == TipoFerramenta.Espada;
    }

    private void Update()
    {
        if (inventario == null || Time.timeScale == 0f || Mouse.current == null ||
            !Mouse.current.leftButton.wasPressedThisFrame)
        {
            return;
        }
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;   // clique em cima da interface (hotbar, inventário)
        }

        ItemData item = inventario.SelectedItem;
        if (item is ItemFerramenta ferramenta)
        {
            if (ferramenta.tipo == TipoFerramenta.Pesca)
            {
                // Vara de pesca: lança, fisga ou recolhe (Pesca/Pescaria.cs).
                Pescaria pescaria = GetComponent<Pescaria>();
                if (pescaria == null) pescaria = gameObject.AddComponent<Pescaria>();
                pescaria.Usar(ferramenta);
            }
            else if (ferramenta.tipo != TipoFerramenta.Espada && ferramentas != null)
            {
                ferramentas.UsarFerramenta(ferramenta.tipo);
            }
        }
        else if (item is ItemTomo tomo)
        {
            tomo.Usar(inventario);
        }
        else if (item is ItemConsumivelQi consumivel)
        {
            consumivel.Usar(inventario);
        }
        else if (item is ItemPilulaAvanco avanco)   // antes da ItemPilula (é uma)
        {
            avanco.Usar(inventario);
        }
        else if (item is ItemPilula pilula)
        {
            pilula.Usar(inventario);
        }
        else if (item is ItemPergaminho pergaminho)
        {
            pergaminho.Usar(inventario);
        }
        else if (Adubo.EhAdubo(item) && Adubo.Usar(inventario, GetComponent<PlayerActionArea>()))
        {
            // Essência de Sangue em cima de uma planta (reino 2).
        }
        else if (item != null && !(item is ItemMovel) && fazenda != null)
        {
            fazenda.Interagir();
        }
    }
}
