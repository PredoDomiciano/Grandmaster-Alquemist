using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Aba "Criar" da mochila: lista de receitas simples (baú e caldeirão).
public class PaginaCriar : MonoBehaviour
{
    private class Receita
    {
        public string Resultado;
        public (string item, string nome, int quantidade)[] Ingredientes;
        public TextMeshProUGUI Custo;
    }

    private static readonly Color Faixa = new Color(0.05f, 0.02f, 0.02f, 0.45f);

    private readonly List<Receita> receitas = new List<Receita>
    {
        new Receita { Resultado = BauCasa.NomeItem, Ingredientes = new[] { ("Wood", "Madeira", 10) } },
        new Receita { Resultado = CaldeiraoCasa.NomeItem, Ingredientes = new[] { ("Stone", "Pedra", 15), ("Wood", "Madeira", 5) } },
    };

    private InventoryManager mochila;

    public static PaginaCriar Criar(Transform pai, Vector2 tamanho)
    {
        var go = new GameObject("Tela Criar", typeof(RectTransform));
        go.transform.SetParent(pai, false);
        ((RectTransform)go.transform).sizeDelta = tamanho;
        PaginaCriar pagina = go.AddComponent<PaginaCriar>();
        pagina.Montar(tamanho);
        return pagina;
    }

    private void Montar(Vector2 tamanho)
    {
        RectTransform janela = TemaUI.CriarJanela(transform, tamanho);
        TemaUI.CriarTitulo(janela, 600f, tamanho.y * 0.5f - 72f).text = "Criar";

        for (int i = 0; i < receitas.Count; i++)
        {
            Receita receita = receitas[i];
            ItemData resultado = RegistroItens.Item(receita.Resultado);
            if (resultado == null) continue;

            Image faixa = TemaUI.CriarImagem("Receita " + resultado.itemName, janela, ArteCultivo.Branco, Faixa, new Vector2(760f, 84f), false);
            ((RectTransform)faixa.transform).anchoredPosition = new Vector2(0f, 150f - i * 96f);

            Image icone = TemaUI.CriarImagem("Icone", faixa.transform, resultado.icon, Color.white, new Vector2(64f, 64f), false);
            icone.preserveAspect = true;
            icone.raycastTarget = false;
            ((RectTransform)icone.transform).anchoredPosition = new Vector2(-335f, 0f);

            TextMeshProUGUI nome = TemaUI.CriarTexto("Nome", faixa.transform, 28, TemaUI.Creme, new Vector2(320f, 36f), new Vector2(-130f, 16f));
            nome.alignment = TextAlignmentOptions.Left;
            nome.fontStyle = FontStyles.Bold;
            nome.text = resultado.itemName;

            receita.Custo = TemaUI.CriarTexto("Custo", faixa.transform, 22, TemaUI.CremeApagado, new Vector2(440f, 30f), new Vector2(-70f, -18f));
            receita.Custo.alignment = TextAlignmentOptions.Left;

            BotaoDialogo botao = TemaUI.CriarBotao("Criar", faixa.transform, new Vector2(170f, 56f), new Vector2(280f, 0f));
            botao.Rotulo = "Criar";
            botao.GetComponent<Button>().onClick.AddListener(() => Fazer(receita, resultado));
        }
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
            var partes = new List<string>();
            foreach (var (item, nome, quantidade) in receita.Ingredientes)
            {
                partes.Add($"{nome}: {mochila.Contar(RegistroItens.Item(item))}/{quantidade}");
            }
            receita.Custo.text = string.Join("  ·  ", partes);
            receita.Custo.color = TemIngredientes(receita) ? TemaUI.Jade : TemaUI.VermelhoAviso;
        }
    }

    private void Fazer(Receita receita, ItemData resultado)
    {
        if (mochila == null || !TemIngredientes(receita)) return;
        if (!mochila.AddItem(resultado, 1)) return;

        foreach (var (item, _, quantidade) in receita.Ingredientes) mochila.Remover(RegistroItens.Item(item), quantidade);
        Atualizar();
    }

    private bool TemIngredientes(Receita receita)
    {
        foreach (var (item, _, quantidade) in receita.Ingredientes)
        {
            if (mochila.Contar(RegistroItens.Item(item)) < quantidade) return false;
        }
        return true;
    }
}
