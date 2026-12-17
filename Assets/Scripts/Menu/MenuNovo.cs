using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu principal novo (pixel art de Docs/Menu, aprovado por Diogo e Pedro em 17/12), montado por código
// ao carregar a cena MainMenu, sem mexer na cena nem nos prefabs: o menu antigo (prefab Canvas) é só
// desligado. Telas, como nas prévias de Docs/Menu/previas:
//  - inicial: fundo das ilhas, placa do título com o caldeirão, painel com Continuar (se houver save),
//    Novo Jogo, Opções, Créditos e Sair, versão e as dicas de tecla (E confirma, Esc volta);
//  - Opções (TelaOpcoesNova), Créditos (lidos do menu antigo) e a confirmação de "Começar um novo jogo?".
// A pausa nova fica em PausaNova (mais abaixo). Sem as peças em Resources/MenuNovo, fica o menu antigo.
public class MenuNovo : MonoBehaviour
{
    private RectTransform tela;
    private RectTransform principal, opcoes, creditos, confirmar;
    private Image veu, veuDialogo;
    private CanvasGroup grupoInicial;
    private TelaOpcoesNova telaOpcoes;
    private GameObject primeiroBotao, botaoVoltarCreditos, botaoCancelar;
    private string cenaJogo;

    // A confirmação de apagar o save está aberta? (usado pelo teste de Novo Jogo)
    public static bool ConfirmacaoAberta { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        Montar(SceneManager.GetActiveScene());
        SceneManager.sceneLoaded += (cena, modo) => Montar(cena);
    }

    private static void Montar(Scene cena)
    {
        if (cena.name != "MainMenu" || !ArteMenu.TemArte) return;
        ConfirmacaoAberta = false;

        // menu antigo: lê o que serve (cena do jogo e textos dos créditos) e desliga
        MenuController antigo = Object.FindAnyObjectByType<MenuController>(FindObjectsInactive.Include);
        List<string> creditosTxt = LerCreditos(antigo);
        string cenaJogo = MenuSalvamento.CenaDoJogo();
        if (antigo != null)
        {
            Canvas raiz = antigo.GetComponentInParent<Canvas>(true);
            (raiz != null ? raiz.rootCanvas.gameObject : antigo.gameObject).SetActive(false);
        }

        var menu = new GameObject("Menu Novo").AddComponent<MenuNovo>();
        menu.cenaJogo = cenaJogo;
        menu.MontarTelas(creditosTxt);
    }

