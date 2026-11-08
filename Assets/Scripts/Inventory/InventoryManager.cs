using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class InventoryManager : MonoBehaviour
{
    // Os 9 primeiros slots da lista são a hotbar (teclas 1 a 9).
    public const int HotbarSize = 9;

    [Header("Configurações")]
    public int maxSlots = 9; //

    private static readonly string[] SementesExtras = { "seed_arroz_jade", "seed_lingzhi_purpura", "seed_lotus_carmesim", "seed_erva_lua" };
    private const int QuantidadeExtra = 5;

    [Header("Itens Iniciais (Começo do Jogo)")]
    [SerializeField] private ItemData sementeInicial; // Arraste o ScriptableObject da Semente aqui no Inspector!
    [SerializeField] private int quantidadeInicial = 15; // Quantas sementes ele começa na mão

    [Header("Dados do Inventário")]
    public List<InventorySlot> slots = new List<InventorySlot>(); //[cite: 15]

    public event Action OnInventoryChanged; //[cite: 15]
    public event Action OnSelectionChanged;

    private static readonly Key[] hotbarKeys =
    {
        Key.Digit1, Key.Digit2, Key.Digit3,
        Key.Digit4, Key.Digit5, Key.Digit6,
        Key.Digit7, Key.Digit8, Key.Digit9
    };

    /// <summary>Índice do slot da hotbar que está "na mão" (0 a 8).</summary>
    public int SelectedIndex { get; private set; }

    /// <summary>Item que está atualmente na mão. Null se o slot estiver vazio.</summary>
    public ItemData SelectedItem
    {
        get
        {
            if (slots == null ||
                SelectedIndex < 0 ||
                SelectedIndex >= slots.Count)
            {
                return null;
            }

            InventorySlot slot = slots[SelectedIndex];

            if (slot == null || slot.amount <= 0)
            {
                return null;
            }

            return slot.item;
        }
    }

    void Start()
    {
        // Se já tem inventário salvo de uma cena anterior, usa ele em vez de recomeçar.
        if (InventoryPersistente.TemDadosSalvos)
        {
            slots = InventoryPersistente.slotsSalvos;
            OnInventoryChanged?.Invoke();
            OnSelectionChanged?.Invoke();
            return;
        }

        // Garante que a lista cria os espaços vazios logo na abertura[cite: 15]
        if (slots.Count == 0)
        {
            for (int i = 0; i < maxSlots; i++) //[cite: 15]
            {
                slots.Add(new InventorySlot(null, 0)); //[cite: 13, 15]
            }
        }

        // --- Ferramentas nos primeiros slots da hotbar (Resources/Ferramentas),
        // na ordem machado, enxada, picareta, regador, espada ---
        ItemFerramenta[] ferramentas = Resources.LoadAll<ItemFerramenta>("Ferramentas");
        System.Array.Sort(ferramentas, (a, b) => a.tipo.CompareTo(b.tipo));
        int proximoSlot = 0;
        foreach (ItemFerramenta ferramenta in ferramentas)
        {
            if (proximoSlot >= slots.Count) break;
            slots[proximoSlot].item = ferramenta;
            slots[proximoSlot].amount = 1;
            proximoSlot++;
        }

        // --- Dá a semente inicial logo depois das ferramentas ---
        if (sementeInicial != null && proximoSlot < slots.Count)
        {
            slots[proximoSlot].item = sementeInicial; //[cite: 13, 16]
            slots[proximoSlot].amount = quantidadeInicial; //[cite: 13]

            // Avisa a interface gráfica (UIInventory) para desenhar o ícone da semente no primeiro slot[cite: 15, 17]
            OnInventoryChanged?.Invoke(); //[cite: 15]
            Debug.Log($"[InventoryManager] Jogador começou com {quantidadeInicial}x {sementeInicial.itemName} no Slot {proximoSlot + 1}!"); //[cite: 16]
        }

        // --- Um pouco de cada semente espiritual nos espaços seguintes ---
        foreach (string nome in SementesExtras)
        {
            ItemData semente = RegistroItens.Item(nome);
            proximoSlot++;
            if (semente == null || proximoSlot >= slots.Count) continue;
            slots[proximoSlot].item = semente;
            slots[proximoSlot].amount = QuantidadeExtra;
        }
        OnInventoryChanged?.Invoke();

        OnSelectionChanged?.Invoke();
    }

    private void Update()
    {
        // Não troca de item com o jogo pausado (inventário aberto / menu de pause).
        if (Keyboard.current == null || Time.timeScale == 0f)
        {
            return;
        }

        for (int i = 0; i < hotbarKeys.Length; i++)
        {
            if (Keyboard.current[hotbarKeys[i]].wasPressedThisFrame)
            {
                SelectSlot(i);
                return;
            }
        }
    }

    /// <summary>Seleciona um slot da hotbar (0 a 8).</summary>
    public void SelectSlot(int index)
    {
        int clamped = Mathf.Clamp(index, 0, HotbarSize - 1);

        SelectedIndex = clamped;
        OnSelectionChanged?.Invoke();
    }

    public bool AddItem(ItemData itemToAdd, int amountToAdd) //[cite: 15, 16]
    {
        if (itemToAdd.isStackable) //[cite: 15, 16]
        {
            foreach (InventorySlot slot in slots) //[cite: 15]
            {
                if (slot.item == itemToAdd && slot.amount < itemToAdd.maxStack) //[cite: 15, 16]
                {
                    int spaceLeft = itemToAdd.maxStack - slot.amount; //[cite: 15, 16]
                    if (amountToAdd <= spaceLeft) //[cite: 15]
                    {
                        slot.AddAmount(amountToAdd); //[cite: 13, 15]
                        OnInventoryChanged?.Invoke(); //[cite: 15]
                        return true; //[cite: 15]
                    }
                    else
                    {
                        slot.AddAmount(spaceLeft); //[cite: 13, 15]
                        amountToAdd -= spaceLeft; //[cite: 15]
                    }
                }
            }
        }

        foreach (InventorySlot slot in slots) //[cite: 15]
        {
            if (slot.item == null && amountToAdd > 0) //[cite: 15]
            {
                slot.item = itemToAdd; //[cite: 13, 15]
                slot.amount = amountToAdd; //[cite: 13, 15]
                OnInventoryChanged?.Invoke(); //[cite: 15]
                return true; //[cite: 15]
            }
        }

        Debug.Log("Inventário cheio!"); //[cite: 15]
        return false; //[cite: 15]
    }

    /// <summary>
    /// Manda o item da barra rápida para a mochila, ou da mochila para a barra:
    /// primeiro completa pilhas do mesmo item, depois usa o primeiro espaço
    /// vazio. Sem lugar, o que sobrar fica onde está.
    /// </summary>
    public bool MoverParaOutroLado(int indice)
    {
        if (indice < 0 || indice >= slots.Count) return false;
        InventorySlot origem = slots[indice];
        if (origem.item == null || origem.amount <= 0) return false;

        bool saiDaBarra = indice < HotbarSize;
        int inicio = saiDaBarra ? HotbarSize : 0;
        int fim = saiDaBarra ? slots.Count : Mathf.Min(HotbarSize, slots.Count);

        if (!Transferir(origem, slots, inicio, fim)) return false;
        AvisarMudanca();
        return true;
    }

    /// <summary>
    /// Passa o item de um espaço para uma faixa de outra lista (a própria
    /// mochila ou um baú). Devolve se algo mudou de lugar.
    /// </summary>
    public static bool Transferir(InventorySlot origem, List<InventorySlot> destino, int inicio, int fim)
    {
        if (origem.item == null || origem.amount <= 0) return false;
        int antes = origem.amount;

        if (origem.item.isStackable)
        {
            for (int i = inicio; i < fim && origem.amount > 0; i++)
            {
                if (destino[i].item != origem.item) continue;
                int cabe = Mathf.Min(origem.item.maxStack - destino[i].amount, origem.amount);
                destino[i].amount += cabe;
                origem.amount -= cabe;
            }
        }

        for (int i = inicio; i < fim && origem.amount > 0; i++)
        {
            if (destino[i].item != null) continue;
            destino[i].item = origem.item;
            destino[i].amount = origem.amount;
            origem.amount = 0;
        }

        if (origem.amount == 0) origem.item = null;
        return origem.amount != antes;
    }

    /// <summary>Avisa a interface de que os espaços mudaram por fora (baú).</summary>
    public void AvisarMudanca()
    {
        OnInventoryChanged?.Invoke();
        OnSelectionChanged?.Invoke();
    }

    /// <summary>Gasta itens do slot que está na mão (ex.: estudar um tomo).</summary>
    public void ConsumirSelecionado(int quantidade)
    {
        if (SelectedItem == null || quantidade <= 0) return;

        InventorySlot slot = slots[SelectedIndex];
        slot.amount -= quantidade;
        if (slot.amount <= 0)
        {
            slot.amount = 0;
            slot.item = null;
        }
        OnInventoryChanged?.Invoke();
        OnSelectionChanged?.Invoke();
    }

    /// <summary>Quantos deste item há na mochila inteira.</summary>
    public int Contar(ItemData item)
    {
        int total = 0;
        foreach (InventorySlot slot in slots)
        {
            if (slot != null && slot.item == item) total += slot.amount;
        }
        return total;
    }

    /// <summary>Tira até "quantidade" deste item (venda na loja). Devolve quantos tirou.</summary>
    public int Remover(ItemData item, int quantidade)
    {
        int tirados = 0;
        foreach (InventorySlot slot in slots)
        {
            if (tirados >= quantidade) break;
            if (slot == null || slot.item != item || slot.amount <= 0) continue;
            int aqui = System.Math.Min(slot.amount, quantidade - tirados);
            slot.amount -= aqui;
            tirados += aqui;
            if (slot.amount <= 0)
            {
                slot.amount = 0;
                slot.item = null;
            }
        }
        if (tirados > 0)
        {
            OnInventoryChanged?.Invoke();
            OnSelectionChanged?.Invoke();
        }
        return tirados;
    }

    /// <summary>Tem pelo menos um deste item em algum slot?</summary>
    public bool Possui(ItemData item)
    {
        foreach (InventorySlot slot in slots)
        {
            if (slot != null && slot.item == item && slot.amount > 0) return true;
        }
        return false;
    }

    private void OnDestroy()
    {
        // Salva o estado atual pra próxima cena poder recuperar.
        InventoryPersistente.slotsSalvos = slots;
    }
}