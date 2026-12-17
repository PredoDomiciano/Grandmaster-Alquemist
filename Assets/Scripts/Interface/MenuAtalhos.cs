using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu de atalhos de teste e apresentação: F10 abre e fecha (Esc também
// fecha). Junta num lugar só o que antes ficava espalhado em várias teclas:
//  - Qi x100 (liga/desliga), derrubar o Tomo de Cultivo, kit de alquimia,
//    kit de rompimento e ir à barreira do reino (AtalhoRompimento);
//  - Reinos: kit fazenda, kit ferramentas e a sala de obsidiana (AtalhoReinos);
//  - dentro da masmorra: descer, ir ao próximo andar de guardião, sair;
//  - TPs: lista de lugares para teleportar (fazenda, vila, loja, floresta,
//    escola, pedreira, portal e andares da masmorra).
// Pausa o jogo enquanto aberto.
// Só funciona no Editor, num build de desenvolvimento ou no modo desenvolvedor
// do .exe (ver Liberado): no jogo para os jogadores ele não abre, senão daria
// Qi, reino e teleporte de graça.
public class MenuAtalhos : MonoBehaviour
{
    // Nome do arquivo que liga o modo desenvolvedor no .exe: basta criar um
    // arquivo com esse nome (pode ser vazio) na mesma pasta do .exe.
    public const string ArquivoModoDev = "modo_dev.txt";

    private static bool? liberado;

    // O F10 está liberado? Editor, build de desenvolvimento, o .exe aberto
    // com "-dev" (atalho do Windows) ou com o arquivo modo_dev.txt ao lado.
    public static bool Liberado
    {
        get
        {
            if (liberado == null) liberado = CalcularLiberado();
            return liberado.Value;
        }
    }

    private static bool CalcularLiberado()
    {
        if (Application.isEditor || Debug.isDebugBuild) return true;
        foreach (string arg in Environment.GetCommandLineArgs())
        {
            if (string.Equals(arg, "-dev", StringComparison.OrdinalIgnoreCase)) return true;
        }
        try
        {
            // No .exe, dataPath é a pasta "<jogo>_Data"; o arquivo fica ao lado do .exe.
            string pastaDoJogo = System.IO.Path.GetDirectoryName(Application.dataPath);
            return pastaDoJogo != null && System.IO.File.Exists(System.IO.Path.Combine(pastaDoJogo, ArquivoModoDev));
        }
        catch (Exception)
        {
            return false;
        }
    }

    private const string CenaMenu = "MainMenu";
    private const string CenaMasmorra = "Masmorra";
    private static readonly Vector2 TamanhoBotao = new Vector2(470f, 78f);

    private static MenuAtalhos aberto;

    private RectTransform janela;
    private readonly List<GameObject> conteudo = new List<GameObject>();

    public static bool Aberto => aberto != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        if (!Liberado) return;   // jogo dos jogadores: nem cria quem ouve o F10
        var go = new GameObject("~Menu de Atalhos (F10)");
        go.AddComponent<Vigia>();
        DontDestroyOnLoad(go);
    }

    // Fica ouvindo o F10 em todas as cenas.
    private class Vigia : MonoBehaviour
    {
        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.f10Key.wasPressedThisFrame) return;
            if (Aberto) Fechar();
            else Abrir();
        }
    }

    public static void Abrir()
    {
        if (!Liberado || aberto != null || TransicaoTela.EmAndamento) return;
        if (SceneManager.GetActiveScene().name == CenaMenu) return;
        if (GameObject.FindGameObjectWithTag("Player") == null) return;
        // Outras janelas que pausam o jogo vêm primeiro.
        if (JanelaCaldeirao.Aberta || JanelaRompimento.Aberta || JanelaEscola.Aberta || MinigameAlquimia.Aberto || BauUI.Aberto) return;
        if (MinigameRompimento.Aberto || MinigameCultivo.Aberto || MinigamePesca.Aberto) return;
        if (InventoryInputController.Aberta || PauseMenuController.Aberto || Tutorial.Aberto) return;

        Canvas canvas = TemaUI.CriarCanvas("Menu de Atalhos", 480);
        aberto = canvas.gameObject.AddComponent<MenuAtalhos>();
        aberto.Montar(canvas.transform);
        aberto.PaginaPrincipal();
        Time.timeScale = 0f;
    }

    public static void Fechar()
    {
        if (aberto == null) return;
        Destroy(aberto.gameObject);
        aberto = null;
        Time.timeScale = 1f;
    }

    private void Montar(Transform raiz)
    {
        Image fundo = TemaUI.CriarImagem("Escurecer", raiz, null, new Color(0f, 0f, 0f, 0.5f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)fundo.transform);
        janela = TemaUI.CriarJanela(raiz, new Vector2(1120f, 860f));
    }

    // ------------------------------------------------------------------
    // Páginas
    // ------------------------------------------------------------------

    private void PaginaPrincipal()
    {
        Limpar("Atalhos", "F10 abre e fecha este menu");
        var botoes = new List<(string, Action)>
        {
            (Cultivo.MultiplicadorTeste > 1f ? "Qi x100: ligado" : "Qi x100: desligado", () => { Cultivo.AlternarModoTeste(); PaginaPrincipal(); }),
            ("Derrubar tomo de cultivo", () => { Fechar(); AtalhoTomoApresentacao.Derrubar(); }),
            ("Kit de alquimia", () => { Fechar(); AtalhoAlquimia.EntregarKit(); }),
            ("Kit de rompimento", () => { Fechar(); AtalhoRompimento.EntregarKit(); }),
            ("Vara de pesca", () => { Fechar(); EntregarVara(); }),
            ("Sementes", () => { Fechar(); EntregarSementes(); }),
            ("Escolas (técnicas)", PaginaEscolas),
            ("Reinos (kits e obsidiana)", PaginaReinos),
            ("TPs (teleportes)", PaginaTps),
            ("Tutoriais", PaginaTutoriais),
            (Clima.ChoveHoje ? "Clima: chuva hoje" : "Clima: sol hoje", () => { Clima.Forcar(!Clima.ChoveHoje); PaginaPrincipal(); }),
        };

        GerenciadorMasmorra masmorra = FindAnyObjectByType<GerenciadorMasmorra>();
        if (masmorra != null)
        {
            botoes.Add(("Descer um andar", () => { Fechar(); masmorra.Descer(); }));
            botoes.Add(("Próximo guardião", () => { Fechar(); masmorra.IrProximoDesafio(); }));
            botoes.Add(("Sair da masmorra", () => { Fechar(); masmorra.Sair(); }));
        }
        Grade(botoes);
        Botao("Fechar", new Vector2(0f, -385f), Fechar);
    }

    // Caixas de tutorial (Interface/Tutorial): ligar/desligar e ver tudo de novo.
    private void PaginaTutoriais()
    {
        Limpar("Tutoriais", "Cada lição aparece uma vez, quando fica útil");
        Grade(new List<(string, Action)>
        {
            (Tutorial.Ligado ? "Tutoriais: ligados" : "Tutoriais: desligados", () => { Tutorial.Ligado = !Tutorial.Ligado; PaginaTutoriais(); }),
            ("Rever todas as lições", () => { Tutorial.Zerar(); Tutorial.Ligado = true; Fechar(); }),
        });
        Botao("Voltar", new Vector2(0f, -340f), PaginaPrincipal);
    }

    // O que cada reino libera (AtalhoReinos).
    private void PaginaReinos()
    {
        Limpar("Reinos", "Testes do que cada reino libera");
        Grade(new List<(string, Action)>
        {
            ("Kit fazenda (adubo, sementes)", () => { Fechar(); AtalhoReinos.EntregarKitFazenda(); }),
            ("Kit ferramentas (níveis 1-5)", () => { Fechar(); AtalhoReinos.EntregarKitFerramentas(); }),
            ("Sala de obsidiana (41)", () => { Fechar(); AtalhoReinos.IrSalaObsidiana(CenaMasmorra); }),
            ("Subir 1 reino (teste)", () => { AtalhoReinos.SubirReino(); PaginaReinos(); }),
            ("Ir à barreira do reino", () => { Fechar(); AtalhoRompimento.IrABarreira(); }),
        });
        Botao("Voltar", new Vector2(0f, -340f), PaginaPrincipal);
    }

    // As 3 escolas (Escolas/): entrar à força, aprender tudo, pedras e TPs dos mestres.
    private void PaginaEscolas()
    {
        string agora = Escolas.TemEscola ? Escolas.Nome(Escolas.Atual) : "sem escola";
        Limpar("Escolas", $"Agora: {agora} · técnicas Z X C V B");
        Grade(new List<(string, Action)>
        {
            ("Entrar: Corpo", () => EntrarEscola(EscolaMarcial.Corpo)),
            ("Entrar: Espada", () => EntrarEscola(EscolaMarcial.Espada)),
            ("Entrar: Cinco Elementos", () => EntrarEscola(EscolaMarcial.Elementos)),
            ("Aprender as 5 técnicas", () => { Escolas.AprenderTodas(); TecnicasJogador.Instancia?.ZerarRecargas(); PaginaEscolas(); }),
            ("+5000 Pedras Espirituais", () => { Dinheiro.Adicionar(5000); PaginaEscolas(); }),
            ("Sair da escola (teste)", () => { Escolas.Sair(); PaginaEscolas(); }),
            ("TP: Tie Shan (Corpo)", () => TeleportarPara("MontanhaFerro", BancoNpcs.MestreCorpo.PontoTrabalho + new Vector2(0f, -1.3f))),
            ("TP: Lan Yue (Elementos)", () => TeleportarPara("LagoLuaAzul", BancoNpcs.MestreElementos.PontoTrabalho + new Vector2(0f, -1.3f))),
            ("TP: Yun Feng (Espada)", () => TeleportarPara("Floresta", BancoNpcs.MestreEspada.PontoTrabalho + new Vector2(0f, -1.3f))),
        });
        Botao("Voltar", new Vector2(0f, -340f), PaginaPrincipal);
    }

    private void EntrarEscola(EscolaMarcial e)
    {
        if (!Cultivo.Cultivador) Cultivo.AprenderCultivo();   // técnicas pedem o reino 1
        Escolas.Entrar(e, true);
        ArmasEscola.Entregar(e);
        PaginaEscolas();
    }

    private static void TeleportarPara(string cena, Vector2 pivo)
    {
        Fechar();
        ChegadaEntreCenas.AnotarPosicao(pivo);
        TransicaoTela.TrocarCena(cena);
    }

    private void PaginaTps()
    {
        Limpar("TPs", "Escolha para onde ir");
        var botoes = new List<(string, Action)>
        {
            ("Fazenda (casa)", () => Teleportar("MainFarm", null, null)),
            ("Vila (praça)", () => Teleportar("MainVillage", null, "Poco_Chines")),
            ("Loja do Wang Fu", () => Teleportar("MainVillage", null, "Loja_Wang_Fu")),
            ("Floresta (entrada)", () => Teleportar("Floresta", "MainVillage", null)),
            ("Dojo da Espada", () => Teleportar("Floresta", null, "Dojo_Espada|Escola_Marcial|Escola")),
            ("Montanha de Ferro", () => Teleportar("MontanhaFerro", "MainVillage", null)),
            ("Lago da Lua Azul", () => Teleportar("LagoLuaAzul", "MainVillage", null)),
            ("Pedreira (entrada)", () => Teleportar("Mines", "MainVillage", null)),
            ("Portal da masmorra", () => Teleportar("Mines", CenaMasmorra, null)),
            ("Masmorra: andar 1", () => { Fechar(); GerenciadorMasmorra.EntrarNoAndar(CenaMasmorra, 1); }),
            ("Sala de obsidiana (41)", () => { Fechar(); AtalhoReinos.IrSalaObsidiana(CenaMasmorra); }),
        };
        int checkpoint = PersistenciaMasmorra.UltimoCheckpoint;
        if (checkpoint > 1)
        {
            botoes.Add(($"Masmorra: andar {checkpoint}", () => { Fechar(); GerenciadorMasmorra.EntrarNoAndar(CenaMasmorra, checkpoint); }));
        }
        Grade(botoes);
        Botao("Voltar", new Vector2(0f, -340f), PaginaPrincipal);
    }

    // Troca de cena com fade. "origem" faz aparecer na saída que leva até
    // ela; "alvo" faz aparecer na frente do objeto com esse nome.
    private static void Teleportar(string cena, string origem, string alvo)
    {
        Fechar();
        if (!string.IsNullOrEmpty(origem)) ChegadaEntreCenas.AnotarOrigem(origem);
        if (!string.IsNullOrEmpty(alvo)) ChegadaEntreCenas.AnotarAlvo(alvo);
        TransicaoTela.TrocarCena(cena);
    }

    // As sementes não vêm mais no começo do jogo: pegam-se aqui.
    private static void EntregarSementes()
    {
        InventoryManager mochila = FindAnyObjectByType<InventoryManager>();
        if (mochila == null) return;
        mochila.DarSementesIniciais();
        AvisoTela.Mostrar("Sementes", "15 de Ginseng e 5 de cada semente espiritual.", TemaUI.Jade, 2.4f);
    }

    // Jogos salvos antes da pesca não têm a vara (ela vem no kit de novo jogo).
    private static void EntregarVara()
    {
        InventoryManager mochila = FindAnyObjectByType<InventoryManager>();
        ItemFerramenta vara = Resources.Load<ItemFerramenta>("Ferramentas/VaraPesca");
        if (mochila == null || vara == null)
        {
            AvisoTela.Mostrar("Vara de pesca", "Rode o menu Ferramentas/Itens/Criar Vara e Peixes.", TemaUI.VermelhoAviso, 2.4f);
            return;
        }
        if (mochila.Contar(vara) > 0) { AvisoTela.Mostrar("Vara de pesca", "Você já tem uma vara.", TemaUI.CremeApagado, 2f); return; }
        mochila.AddItem(vara, 1);
        AvisoTela.Mostrar("Vara de pesca", "Fique de frente para a água e clique.", TemaUI.Jade, 2.4f);
    }

    // ------------------------------------------------------------------
    // Montagem
    // ------------------------------------------------------------------

    private void Limpar(string titulo, string subtitulo)
    {
        foreach (GameObject go in conteudo) Destroy(go);
        conteudo.Clear();

        TextMeshProUGUI t = TemaUI.CriarTitulo(janela, 800f, 350f);
        t.text = titulo;
        conteudo.Add(t.gameObject);
        conteudo.Add(janela.Find("Divisor").gameObject);
        janela.Find("Divisor").name = "Divisor (usado)";

        TextMeshProUGUI sub = TemaUI.CriarTexto("Subtitulo", janela, 24, TemaUI.CremeApagado, new Vector2(800f, 36f), new Vector2(0f, 262f));
        sub.text = subtitulo;
        conteudo.Add(sub.gameObject);
    }

    // Botões em duas colunas, de cima para baixo.
    private void Grade(List<(string rotulo, Action acao)> botoes)
    {
        // Com mais de 6 linhas (página principal na masmorra), aperta o espaço entre elas.
        int linhas = (botoes.Count + 1) / 2;
        float passo = linhas > 5 ? 80f : 100f;
        for (int i = 0; i < botoes.Count; i++)
        {
            float x = i % 2 == 0 ? -250f : 250f;
            float y = 180f - (i / 2) * passo;
            Botao(botoes[i].rotulo, new Vector2(x, y), botoes[i].acao);
        }
    }

    private void Botao(string rotulo, Vector2 posicao, Action acao)
    {
        BotaoDialogo botao = TemaUI.CriarBotao("Botao " + rotulo, janela, TamanhoBotao, posicao);
        botao.Rotulo = rotulo;
        botao.GetComponent<Button>().onClick.AddListener(() => acao());
        conteudo.Add(botao.gameObject);
    }
}
