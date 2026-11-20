using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Janela do mestre de uma escola, aberta quando a conversa com ele termina:
//  - sem escola: o que a escola é, as 5 técnicas e o botão Entrar (para
//    sempre, com uma segunda confirmação; exige já cultivar o Qi);
//  - de outra escola: o mestre recusa;
//  - da escola dele: as 5 técnicas para comprar com Pedras Espirituais
//    (cada uma exige um reino).
// Pausa o jogo enquanto está aberta. Fecha com E, Esc ou o botão Fechar.
public class JanelaEscola : MonoBehaviour
{
    private static JanelaEscola aberta;

    private EscolaMarcial escola;
    private string mestre;
    private RectTransform janela;
    private readonly List<GameObject> conteudo = new List<GameObject>();
    private int quadroAbriu;
    private bool confirmando;

    public static bool Aberta => aberta != null;

    public static void Abrir(EscolaMarcial escola, string nomeMestre)
    {
        if (aberta != null || escola == EscolaMarcial.Nenhuma) return;
        // 1ª vez num mestre (ainda sem escola): o tutorial explica as 3 escolas antes.
        if (!Escolas.TemEscola && Tutorial.Antes("escolas", () => Abrir(escola, nomeMestre))) return;
        InventoryInputController.FecharSeAberta();
        Canvas canvas = TemaUI.CriarCanvas("Janela da Escola", 470);
        aberta = canvas.gameObject.AddComponent<JanelaEscola>();
        aberta.escola = escola;
        aberta.mestre = nomeMestre;
        aberta.quadroAbriu = Time.frameCount;
        aberta.Montar(canvas.transform);
        Time.timeScale = 0f;
    }

