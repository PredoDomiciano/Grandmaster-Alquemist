using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Tela de Opções do menu novo (a mesma no menu principal e na pausa), montada como nas prévias
// Docs/Menu/previas/2_opcoes_audio.png e 3_opcoes_video.png: painel de madeira, placa "Opções",
// 4 abas (Áudio, Vídeo, Controles, Idioma), quadro com as linhas e os botões Padrão e Voltar.
// Os valores vêm de e vão para as ConfiguracoesJogo (PlayerPrefs) e o Idioma.
public class TelaOpcoesNova : MonoBehaviour
{
    private static readonly string[] NomesAbas = { "Áudio", "Vídeo", "Controles", "Idioma" };

    private Action aoVoltar;
    private RectTransform tela;
    private readonly Button[] abas = new Button[4];
    private readonly TextMeshProUGUI[] textosAbas = new TextMeshProUGUI[4];
    private readonly RectTransform[] conteudos = new RectTransform[4];
    private Image faixaAtiva;
    private int abaAtual;

    private Slider geral, musica, ambiente;
    private Toggle mudo, cheia, vsync;
    private ListaMenu resolucao, qualidade, idioma;
    private List<Vector2Int> resolucoes;

    public Button BotaoVoltar { get; private set; }

    // Monta dentro de "grupo" (do tamanho da tela). Chamar com o grupo ligado.
    public static TelaOpcoesNova Criar(RectTransform grupo, RectTransform tela, Action aoVoltar)
    {
        var t = grupo.gameObject.AddComponent<TelaOpcoesNova>();
        t.aoVoltar = aoVoltar;
        t.tela = tela;
        t.Montar(grupo);
        return t;
    }

    private void Montar(RectTransform g)
    {
        ArteMenu.Imagem("Painel", g, "PainelOpcoes", 56f, 26f);
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            Image img = ArteMenu.Imagem("Aba " + NomesAbas[i], g, "AbaInativa", 78f + i * 82f, 55f);
            img.raycastTarget = true;
            Button b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = img;
            b.onClick.AddListener(() => MostrarAba(k));
            img.gameObject.AddComponent<FocoAoPassar>();
            abas[i] = b;
            textosAbas[i] = ArteMenu.Texto("Texto", img.transform, NomesAbas[i], 0f, 0f, 78f, 14f, 30f, ArteMenu.AbaApagada);
        }
        ArteMenu.Imagem("Quadro", g, "Quadro", 78f, 69f);
        faixaAtiva = ArteMenu.Bloco("Faixa da aba", g, ArteMenu.LACA[2], 80f, 69f, 74f, 2f);
        ArteMenu.Imagem("Placa", g, "PlacaOpcoes", 178f, 12f);
        ArteMenu.Texto("Titulo", g, "Opções", 178f, 12f, 124f, 24f, 46f, ArteMenu.OuroTexto, TextAlignmentOptions.Center, true, ArteMenu.ContornoTitulo);
        ArteMenu.Botao("Padrao", g, "Padrão", 250f, 222f, 70, Padrao);
        BotaoVoltar = ArteMenu.Botao("Voltar", g, "Voltar", 330f, 222f, 70, () => aoVoltar?.Invoke());

        for (int i = 0; i < 4; i++) conteudos[i] = ArteMenu.Grupo("Aba " + NomesAbas[i], g);

        // Áudio
        Transform a = conteudos[0];
        geral = ArteMenu.Barra(a, "Volume geral", 86f, ConfiguracoesJogo.VolumeGeral, v => ConfiguracoesJogo.VolumeGeral = v);
        musica = ArteMenu.Barra(a, "Música", 112f, ConfiguracoesJogo.VolumeMusica, v => ConfiguracoesJogo.VolumeMusica = v);
        ambiente = ArteMenu.Barra(a, "Ambiente", 138f, ConfiguracoesJogo.VolumeAmbiente, v => ConfiguracoesJogo.VolumeAmbiente = v);
        mudo = ArteMenu.Caixa(a, "Sem som com a janela minimizada", 170f, ConfiguracoesJogo.MudoMinimizado, v => ConfiguracoesJogo.MudoMinimizado = v);