    private void MontarTelas(List<string> creditosTxt)
    {
        tela = ArteMenu.CriarTela("Menu Principal Novo", 10, out Canvas canvas);
        canvas.transform.SetParent(transform, false);
        ArteMenu.Fundo(canvas.transform);
        veu = ArteMenu.Veu(canvas.transform, ArteMenu.Escuro);
        veu.transform.SetSiblingIndex(1);   // logo acima do fundo, abaixo da tela

        // ---------- tela inicial ----------
        principal = ArteMenu.Grupo("Inicial", tela);
        grupoInicial = principal.gameObject.AddComponent<CanvasGroup>();
        ArteMenu.Imagem("Placa do titulo", principal, "PlacaTitulo", 12f, 52f);
        ArteMenu.Imagem("Caldeirao", principal, "Caldeirao", 96f, 6f);
        ArteMenu.Texto("Titulo", principal, "Grandmaster Alchemist", 12f, 52f, 220f, 38f, 66f, ArteMenu.OuroTexto, TextAlignmentOptions.Center, true, ArteMenu.ContornoTitulo);
        ArteMenu.Imagem("Painel", principal, "PainelPrincipal", 56f, 104f);

        var itens = new List<(string nome, string texto, System.Action acao)>();
        if (EstadoMundo.ExisteSave) itens.Add(("Continuar", "Continuar", Continuar));
        itens.Add(("NovoJogo", "Novo Jogo", NovoJogo));
        itens.Add(("Opcoes", "Opções", () => Mostrar(opcoes)));
        itens.Add(("Creditos", "Créditos", () => Mostrar(creditos)));
        itens.Add(("Sair", "Sair", Sair));
        float y0 = 116f + (5 - itens.Count) * 21f / 2f;   // sem "Continuar", os 4 ficam no meio do painel
        for (int i = 0; i < itens.Count; i++)
        {
            Button b = ArteMenu.Botao(itens[i].nome, principal, itens[i].texto, 72f, Mathf.Round(y0 + i * 21f), 100, itens[i].acao);
            if (i == 0) primeiroBotao = b.gameObject;
        }
        string versao = "v" + Application.version;
        ArteMenu.Texto("Versao", principal, versao, 10f, 252f, 200f, 12f, 24f, ArteMenu.Dica, TextAlignmentOptions.MidlineLeft);
        ArteMenu.DicaTecla(principal, "E", "Confirmar", 330f, 252f);
        ArteMenu.DicaTecla(principal, "Esc", "Voltar", 400f, 252f);

        // ---------- opções ----------
        opcoes = ArteMenu.Grupo("Opcoes", tela);
        telaOpcoes = TelaOpcoesNova.Criar(opcoes, tela, () => Mostrar(principal));

        // ---------- créditos ----------
        creditos = ArteMenu.Grupo("Creditos", tela);
        ArteMenu.Imagem("Painel", creditos, "PainelOpcoes", 56f, 26f);
        ArteMenu.Imagem("Quadro", creditos, "Quadro", 78f, 52f);
        ArteMenu.Imagem("Placa", creditos, "PlacaOpcoes", 178f, 12f);
        ArteMenu.Texto("Titulo", creditos, "Créditos", 178f, 12f, 124f, 24f, 46f, ArteMenu.OuroTexto, TextAlignmentOptions.Center, true, ArteMenu.ContornoTitulo);
        float cy = 60f;
        foreach (string linha in creditosTxt)
        {
            bool titulo = linha.StartsWith("#");
            if (titulo && cy > 60f) cy += 6f;
            ArteMenu.Texto("Linha", creditos, titulo ? linha.Substring(1) : linha, 86f, cy, 308f, 13f, titulo ? 32f : 26f, titulo ? ArteMenu.OuroTexto : ArteMenu.CremeTexto);
            cy += titulo ? 15f : 13f;
        }
        botaoVoltarCreditos = ArteMenu.Botao("Voltar", creditos, "Voltar", 330f, 222f, 70, () => Mostrar(principal)).gameObject;

        // ---------- confirmação de novo jogo (prévia 4_dialogo): por cima da tela inicial escurecida ----------
        veuDialogo = ArteMenu.Veu(canvas.transform, ArteMenu.Escuro);
        veuDialogo.transform.SetAsLastSibling();
        var telaDialogo = new GameObject("Tela do dialogo", typeof(RectTransform)).GetComponent<RectTransform>();
        telaDialogo.SetParent(canvas.transform, false);
        telaDialogo.sizeDelta = tela.sizeDelta;
        confirmar = ArteMenu.Grupo("Confirmar", telaDialogo);
        ArteMenu.Imagem("Painel", confirmar, "PainelDialogo", 122f, 84f);
        ArteMenu.Texto("Titulo", confirmar, "Começar um novo jogo?", 122f, 98f, 236f, 16f, 40f, ArteMenu.OuroTexto);
        ArteMenu.Bloco("Divisor", confirmar, ArteMenu.OURO_E, 150f, 116f, 180f, 1f);
        ArteMenu.Texto("Texto1", confirmar, "O jogo salvo será apagado", 122f, 122f, 236f, 13f, 30f, ArteMenu.CremeTexto);
        ArteMenu.Texto("Texto2", confirmar, "e você começará do primeiro dia.", 122f, 135f, 236f, 13f, 30f, ArteMenu.CremeTexto);
        ArteMenu.Botao("Sim", confirmar, "Novo jogo", 150f, 160f, 80, () => { Mostrar(principal); TelaCriarPersonagem.Abrir(cenaJogo); });
        botaoCancelar = ArteMenu.Botao("Cancelar", confirmar, "Cancelar", 250f, 160f, 80, () => Mostrar(principal)).gameObject;

        // tudo foi montado ligado (o contorno do TMP precisa); agora fica só a tela inicial
        Mostrar(principal);
    }