    public static void Fechar()
    {
        if (aberta == null) return;
        Destroy(aberta.gameObject);
        aberta = null;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && Time.frameCount > quadroAbriu + 1) Fechar();
    }

    private void OnDestroy()
    {
        if (aberta == this) { aberta = null; Time.timeScale = 1f; }
    }

    // ------------------------------------------------------------------

    private void Montar(Transform raiz)
    {
        Image fundo = TemaUI.CriarImagem("Escurecer", raiz, null, new Color(0f, 0f, 0f, 0.55f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)fundo.transform);

        var tamanho = new Vector2(1120f, 880f);
        janela = TemaUI.CriarJanela(raiz, tamanho);
        TemaUI.CaberNumaLinha(TemaUI.CriarTitulo(janela, 900f, tamanho.y * 0.5f - 72f), 30f).text = Escolas.Nome(escola);

        BotaoDialogo fechar = TemaUI.CriarBotao("Fechar", janela, new Vector2(240f, 60f), new Vector2(0f, -tamanho.y * 0.5f + 64f));
        fechar.Rotulo = "Fechar";
        fechar.GetComponent<Button>().onClick.AddListener(Fechar);

        Mostrar();
    }

    private void Mostrar()
    {
        foreach (GameObject g in conteudo) Destroy(g);
        conteudo.Clear();

        if (Escolas.Atual == escola) MostrarTecnicas();
        else if (Escolas.TemEscola) MostrarRecusa();
        else if (confirmando) MostrarConfirmacao();
        else MostrarConvite();
    }

    // --- Sem escola: convite ------------------------------------------

    private void MostrarConvite()
    {
        Texto("Mestre", 28, TemaUI.CremeApagado, new Vector2(960f, 40f), new Vector2(0f, 300f), mestre);
        Texto("Resumo", 28, TemaUI.Creme, new Vector2(960f, 90f), new Vector2(0f, 240f), Escolas.Resumo(escola));

        TecnicaInfo[] lista = Escolas.Tecnicas(escola);
        for (int i = 0; i < lista.Length; i++)
        {
            TecnicaInfo t = lista[i];
            float y = 150f - i * 62f;
            Tecla(t.Tecla, new Vector2(-430f, y), 48f);
            TextMeshProUGUI nome = Texto("Nome " + i, 28, TemaUI.Ouro, new Vector2(560f, 40f), new Vector2(-110f, y), t.Nome);
            nome.alignment = TextAlignmentOptions.MidlineLeft;
            TemaUI.CaberNumaLinha(nome, 20f);
            TextMeshProUGUI reino = Texto("Reino " + i, 24, TemaUI.CremeApagado, new Vector2(280f, 40f), new Vector2(330f, y), $"reino {t.Reino} · {t.Preco} pedras");
            reino.alignment = TextAlignmentOptions.MidlineRight;
        }

        bool pode = Cultivo.Cultivador;
        Texto("Aviso", 26, pode ? TemaUI.CremeApagado : TemaUI.VermelhoAviso, new Vector2(960f, 70f), new Vector2(0f, -200f),
            pode ? "Entrar numa escola é para sempre: depois não dá para trocar." : "Antes, aprenda a cultivar o Qi (os tomos caem na mina).");

        if (pode)
        {
            BotaoDialogo entrar = TemaUI.CriarBotao("Entrar", janela, new Vector2(420f, 66f), new Vector2(0f, -282f));
            entrar.Rotulo = "Entrar na escola";
            entrar.GetComponent<Button>().onClick.AddListener(() => { confirmando = true; Mostrar(); });
            conteudo.Add(entrar.gameObject);
        }
    }

    private void MostrarConfirmacao()
    {
        Texto("Pergunta", 40, TemaUI.Ouro, new Vector2(960f, 60f), new Vector2(0f, 160f), "Tem certeza?");
        Texto("Explica", 30, TemaUI.Creme, new Vector2(900f, 160f), new Vector2(0f, 40f),
            $"Você vai seguir a {Escolas.Nome(escola)} para sempre. As outras duas escolas não vão mais te ensinar.");

        BotaoDialogo sim = TemaUI.CriarBotao("Sim", janela, new Vector2(320f, 66f), new Vector2(-180f, -150f));
        sim.Rotulo = "Sim, entrar";
        sim.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (Escolas.Entrar(escola))
            {
                ArmasEscola.Entregar(escola);
                string arma = escola == EscolaMarcial.Corpo ? "Ganhou as Faixas de Punho."
                    : escola == EscolaMarcial.Elementos ? "Ganhou o Cajado dos Cinco Elementos." : "A espada de sempre basta.";
                AvisoTela.Mostrar(Escolas.Nome(escola), Genero.G("Agora você é discípula. ", "Agora você é discípulo. ") + arma, TemaUI.Ouro, 3.2f);
            }
            confirmando = false;
            Mostrar();
        });
        conteudo.Add(sim.gameObject);

        BotaoDialogo nao = TemaUI.CriarBotao("Voltar", janela, new Vector2(320f, 66f), new Vector2(180f, -150f));
        nao.Rotulo = "Voltar";
        nao.GetComponent<Button>().onClick.AddListener(() => { confirmando = false; Mostrar(); });
        conteudo.Add(nao.gameObject);
    }

    // --- De outra escola ----------------------------------------------

    private void MostrarRecusa()
    {
        Texto("Mestre", 28, TemaUI.CremeApagado, new Vector2(960f, 40f), new Vector2(0f, 220f), mestre);
        Texto("Recusa", 32, TemaUI.Creme, new Vector2(900f, 200f), new Vector2(0f, 60f),
            $"Você já segue a {Escolas.Nome(Escolas.Atual)}. Um discípulo não serve a dois mestres.");
    }

    // --- Da escola: comprar técnicas ----------------------------------

    private void MostrarTecnicas()
    {
        Texto("Pedras", 28, TemaUI.Ouro, new Vector2(960f, 40f), new Vector2(0f, 300f),
            $"Pedras Espirituais: {Dinheiro.Pedras}     ·     {Cultivo.NomeReino}");

        TecnicaInfo[] lista = Escolas.Tecnicas(escola);
        string gasto = Escolas.GastaEstamina ? "estamina" : "Qi";
        for (int i = 0; i < lista.Length; i++)
        {
            TecnicaInfo t = lista[i];
            float y = 220f - i * 112f;
            int indice = i;

            Image faixa = TemaUI.CriarImagem("Faixa " + i, janela, null, new Color(0.05f, 0.02f, 0.02f, 0.4f), new Vector2(1000f, 100f), false);
            ((RectTransform)faixa.transform).anchoredPosition = new Vector2(0f, y);
            conteudo.Add(faixa.gameObject);

            Tecla(t.Tecla, new Vector2(-446f, y), 64f);
            TextMeshProUGUI nome = Texto("Nome " + i, 28, TemaUI.Ouro, new Vector2(560f, 36f), new Vector2(-110f, y + 28f), t.Nome);
            nome.alignment = TextAlignmentOptions.MidlineLeft;
            nome.fontStyle = FontStyles.Bold;
            TemaUI.CaberNumaLinha(nome, 20f);
            TextMeshProUGUI desc = Texto("Desc " + i, 20, TemaUI.Creme, new Vector2(560f, 40f), new Vector2(-110f, y - 6f), t.Descricao);
            desc.alignment = TextAlignmentOptions.TopLeft;
            desc.enableAutoSizing = true;
            desc.fontSizeMin = 15f;
            desc.fontSizeMax = 20f;
            TextMeshProUGUI dados = Texto("Dados " + i, 19, TemaUI.CremeApagado, new Vector2(560f, 26f), new Vector2(-110f, y - 38f),
                $"{t.Custo} de {gasto}{(escola == EscolaMarcial.Espada && i == 0 ? "/s" : "")} · recarga {t.Recarga:0.#} s · dano {t.Dano}");
            dados.alignment = TextAlignmentOptions.MidlineLeft;
            TemaUI.CaberNumaLinha(dados, 14f);

            string impedimento = Escolas.Impedimento(i);
            if (impedimento == "" || impedimento == "Pedras insuficientes")
            {
                BotaoDialogo comprar = TemaUI.CriarBotao("Comprar " + i, janela, new Vector2(270f, 62f), new Vector2(345f, y));
                comprar.Rotulo = $"Aprender · {t.Preco}";
                comprar.GetComponent<Button>().onClick.AddListener(() =>
                {
                    if (Escolas.Comprar(indice))
                        AvisoTela.Mostrar("Técnica aprendida", $"{t.Nome} — tecla {t.Tecla}.", TemaUI.Ouro, 2.6f);
                    else
                        AvisoTela.Mostrar("Ainda não", Escolas.Impedimento(indice), TemaUI.VermelhoAviso, 2f);
                    Mostrar();
                });
                conteudo.Add(comprar.gameObject);
                if (impedimento != "")
                {
                    TextMeshProUGUI falta = Texto("Falta " + i, 18, TemaUI.VermelhoAviso, new Vector2(270f, 24f), new Vector2(345f, y - 42f), impedimento);
                    TemaUI.CaberNumaLinha(falta, 14f);
                }
            }
            else
            {
                Color cor = impedimento == "Aprendida" ? TemaUI.Jade : TemaUI.CremeApagado;
                Texto("Estado " + i, 26, cor, new Vector2(270f, 40f), new Vector2(345f, y), impedimento).fontStyle = FontStyles.Bold;
                if (impedimento != "Aprendida")
                    Texto("Preco " + i, 20, TemaUI.CremeApagado, new Vector2(270f, 28f), new Vector2(345f, y - 32f), $"{t.Preco} pedras");
            }
        }
    }

    // ------------------------------------------------------------------

    private TextMeshProUGUI Texto(string nome, float tamanho, Color cor, Vector2 caixa, Vector2 pos, string texto)
    {
        TextMeshProUGUI t = TemaUI.CriarTexto(nome, janela, tamanho, cor, caixa, pos);
        t.text = texto;
        conteudo.Add(t.gameObject);
        return t;
    }

    // Quadradinho com a letra da tecla (como na barra de técnicas).
    private void Tecla(string letra, Vector2 pos, float lado)
    {
        Image caixa = TemaUI.CriarImagem("Tecla " + letra, janela, TemaUI.PlacaPequena, Color.white, new Vector2(lado, lado), true);
        ((RectTransform)caixa.transform).anchoredPosition = pos;
        conteudo.Add(caixa.gameObject);
        TextMeshProUGUI t = TemaUI.CriarTexto("Letra", caixa.transform, lado * 0.55f, TemaUI.Ouro, new Vector2(lado, lado), Vector2.zero);
        t.text = letra;
        t.fontStyle = FontStyles.Bold;
    }
}
