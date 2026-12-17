using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Botões de save no menu principal, sem mexer na cena do menu:
//  - "Jogar" vira "Novo Jogo" (se já existir save, pede confirmação antes
//    de apagar);
//  - se existir save, aparece "Continuar" logo acima, que é uma cópia do
//    botão original (mesmo visual e destaque do menu).
// Desde 17/12 o menu principal é o MenuNovo (pixel art de Docs/Menu): ele usa o Continuar e o
// CenaDoJogo daqui, e este remendo dos botões antigos só vale se faltarem as peças do menu novo.
public static class MenuSalvamento
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        Montar(SceneManager.GetActiveScene());
        SceneManager.sceneLoaded += (cena, modo) => Montar(cena);
    }

    private static void Montar(Scene cena)
    {
        if (cena.name != "MainMenu" || ArteMenu.TemArte) return;

        Button jogar = null;
        foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            var texto = b.GetComponentInChildren<TextMeshProUGUI>(true);
            if (texto != null && texto.text.Trim().ToUpperInvariant() == "JOGAR") { jogar = b; break; }
        }
        if (jogar == null) return;

        string cenaJogo = CenaDoJogo();

        if (EstadoMundo.ExisteSave)
        {
            GameObject copia = Object.Instantiate(jogar.gameObject, jogar.transform.parent);
            copia.name = "Continuar";
            PermitirMancha(copia.name);
            copia.transform.SetSiblingIndex(jogar.transform.GetSiblingIndex());
            copia.GetComponentInChildren<TextMeshProUGUI>(true).text = "CONTINUAR";
            var botao = copia.GetComponent<Button>();
            botao.onClick = new Button.ButtonClickedEvent();
            botao.onClick.AddListener(() => Continuar(cenaJogo));
            // Com save, o menu já abre (e volta de Opções/Créditos) com "Continuar" selecionado.
            SelecionarAoAbrir(copia);
        }

        jogar.GetComponentInChildren<TextMeshProUGUI>(true).text = "NOVO JOGO";
        jogar.onClick = new Button.ButtonClickedEvent();
        jogar.onClick.AddListener(() =>
        {
            // Antes de entrar no jogo, a tela de criação de personagem (nome, fazenda e
            // aparência); é ela que apaga o jogo antigo, ao clicar em Começar.
            System.Action comecar = () => TelaCriarPersonagem.Abrir(cenaJogo);
            if (EstadoMundo.ExisteSave)
            {
                DialogoMasmorra.Mostrar("Começar um novo jogo?",
                    "O jogo salvo será apagado\ne você começará do primeiro dia.",
                    "Novo jogo", "Cancelar", comecar);
            }
            else
            {
                comecar();
            }
        });
    }

    // Carrega o jogo salvo e entra nele.
    public static void Continuar(string cenaJogo)
    {
        if (TransicaoTela.EmAndamento) return;
        Time.timeScale = 1f;
        EstadoMundo.CarregarDoDisco();
        AcordarEmCasa.Pedir();   // o jogo salvo continua de dentro de casa, ao lado da cama
        TransicaoTela.TrocarCena(cenaJogo);
    }

    // O MenuController só põe a mancha de seleção nos botões cujo nome está
    // na lista botoesComMancha; inclui o botão novo nela.
    private static void PermitirMancha(string nomeBotao)
    {
        MenuController menu = Object.FindAnyObjectByType<MenuController>(FindObjectsInactive.Include);
        FieldInfo campo = typeof(MenuController).GetField("botoesComMancha", BindingFlags.NonPublic | BindingFlags.Instance);
        if (menu != null && campo != null && campo.GetValue(menu) is System.Collections.Generic.List<string> lista && !lista.Contains(nomeBotao))
        {
            lista.Add(nomeBotao);
        }
    }

    // O MenuController seleciona o botão do campo botaoJogar ao abrir e ao voltar das outras telas.
    private static void SelecionarAoAbrir(GameObject botao)
    {
        MenuController menu = Object.FindAnyObjectByType<MenuController>(FindObjectsInactive.Include);
        FieldInfo campo = typeof(MenuController).GetField("botaoJogar", BindingFlags.NonPublic | BindingFlags.Instance);
        if (menu != null && campo != null) campo.SetValue(menu, botao);
        if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(botao);
    }

    // A cena do jogo configurada no MenuController (campo nomeCenaJogo).
    public static string CenaDoJogo()
    {
        MenuController menu = Object.FindAnyObjectByType<MenuController>(FindObjectsInactive.Include);
        if (menu != null)
        {
            FieldInfo campo = typeof(MenuController).GetField("nomeCenaJogo", BindingFlags.NonPublic | BindingFlags.Instance);
            if (campo != null && campo.GetValue(menu) is string nome && !string.IsNullOrEmpty(nome)) return nome;
        }
        return "MainFarm";
    }
}