    private void Mostrar(RectTransform qual)
    {
        if (ListaMenu.Aberta != null) ListaMenu.Aberta.Fechar();
        foreach (RectTransform g in new[] { principal, opcoes, creditos, confirmar }) g.gameObject.SetActive(g == qual || (g == principal && qual == confirmar));
        veu.enabled = qual == opcoes || qual == creditos;
        veuDialogo.enabled = qual == confirmar;
        grupoInicial.interactable = qual != confirmar;   // atrás do diálogo os botões não respondem
        ConfirmacaoAberta = qual == confirmar;
        GameObject foco = qual == principal ? primeiroBotao : qual == creditos ? botaoVoltarCreditos : qual == confirmar ? botaoCancelar : null;
        if (qual == opcoes) telaOpcoes.Focar();
        else if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(foco);
    }

    private void Update()
    {
        // por cima do menu: criação de personagem, transição de tela ou a janela de diálogo do jogo
        if (Object.FindAnyObjectByType<TelaCriarPersonagem>() != null || TransicaoTela.EmAndamento || DialogoMasmorra.Aberto) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (opcoes.gameObject.activeSelf) telaOpcoes.Voltar();
            else if (creditos.gameObject.activeSelf || confirmar.gameObject.activeSelf) Mostrar(principal);
            return;
        }
        GameObject padrao = principal.gameObject.activeSelf ? primeiroBotao : creditos.gameObject.activeSelf ? botaoVoltarCreditos :
                            confirmar.gameObject.activeSelf ? botaoCancelar : telaOpcoes.BotaoVoltar.gameObject;
        ArteMenu.TeclasDoMenu(padrao);
    }

    // ------------------------------------------------------------------
    // Ações
    // ------------------------------------------------------------------

    private void Continuar() => MenuSalvamento.Continuar(cenaJogo);

    // Novo Jogo abre a criação de personagem (é ela que apaga o jogo antigo, ao clicar em Começar);
    // com save, pergunta antes.
    private void NovoJogo()
    {
        if (EstadoMundo.ExisteSave) Mostrar(confirmar);
        else TelaCriarPersonagem.Abrir(cenaJogo);
    }

    public static void Sair()
    {
#if UNITY_EDITOR
        // Application.Quit() não faz nada no Editor: para o Play.
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Créditos do menu antigo (prefab Canvas: DevTitle, Devs, ArtistTitle, Artist), uma linha por nome;
    // títulos começam com "#".
    private static List<string> LerCreditos(MenuController antigo)
    {
        var linhas = new List<string>();
        Transform raiz = antigo != null ? antigo.transform.root : null;
        TextMeshProUGUI Achar(string nome) => raiz == null ? null : raiz.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(t => t.name == nome);
        foreach (var (titulo, lista) in new[] { ("DevTitle", "Devs"), ("ArtistTitle", "Artist") })
        {
            TextMeshProUGUI t = Achar(titulo), l = Achar(lista);
            if (t == null || l == null) continue;
            linhas.Add("#" + t.text.Trim());
            linhas.AddRange(l.text.Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0));
        }
        if (linhas.Count == 0) linhas.Add("#Grandmaster Alchemist");
        return linhas;
    }
}

// Pausa nova (prévia 5_pausa): o jogo escurecido atrás, painel com a placa "Pausa" e os botões
// Continuar, Opções, Tela Inicial e Sair do Jogo; Opções abre a mesma TelaOpcoesNova do menu.
// Aberta e fechada pelo PauseMenuController (Esc), no lugar do painel antigo do prefab HudsGameplay.
public class PausaNova : MonoBehaviour
{
    private static PausaNova atual;
    private PauseMenuController dono;
    private RectTransform tela, botoes, opcoes;
    private TelaOpcoesNova telaOpcoes;
    private GameObject primeiro;

