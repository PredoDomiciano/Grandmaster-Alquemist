using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Janela do baú: abre a mochila de verdade, empurrada para a direita, com o baú
// à esquerda. Os espaços são cópias dos da mochila, então arrastar, ver o nome
// do item e mandar para o outro lado (botão direito ou Shift + clique)
// funcionam do mesmo jeito (UISlot). Fecha com E, I ou Esc.
public class BauUI : MonoBehaviour
{
    private const float Deslocamento = 440f;   // metade da largura do painel (860) + folga

    private static BauUI instancia;
    private static BauCasa aberto;
    private static int quadroFechou = -1;

    private InventoryInputController controle;
    private InventoryManager mochila;
    private AbaAtributos abas;
    private RectTransform painel;
    private TextMeshProUGUI titulo;
    private UISlot[] espacos;
    private Vector2 posicaoPainel;
    private int quadroAbriu;

    public static bool Aberto => aberto != null;

    public static void Abrir(BauCasa bau)
    {
        // O mesmo E que fechou não pode abrir de novo.
        if (Aberto || Time.frameCount == quadroFechou) return;

        var controle = FindAnyObjectByType<InventoryInputController>();
        if (controle == null || controle.Painel == null) return;

        // A mochila abre antes de montar: TextMeshPro quebra em painel desativado.
        controle.Definir(true);
        if (instancia == null) Montar(controle);
        instancia.Exibir(bau);
    }

    public static void Fechar()
    {
        if (Aberto) instancia.controle.Definir(false);
    }

    // Chamado pelo InventoryInputController, seja qual for a tecla que fechou.
    public static void AoFecharMochila()
    {
        if (!Aberto) return;

        aberto = null;
        quadroFechou = Time.frameCount;
        instancia.painel.anchoredPosition = instancia.posicaoPainel;
        instancia.abas.ModoBau(false);
        instancia.gameObject.SetActive(false);
    }

    /// <summary>Redesenha os espaços do baú depois de um item mudar de lugar.</summary>
    public static void Atualizar()
    {
        if (!Aberto) return;
        for (int i = 0; i < instancia.espacos.Length; i++)
        {
            instancia.espacos[i].listaBau = aberto.slots;
            instancia.espacos[i].indiceBau = i;
            instancia.espacos[i].Setup(aberto.slots[i]);
        }
    }

    // Botão direito ou Shift + clique: do baú para a mochila e vice-versa.
    public static bool MoverRapido(UISlot espaco)
    {
        if (!Aberto || espaco.slotData == null) return false;

        var destino = espaco.listaBau != null ? instancia.mochila.slots : aberto.slots;
        if (!InventoryManager.Transferir(espaco.slotData, destino, 0, destino.Count)) return false;

        instancia.mochila.AvisarMudanca();
        Atualizar();
        return true;
    }

    private static void Montar(InventoryInputController controle)
    {
        GameObject painel = controle.Painel;
        Transform gradeMochila = painel.transform.Find("GridMochila");
        Vector2 tamanho = ((RectTransform)painel.transform).rect.size;

        var tela = new GameObject("Tela Bau", typeof(RectTransform));
        tela.transform.SetParent(painel.transform, false);
        var rtTela = (RectTransform)tela.transform;
        rtTela.sizeDelta = tamanho;
        rtTela.anchoredPosition = new Vector2(-2f * Deslocamento, 0f);

        instancia = tela.AddComponent<BauUI>();
        instancia.controle = controle;
        instancia.painel = (RectTransform)painel.transform;
        instancia.abas = painel.GetComponent<AbaAtributos>();
        instancia.mochila = FindAnyObjectByType<UIInventory>().playerInventory;

        RectTransform janela = TemaUI.CriarJanela(tela.transform, tamanho);
        instancia.titulo = TemaUI.CriarTitulo(janela, 600f, tamanho.y * 0.5f - 72f);

        TextMeshProUGUI dica = TemaUI.CriarTexto("Dica", janela, 24, TemaUI.CremeApagado, new Vector2(760f, 34f), new Vector2(0f, -tamanho.y * 0.5f + 62f));
        dica.text = "Botão direito ou Shift + clique manda o item para o outro lado";

        instancia.CriarEspacos(gradeMochila, janela);
    }

    private void CriarEspacos(Transform gradeMochila, Transform janela)
    {
        var grade = new GameObject("Grid Bau", typeof(RectTransform), typeof(GridLayoutGroup));
        grade.transform.SetParent(janela, false);

        var origem = (RectTransform)gradeMochila;
        var rt = (RectTransform)grade.transform;
        rt.anchorMin = origem.anchorMin;
        rt.anchorMax = origem.anchorMax;
        rt.pivot = origem.pivot;
        rt.sizeDelta = origem.sizeDelta;
        rt.anchoredPosition = origem.anchoredPosition;

        var modelo = gradeMochila.GetComponent<GridLayoutGroup>();
        var layout = grade.GetComponent<GridLayoutGroup>();
        layout.cellSize = modelo.cellSize;
        layout.spacing = modelo.spacing;
        layout.constraint = modelo.constraint;
        layout.constraintCount = modelo.constraintCount;
        layout.childAlignment = modelo.childAlignment;

        espacos = new UISlot[gradeMochila.childCount];
        for (int i = 0; i < espacos.Length; i++)
        {
            Transform copia = Instantiate(gradeMochila.GetChild(0), grade.transform, false);
            copia.name = "Espaco Bau " + (i + 1);
            espacos[i] = copia.GetComponent<UISlot>();
            espacos[i].SetSelected(false);
        }
    }

    private void Exibir(BauCasa bau)
    {
        aberto = bau;
        quadroAbriu = Time.frameCount;
        titulo.text = bau.GetComponent<MovelCasa>().item.itemName;

        posicaoPainel = painel.anchoredPosition;
        painel.anchoredPosition = posicaoPainel + new Vector2(Deslocamento, 0f);
        abas.ModoBau(true);
        gameObject.SetActive(true);
        Atualizar();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && Time.frameCount != quadroAbriu)
        {
            Fechar();
        }
    }

    private void OnDestroy()
    {
        if (instancia == this) aberto = null;
    }
}