        // Vídeo (a lista aberta vai para cima de tudo, na própria tela)
        Transform v2 = conteudos[1];
        vsync = ArteMenu.Caixa(v2, "Sincronia vertical (VSync)", 156f, ConfiguracoesJogo.VSync, v => ConfiguracoesJogo.VSync = v);
        List<string> qualidades = QualitySettings.names.Select(ConfiguracoesJogo.NomeQualidade).ToList();
        qualidade = ArteMenu.Lista(v2, tela, "Qualidade", 132f, qualidades, ConfiguracoesJogo.Qualidade, i => ConfiguracoesJogo.Qualidade = i);
        resolucoes = ConfiguracoesJogo.Resolucoes();
        resolucao = ArteMenu.Lista(v2, tela, "Resolução", 108f, resolucoes.Select(r => r.x + " x " + r.y).ToList(),
            Mathf.Max(0, resolucoes.IndexOf(ConfiguracoesJogo.ResolucaoAtual())), i => ConfiguracoesJogo.DefinirResolucao(resolucoes[i]));
        cheia = ArteMenu.Caixa(v2, "Tela cheia", 84f, ConfiguracoesJogo.TelaCheia, v => ConfiguracoesJogo.TelaCheia = v);

        // Controles: as mesmas duas colunas da tela antiga (só o essencial)
        Transform c = conteudos[2];
        foreach (var (texto, x) in new[] { (OpcoesMenu.ColunaEsquerda, 90f), (OpcoesMenu.ColunaDireita, 248f) })
        {
            TextMeshProUGUI t = ArteMenu.Texto("Coluna", c, texto, x, 78f, 150f, 124f, 26f, ArteMenu.CremeTexto, TextAlignmentOptions.TopLeft);
            t.enableAutoSizing = false;
            t.fontSize = 26f;
            t.lineSpacing = 18f;
            t.characterSpacing = 1f;
        }

        // Idioma (os nomes ficam sempre na própria língua)
        idioma = ArteMenu.Lista(conteudos[3], tela, "Idioma", 84f, new List<string> { "Português (BR)", "English" }, Idioma.EmIngles ? 1 : 0,
            i => Idioma.Atual = i == 1 ? Idioma.Ingles : Idioma.Portugues);

        MostrarAba(0);
    }

    public void MostrarAba(int i)
    {
        if (ListaMenu.Aberta != null) ListaMenu.Aberta.Fechar();
        abaAtual = i;
        for (int k = 0; k < 4; k++)
        {
            bool ativa = k == i;
            Image img = (Image)abas[k].targetGraphic;
            img.sprite = ArteMenu.S(ativa ? "AbaAtiva" : "AbaInativa");
            ArteMenu.Por(img.rectTransform, 78f + k * 82f, ativa ? 52f : 55f, 78f, ativa ? 18f : 15f);
            ArteMenu.Por(textosAbas[k].rectTransform, 0f, 1f, 78f, ativa ? 16f : 14f);
            conteudos[k].gameObject.SetActive(ativa);
        }
        ArteMenu.Por(faixaAtiva.rectTransform, 80f + i * 82f, 69f, 74f, 2f);
    }

    // Ao abrir: foco na aba que está aberta.
    public void Focar()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(abas[abaAtual].gameObject);
    }

    // Esc: fecha a lista aberta; senão volta (pausa ou menu principal). Devolve true se usou o Esc.
    public bool Voltar()
    {
        if (ListaMenu.Aberta != null) { ListaMenu.Aberta.Fechar(); return true; }
        aoVoltar?.Invoke();
        return true;
    }

    private void Update()
    {
        GameObject atual = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        for (int k = 0; k < 4; k++)
            textosAbas[k].color = k == abaAtual || atual == abas[k].gameObject ? ArteMenu.OuroTexto : ArteMenu.AbaApagada;
    }

    // Botão Padrão: volumes, som minimizado, tela cheia e VSync voltam ao começo (resolução, qualidade e idioma ficam).
    private void Padrao()
    {
        geral.value = ConfiguracoesJogo.PadraoGeral;
        musica.value = ConfiguracoesJogo.PadraoMusica;
        ambiente.value = ConfiguracoesJogo.PadraoAmbiente;
        mudo.isOn = true;
        cheia.isOn = true;
        vsync.isOn = true;
    }
}