    public static bool Disponivel => ArteMenu.TemArte;

    public static void Abrir(PauseMenuController dono)
    {
        if (atual == null) atual = Criar();
        atual.dono = dono;
        atual.gameObject.SetActive(true);
        atual.MostrarBotoes();
    }

    public static void Fechar()
    {
        if (atual == null) return;
        if (ListaMenu.Aberta != null) ListaMenu.Aberta.Fechar();
        atual.gameObject.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    // Esc com a pausa aberta: dentro das Opções volta (ou fecha a lista); devolve false se é para fechar a pausa.
    public static bool VoltarPorDentro()
    {
        if (atual == null || !atual.gameObject.activeSelf || !atual.opcoes.gameObject.activeSelf) return false;
        atual.telaOpcoes.Voltar();
        return true;
    }

    private static PausaNova Criar()
    {
        RectTransform tela = ArteMenu.CriarTela("Pausa Nova", 400, out Canvas canvas);
        var p = canvas.gameObject.AddComponent<PausaNova>();
        p.tela = tela;
        ArteMenu.Veu(canvas.transform, ArteMenu.Escuro);

        p.botoes = ArteMenu.Grupo("Pausa", tela);
        ArteMenu.Imagem("Painel", p.botoes, "PainelPausa", 170f, 72f);
        ArteMenu.Imagem("Placa", p.botoes, "PlacaPausa", 188f, 58f);
        ArteMenu.Texto("Titulo", p.botoes, "Pausa", 188f, 58f, 104f, 24f, 46f, ArteMenu.OuroTexto, TextAlignmentOptions.Center, true, ArteMenu.ContornoTitulo);
        p.primeiro = ArteMenu.Botao("Continuar", p.botoes, "Continuar", 190f, 96f, 100, () => p.dono?.FecharPause()).gameObject;
        ArteMenu.Botao("Opcoes", p.botoes, "Opções", 190f, 120f, 100, p.MostrarOpcoes);
        ArteMenu.Botao("TelaInicial", p.botoes, "Tela Inicial", 190f, 144f, 100, TelaInicial);
        ArteMenu.Botao("SairDoJogo", p.botoes, "Sair do Jogo", 190f, 168f, 100, SairDoJogo);
        ArteMenu.Texto("Aviso", p.botoes, "O jogo é salvo ao sair", 170f, 208f, 140f, 12f, 24f, ArteMenu.Dica);

        p.opcoes = ArteMenu.Grupo("Opcoes", tela);
        p.telaOpcoes = TelaOpcoesNova.Criar(p.opcoes, tela, p.MostrarBotoes);
        p.opcoes.gameObject.SetActive(false);
        return p;
    }

    private void MostrarBotoes()
    {
        if (ListaMenu.Aberta != null) ListaMenu.Aberta.Fechar();
        opcoes.gameObject.SetActive(false);
        botoes.gameObject.SetActive(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(primeiro);
    }

    private void MostrarOpcoes()
    {
        botoes.gameObject.SetActive(false);
        opcoes.gameObject.SetActive(true);
        telaOpcoes.Focar();
    }

    // Volta ao menu principal salvando (como o botão antigo "Tela Inicial" do MenuController).
    private static void TelaInicial()
    {
        if (TransicaoTela.EmAndamento) return;
        Time.timeScale = 1f;
        SalvarAoSair.Salvar("voltou para a tela inicial");   // antes da troca, com a cena do jogo ainda aberta
        TransicaoTela.TrocarCena("MainMenu");
    }

    private static void SairDoJogo()
    {
        SalvarAoSair.Salvar("saiu pelo menu de pausa");   // no jogo compilado o fechar também salvaria; no Editor, só este
        MenuNovo.Sair();
    }

    private void Update()
    {
        if (TransicaoTela.EmAndamento || DialogoMasmorra.Aberto) return;
        ArteMenu.TeclasDoMenu(botoes.gameObject.activeSelf ? primeiro : telaOpcoes.BotaoVoltar.gameObject);
    }

    private void OnDestroy() { if (atual == this) atual = null; }
}
