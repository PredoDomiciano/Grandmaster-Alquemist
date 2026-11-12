using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Aba "Criar" da mochila: receitas de móveis (baú, caldeirão, canalizador de
// Qi), da Bateria de Qi e das ferramentas por minério (machado e picareta,
// níveis 1 a 5). 4 receitas por página, com setas.
//  - Receita que exige um reino ainda não alcançado aparece em cinza, com
//    "Exige o reino X", e o botão fica desligado.
//  - Ferramenta nova troca a anterior no mesmo espaço da barra (a anterior é
//    gasta na receita a partir do nível 2).
public class PaginaCriar : MonoBehaviour
{
    private class Receita
    {
        public string Resultado;
        public (string item, int quantidade)[] Ingredientes;
        public int Reino;            // reino de cultivo exigido (0 = nenhum)
        public string Substitui;     // ferramenta trocada no mesmo espaço (asset)
        public TextMeshProUGUI Custo;
        public TextMeshProUGUI Nome;
        public Button Botao;
        public Image Icone;
    }

    private const int PorPagina = 4;
    private static readonly Color Faixa = new Color(0.05f, 0.02f, 0.02f, 0.45f);
    private static readonly Color Cinza = new Color(0.55f, 0.52f, 0.5f);

    // Minério de cada nível de ferramenta (nível 1 a 5) e o que mais vai junto.
    private static readonly (string sufixo, string minerio, string gema, int gemas, string madeira, int madeiras, int reino)[] Niveis =
    {
        ("1", "Cobre_Azul", "Carvao", 4, "Wood", 6, 0),
        ("2", "Ferro_Estelar", "Gema_Medio", 2, "Wood", 8, 0),
        ("3", "Prata_Lunar", "Gema_Alto", 2, "Wood", 8, 3),
        ("4", "Ouro_Espiritual", "Gema_Superior", 2, "Madeira_Antiga", 4, 4),
        ("5", "Meteorito_Celeste", "Gema_Celestial", 2, "Madeira_Antiga", 6, 5),
    };

    private readonly List<Receita> receitas = new List<Receita>();
    private readonly List<GameObject> linhas = new List<GameObject>();
    private RectTransform janela;
    private int pagina;

    private InventoryManager mochila;

    public static PaginaCriar Criar(Transform pai, Vector2 tamanho)
    {
        var go = new GameObject("Tela Criar", typeof(RectTransform));
        go.transform.SetParent(pai, false);
        ((RectTransform)go.transform).sizeDelta = tamanho;
        PaginaCriar pagina = go.AddComponent<PaginaCriar>();
        pagina.MontarReceitas();
        pagina.Montar(tamanho);
        return pagina;
    }

    private void MontarReceitas()
    {
        receitas.Add(new Receita { Resultado = BauCasa.NomeItem, Ingredientes = new[] { ("Wood", 10) } });
        receitas.Add(new Receita { Resultado = CaldeiraoCasa.NomeItem, Ingredientes = new[] { ("Stone", 15), ("Wood", 5) } });

        foreach (string ferramenta in new[] { "Machado", "Picareta" })
        {
            for (int n = 0; n < Niveis.Length; n++)
            {
                var nivel = Niveis[n];
                string anterior = n == 0 ? ferramenta : $"{ferramenta}_{n}";
                var ingredientes = new List<(string, int)> { (nivel.minerio, 10), (nivel.gema, nivel.gemas), (nivel.madeira, nivel.madeiras) };
                if (n > 0) ingredientes.Add((anterior, 1));   // nível 1 troca a inicial, mas não a exige
                receitas.Add(new Receita
                {
                    Resultado = $"{ferramenta}_{nivel.sufixo}",
                    Ingredientes = ingredientes.ToArray(),
                    Reino = nivel.reino,
                    Substitui = anterior,
                });
            }
        }

        // Reino 5 (Abertura de Meridianos): canalizador de Qi e a bateria dele.
        receitas.Add(new Receita { Resultado = CanalizadorQi.NomeItem, Reino = 5, Ingredientes = new[] { ("Ouro_Espiritual", 6), ("Bloco_Jade", 2), ("Madeira_Antiga", 4) } });
        receitas.Add(new Receita { Resultado = CanalizadorQi.NomeBateria, Reino = 5, Ingredientes = new[] { ("Gema_Superior", 1), ("Bloco_Jade", 2) } });

        // Só as receitas cujo resultado já existe no projeto.
        receitas.RemoveAll(r => RegistroItens.Item(r.Resultado) == null);
    }

    private void Montar(Vector2 tamanho)
    {
        janela = TemaUI.CriarJanela(transform, tamanho);
        TemaUI.CriarTitulo(janela, 600f, tamanho.y * 0.5f - 72f).text = "Criar";
        MostrarPagina();
    }

    private void MostrarPagina()
    {
        foreach (GameObject g in linhas) Destroy(g);
        linhas.Clear();
        foreach (Receita r in receitas) { r.Custo = null; r.Nome = null; r.Botao = null; r.Icone = null; }

        int paginas = Mathf.Max(1, Mathf.CeilToInt(receitas.Count / (float)PorPagina));
        pagina = Mathf.Clamp(pagina, 0, paginas - 1);

        for (int i = 0; i < PorPagina; i++)
        {
            int indice = pagina * PorPagina + i;
            if (indice >= receitas.Count) break;
            CriarLinha(receitas[indice], 150f - i * 96f);
        }

        if (paginas > 1)
        {
            TextMeshProUGUI numero = TemaUI.CriarTexto("Pagina", janela, 22, TemaUI.CremeApagado, new Vector2(260f, 34f), new Vector2(0f, -250f));
            numero.text = $"Página {pagina + 1} de {paginas}";
            linhas.Add(numero.gameObject);
            if (pagina > 0) linhas.Add(BotaoPagina("Anterior", -270f, -1));
            if (pagina < paginas - 1) linhas.Add(BotaoPagina("Próxima", 270f, +1));
        }
        Atualizar();
    }

    private GameObject BotaoPagina(string rotulo, float x, int passo)
    {
        BotaoDialogo botao = TemaUI.CriarBotao(rotulo, janela, new Vector2(180f, 52f), new Vector2(x, -250f));
        botao.Rotulo = rotulo;
        botao.GetComponent<Button>().onClick.AddListener(() => { pagina += passo; MostrarPagina(); });
        return botao.gameObject;
    }

    private void CriarLinha(Receita receita, float y)
    {
        ItemData resultado = RegistroItens.Item(receita.Resultado);
        Image faixa = TemaUI.CriarImagem("Receita " + resultado.itemName, janela, ArteCultivo.Branco, Faixa, new Vector2(760f, 84f), false);
        ((RectTransform)faixa.transform).anchoredPosition = new Vector2(0f, y);
        linhas.Add(faixa.gameObject);

        receita.Icone = TemaUI.CriarImagem("Icone", faixa.transform, resultado.icon, Color.white, new Vector2(64f, 64f), false);
        receita.Icone.preserveAspect = true;
        receita.Icone.raycastTarget = false;
        ((RectTransform)receita.Icone.transform).anchoredPosition = new Vector2(-335f, 0f);

        receita.Nome = TemaUI.CriarTexto("Nome", faixa.transform, 26, TemaUI.Creme, new Vector2(440f, 34f), new Vector2(-70f, 17f));
        receita.Nome.alignment = TextAlignmentOptions.Left;
        receita.Nome.fontStyle = FontStyles.Bold;
        receita.Nome.textWrappingMode = TextWrappingModes.NoWrap;
        receita.Nome.overflowMode = TextOverflowModes.Ellipsis;
        receita.Nome.text = resultado.itemName;

        receita.Custo = TemaUI.CriarTexto("Custo", faixa.transform, 19, TemaUI.CremeApagado, new Vector2(440f, 30f), new Vector2(-70f, -18f));
        receita.Custo.alignment = TextAlignmentOptions.Left;
        receita.Custo.textWrappingMode = TextWrappingModes.NoWrap;
        receita.Custo.overflowMode = TextOverflowModes.Ellipsis;

        BotaoDialogo botao = TemaUI.CriarBotao("Criar", faixa.transform, new Vector2(150f, 56f), new Vector2(290f, 0f));
        botao.Rotulo = "Criar";
        receita.Botao = botao.GetComponent<Button>();
        receita.Botao.onClick.AddListener(() => Fazer(receita, resultado));
    }

    public void Atualizar()
    {
        if (mochila == null)
        {
            GameObject jogadora = GameObject.FindGameObjectWithTag("Player");
            if (jogadora != null) mochila = jogadora.GetComponent<InventoryManager>();
        }
        if (mochila == null) return;

        foreach (Receita receita in receitas)
        {
            if (receita.Custo == null) continue;
            bool liberada = Liberada(receita);
            if (!liberada)
            {
                receita.Custo.text = $"Exige o reino {Cultivo.NomesReinos[Mathf.Clamp(receita.Reino, 0, Cultivo.NomesReinos.Length - 1)]}";
                receita.Custo.color = Cinza;
                receita.Nome.color = Cinza;
                receita.Icone.color = new Color(0.4f, 0.4f, 0.4f, 0.8f);
                receita.Botao.interactable = false;
                continue;
            }

            var partes = new List<string>();
            foreach (var (item, quantidade) in receita.Ingredientes)
            {
                ItemData dado = RegistroItens.Item(item);
                string nome = dado != null ? dado.itemName : item;
                partes.Add($"{nome}: {mochila.Contar(dado)}/{quantidade}");
            }
            bool tem = TemIngredientes(receita);
            receita.Custo.text = string.Join("  ·  ", partes);
            receita.Custo.color = tem ? TemaUI.Jade : TemaUI.VermelhoAviso;
            receita.Nome.color = TemaUI.Creme;
            receita.Icone.color = Color.white;
            receita.Botao.interactable = tem;
        }
    }

    private static bool Liberada(Receita receita) => Cultivo.Reino >= receita.Reino;

    private void Fazer(Receita receita, ItemData resultado)
    {
        if (mochila == null || !Liberada(receita) || !TemIngredientes(receita)) return;

        // Ferramenta: a nova fica no espaço da anterior.
        ItemData velha = receita.Substitui != null ? RegistroItens.Item(receita.Substitui) : null;
        InventorySlot espaco = velha != null ? mochila.slots.Find(s => s != null && s.item == velha && s.amount > 0) : null;
        if (espaco == null && !mochila.AddItem(resultado, 1))
        {
            AvisoTela.Mostrar("Mochila cheia", "Abra espaço para o que vai criar.", TemaUI.VermelhoAviso, 2f);
            return;
        }

        foreach (var (item, quantidade) in receita.Ingredientes)
        {
            if (espaco != null && item == receita.Substitui) continue;   // a anterior vira a nova
            mochila.Remover(RegistroItens.Item(item), quantidade);
        }

        if (espaco != null)
        {
            espaco.item = resultado;
            espaco.amount = 1;
            mochila.AvisarMudanca();
        }
        Atualizar();
    }

    private bool TemIngredientes(Receita receita)
    {
        foreach (var (item, quantidade) in receita.Ingredientes)
        {
            ItemData dado = RegistroItens.Item(item);
            if (dado == null || mochila.Contar(dado) < quantidade) return false;
        }
        return true;
    }
}
