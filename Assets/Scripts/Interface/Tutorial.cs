using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tutorial do jogo em caixas de diálogo, no mesmo estilo da conversa com os
// moradores. Cada lição aparece UMA vez por jogo, só quando fica útil:
//  - ao chegar pela primeira vez numa cena (fazenda, vila, Floresta, pedreira, mina);
//  - ao pegar na mão um item novo (enxada, sementes, regador, vara, núcleo...);
//  - ao mudar de estado (aprendeu a cultivar, chegou na barreira do reino,
//    entrou numa escola, pegou toxina, ficou de noite, abriu a mochila);
//  - antes de abrir uma janela (tomo, loja, escola, caldeirão): Tutorial.Antes
//    mostra a lição e só depois abre a janela.
// E, Espaço ou clique avançam; Esc pula a lição. O jogo fica pausado enquanto
// a caixa está aberta. As lições vistas vão para o save (EstadoMundo.tutoriais);
// ligar/desligar e rever ficam no menu de atalhos (F10 → Tutoriais).
public class Tutorial : MonoBehaviour
{
    private const float LetrasPorSegundo = 60f;
    private const string ChaveLigado = "cfg_tutorial";

    private class Licao
    {
        public string Titulo;
        public string[] Paginas;
        public Licao(string titulo, params string[] paginas) { Titulo = titulo; Paginas = paginas; }
    }

    // ------------------------------------------------------------------
    // As lições
    // ------------------------------------------------------------------

    private static readonly Dictionary<string, Licao> Licoes = new Dictionary<string, Licao>
    {
        ["inicio"] = new Licao("Primeiros passos",
            "Esta é a sua fazenda. Ande com WASD ou com as setas e segure Shift para correr.",
            "A barra embaixo da tela é a hotbar. Escolha o item com as teclas 1 a 9 e use o item que está na mão com o clique esquerdo: cada ferramenta faz uma coisa.",
            "I abre a mochila. E conversa com os moradores e abre baús e o caldeirão. Esc pausa o jogo.",
            "O jogo só é salvo quando você dorme na cama de casa. A vila fica a leste da fazenda."),
        ["enxada"] = new Licao("Enxada",
            "Fique de frente para a terra e clique para arar. O quadrado no chão mostra o bloco que vai ser usado.",
            "Só a terra arada recebe sementes. Cada golpe de ferramenta gasta um pouco de estamina."),
        ["semente"] = new Licao("Sementes",
            "Com a semente na mão, clique na terra arada para plantar.",
            "Regue todo dia: a planta cresce um pouco a cada noite dormida com a terra molhada. Quando estiver madura, fique de frente para ela e aperte E para colher.",
            "Mais sementes na loja do Wang Fu, na vila."),
        ["regador"] = new Licao("Regador",
            "Clique na terra plantada para regar. A terra seca toda manhã, então regue de novo a cada dia."),
        ["regador_qi"] = new Licao("Água de Qi",
            "Agora que você cultiva, o regador usa o seu Qi: com Qi suficiente, ele molha 3×3 de uma vez com água de Qi (a barra azul baixa um pouco).",
            "As plantas espirituais só crescem nos dias em que a terra teve água de Qi."),
        ["ferramentas"] = new Licao("Machado e picareta",
            "O machado derruba árvores e a picareta quebra pedras e minérios. Fique de frente e dê vários golpes.",
            "Cada golpe gasta estamina. Na aba Criar da mochila dá para fazer ferramentas melhores com os minérios da mina."),
        ["espada"] = new Licao("Espada",
            "Clique para golpear à sua frente. Os inimigos da mina recuam ao apanhar e mostram quanto dano levaram.",
            "Observe as marcas no chão: elas avisam onde o próximo ataque do inimigo vai cair."),
        ["pesca"] = new Licao("Pesca",
            "Fique de frente para a água e clique para lançar a boia.",
            "Quando aparecer o \"!\", clique rápido para fisgar.",
            "No desafio, segure o clique (ou Espaço) para subir a rede e solte para descer. Mantenha o peixe dentro da rede até a barra de captura encher."),
        ["noite"] = new Licao("A noite chegou",
            "Está ficando tarde. Volte para casa e entre na cama para dormir.",
            "Dormir recupera vida, estamina e Qi, passa para o dia seguinte, faz as plantas regadas crescerem e salva o jogo."),
        ["mochila"] = new Licao("Mochila",
            "Passe o mouse sobre um item para ver o nome. Botão direito ou Shift + clique manda o item entre a mochila e a hotbar.",
            "A aba Atributos mostra a sua força e o seu cultivo. A aba Criar faz baús, caldeirão e ferramentas com os materiais que você tem."),
        ["movel"] = new Licao("Móveis",
            "Dentro de casa, clique para colocar o móvel e use o botão direito para pegar de volta.",
            "O baú e o caldeirão também podem ficar na fazenda. Aperte E perto deles para usar."),
        ["vila"] = new Licao("A vila",
            "Aperte E perto dos moradores para conversar. Conversando em dias diferentes, eles se abrem e contam mais coisas.",
            "A loja do Wang Fu fica ao norte da praça: venda colheitas, peixes e materiais e compre sementes. O dinheiro são as Pedras Espirituais.",
            "Há um velho estranho perto do lago. Vale a pena ouvir o que ele diz.",
            "A leste fica a pedreira, com o portal da mina. Ao norte, a Floresta."),
        ["loja"] = new Licao("Loja",
            "Na aba Vender, escolha o que vender da mochila. Na aba Comprar há sementes.",
            "Sementes mais raras aparecem na loja conforme você desce mais fundo na mina."),
        ["floresta"] = new Licao("A Floresta",
            "Lebres e cervos vivem aqui. Eles são calmos e só atacam se apanharem.",
            "Os troncos antigos só caem com um machado espiritual. No meio da mata fica uma escola de artes marciais."),
        ["pedreira"] = new Licao("A pedreira",
            "Aqui fica o portal da mina. Pise no portal para descer à masmorra."),
        ["masmorra"] = new Licao("A mina",
            "Cada andar é diferente toda vez que você entra. Quebre minérios com a picareta, abra baús e tome cuidado com os bichos.",
            "Ache o selo de descida para ir ao próximo andar. O selo verde, onde você chegou, leva de volta à pedreira.",
            "A cada 5 andares você ganha um ponto de retorno: ao entrar no portal, dá para escolher de onde começar.",
            "Dizem que, a partir do andar 5, os bichos às vezes deixam cair um tomo antigo..."),
        ["guardiao"] = new Licao("Andar do guardião",
            "Este andar é uma arena. O selo de descida só abre depois de vencer o guardião.",
            "Os guardiões têm ataques fortes com aviso no chão e ficam furiosos abaixo da metade da vida."),
        ["tomo"] = new Licao("Tomo de Cultivo",
            "Estudar o tomo é sentir o Qi circular pelos meridianos. Uma bolinha de Qi vai girar pelo anel.",
            "Aperte Espaço ou clique quando ela passar pela marca dourada. 5 acertos e você aprende a cultivar; 3 erros e o Qi se dispersa (o tomo não se perde).",
            "A cada acerto a bolinha fica mais rápida e a marca, menor."),
        ["cultivo"] = new Licao("O cultivo despertou",
            "Aperte M para meditar. Sem se mexer, você junta Qi de cultivo; quando a barra de cultivo enche, sobe uma camada. Cada reino tem 9 camadas.",
            "Meditar demais cansa a mente e o Qi rende menos: lute, durma ou consuma um núcleo para voltar a render. Na mina o Qi é mais denso.",
            "A barra azul é o Qi de uso, gasto pelas técnicas e pela água de Qi. Meditar também a recupera. Meditando, aperte Espaço quando o anel da respiração se fechar: cada acerto seguido rende mais Qi.",
            "O cultivo deixa o corpo mais forte, mas não ensina nenhuma técnica. Para aprender técnicas, procure uma das três escolas de artes marciais."),
        ["escolas"] = new Licao("Escolas marciais",
            "Há três escolas: a do Corpo (na Montanha de Ferro, pela estrada ao sul da vila), a da Espada (na Floresta) e a dos Cinco Elementos (no Lago da Lua Azul, pela estrada do rio, a oeste da vila).",
            "Cada escola tem 5 técnicas, nas teclas Z X C V B, compradas com o mestre por Pedras Espirituais. As mais fortes exigem um reino mais alto.",
            "Só dá para entrar em UMA escola por jogo, e não há volta. Escolha com calma."),
        ["escola"] = new Licao("Técnicas",
            "Você entrou numa escola! Converse com o mestre (E) para comprar técnicas.",
            "Use as técnicas aprendidas com Z X C V B. Os quadrinhos acima da hotbar mostram a recarga de cada uma.",
            "A Escola do Corpo gasta estamina; a da Espada e a dos Cinco Elementos gastam o Qi de uso."),
        ["nucleo"] = new Licao("Núcleos e cristais",
            "Clique com o núcleo na mão para absorver o Qi dele. É o jeito mais rápido de encher a barra de cultivo.",
            "Só quem já cultiva consegue absorver. Consumir um núcleo também tira o cansaço da meditação."),
        ["pilula"] = new Licao("Pílulas",
            "Clique com a pílula na mão para tomar. Cada pílula tem o seu efeito, e quanto melhor a qualidade, mais forte ela é.",
            "Toda pílula deixa um pouco de toxina no corpo."),
        ["toxina"] = new Licao("Toxina",
            "A gota verde mostra quanta toxina o corpo acumulou. Ela atrapalha a meditação.",
            "Com toxina demais o corpo fica intoxicado: perde vida devagar e recupera estamina pela metade. A Pílula Purificadora limpa a toxina."),
        ["barreira"] = new Licao("A barreira do reino",
            "Na 9ª camada, a barra de cultivo enche e para: é a barreira para o próximo reino.",
            "Para romper, vença o guardião que fecha a faixa da mina (andares 20, 40, 60 e 80).",
            "Depois, ofereça 1 minério e 1 planta da faixa (aba Atributos da mochila ou M), ou uma pílula de avanço. O que você oferece vira a sua Fundação para sempre: tesouros melhores dão bônus maiores."),
        ["pergaminho"] = new Licao("Pergaminho de receita",
            "Clique com o pergaminho na mão para aprender a receita. Receitas de avanço viram pílulas no caldeirão."),
        ["caldeirao"] = new Licao("Alquimia",
            "Escolha uma receita: os ingredientes saem da mochila.",
            "No preparo, segure Espaço para esquentar e solte para esfriar. Aperte 1, 2... para pôr os ingredientes na ordem certa.",
            "Quanto mais pura, melhor a pílula. Se a temperatura chegar ao topo, o caldeirão explode!"),
        ["adubo"] = new Licao("Essência de Sangue",
            "Com a Essência de Sangue na mão, clique numa planta para adubar: ela pula um dia de crescimento (uma vez por dia).",
            "Plantas adubadas às vezes viram mutantes, mais valiosas e melhores para a alquimia."),
        ["chuva"] = new Licao("Dia de chuva",
            "Está chovendo! A chuva molha sozinha toda a terra arada da fazenda: hoje não é preciso regar.",
            "Com chuva os peixes mordem mais rápido. Dentro de casa e na mina não chove."),
        ["morte"] = new Licao("Você desmaiou",
            "Quando a vida chega a zero, você desmaia e acorda em casa às 6h do dia seguinte.",
            "Os pontos de retorno da mina continuam guardados. Na próxima descida, volte pelo selo verde antes que a vida acabe."),
        ["bau"] = new Licao("Baú",
            "Botão direito ou Shift + clique manda o item entre a mochila e o baú. Cada baú guarda 24 itens.",
            "Um baú com itens dentro não pode ser recolhido."),
        ["canalizador"] = new Licao("Canalizador de Qi",
            "Coloque o canalizador na fazenda. Toda manhã ele rega com Qi a área de 5×5 em volta e gasta 1 dia de carga (até 14).",
            "Aperte E perto dele para recarregar: uma Bateria de Qi dá 7 dias; sem bateria, 50 do seu Qi dão 1 dia."),
        ["bioma_jade"] = new Licao("Veios de Jade",
            "Daqui até o andar 40 os minérios mudam: Ferro Estelar, Jade e Gemas de Médio Grau.",
            "Eles valem mais na loja e fazem ferramentas melhores na aba Criar da mochila."),
        ["bioma_obsidiana"] = new Licao("Obsidiana",
            "A lava queima quem pisa nela. Fique longe das poças brilhantes.",
            "Algumas paredes de obsidiana escondem uma salinha com baú: só uma picareta espiritual (nível 3) consegue quebrá-las."),
        ["bioma_pantano"] = new Licao("Pântano Tóxico",
            "As poças e a névoa verde deste pântano somam toxina no corpo. Fique de olho na gota verde.",
            "Quem já forjou os ossos (reino 4) aguenta mais toxina antes de ficar intoxicado."),
        ["bioma_ceu"] = new Licao("Céu Estrelado",
            "Aqui raios caem de tempos em tempos. Quando aparecer uma marca no chão, saia de cima dela.",
            "O guardião do andar 100 é o último da mina. Vencê-lo leva o cultivo ao auge do Houtian."),
        ["reino_2"] = new Licao("Condensação de Sangue",
            "Você rompeu para um novo reino! O que você ofereceu ficou gravado na sua Fundação para sempre (aba Atributos).",
            "Agora a Essência de Sangue das feras serve de adubo para as plantas da fazenda."),
        ["reino_3"] = new Licao("Transformação de Tendões",
            "Seus tendões já aguentam ferramentas espirituais: machado e picareta de Prata Lunar (nível 3), feitos na aba Criar.",
            "Só elas derrubam os troncos antigos da fazenda e da Floresta e quebram a obsidiana selada da mina."),
        ["reino_4"] = new Licao("Forjamento de Ossos",
            "Ossos forjados resistem ao veneno: agora o corpo só fica intoxicado com 90% de toxina, e a toxina da mina entra pela metade."),
        ["reino_5"] = new Licao("Abertura de Meridianos",
            "Com os meridianos abertos, o Qi corre por fora do corpo. Na aba Criar já dá para fazer o Canalizador de Qi, que rega a lavoura sozinho toda manhã."),
    };

    // ------------------------------------------------------------------
    // Estado
    // ------------------------------------------------------------------

    private static Tutorial instancia;
    private static readonly HashSet<string> vistosSemSave = new HashSet<string>();
    private static readonly List<string> fila = new List<string>();

    private static int quadroFechado = -10;

    // Aberto, ou fechado há menos de 2 quadros (o E/clique que fecha não vira ação no jogo).
    public static bool Aberto => (instancia != null && instancia.caixa != null) || Time.frameCount <= quadroFechado + 1;

    public static bool Ligado
    {
        get => PlayerPrefs.GetInt(ChaveLigado, 1) == 1;
        set { PlayerPrefs.SetInt(ChaveLigado, value ? 1 : 0); PlayerPrefs.Save(); if (!value) fila.Clear(); }
    }

    // Caixa aberta
    private GameObject caixa;
    private TextMeshProUGUI tTitulo, tTexto, tDica, tPagina;
    private Licao licao;
    private string idAtual;
    private int pagina;
    private float letras;
    private float liberadoEm;
    private Action depois;
    private float escalaAntes = 1f;
    private Player jogadora;

    // Gatilhos
    private float liberaCenaEm;
    private float proximaChecagem;
    private InventoryManager inventario;
    private PlayerHealth vida;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Iniciar()
    {
        var go = new GameObject("Tutorial");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<Tutorial>();
        SceneManager.sceneLoaded += (cena, modo) =>
        {
            fila.Clear();
            if (instancia == null) return;
            instancia.liberaCenaEm = Time.unscaledTime + 1.5f;   // depois da cortina clarear
            instancia.inventario = null;
            instancia.vida = null;
        };
    }

    // ------------------------------------------------------------------
    // API
    // ------------------------------------------------------------------

    public static bool Visto(string id)
    {
        DadosJogo dados = EstadoMundo.Atual;
        if (dados == null) return vistosSemSave.Contains(id);
        if (dados.tutoriais == null) dados.tutoriais = new List<string>();
        return dados.tutoriais.Contains(id);
    }

    private static void Marcar(string id)
    {
        DadosJogo dados = EstadoMundo.Atual;
        if (dados == null) { vistosSemSave.Add(id); return; }
        if (dados.tutoriais == null) dados.tutoriais = new List<string>();
        if (!dados.tutoriais.Contains(id)) dados.tutoriais.Add(id);
    }

    // F10: esquece as lições vistas (para apresentar o jogo de novo).
    public static void Zerar()
    {
        vistosSemSave.Clear();
        fila.Clear();
        if (EstadoMundo.Atual != null) EstadoMundo.Atual.tutoriais = new List<string>();
    }

    // Põe a lição na fila; aparece assim que nada mais estiver na tela.
    public static void Pedir(string id)
    {
        if (!Ligado || string.IsNullOrEmpty(id) || !Licoes.ContainsKey(id) || Visto(id) || fila.Contains(id)) return;
        if (instancia != null && instancia.idAtual == id) return;
        fila.Add(id);
    }

    // Mostra a lição ANTES de abrir uma janela (tomo, loja, escola, caldeirão).
    // Devolve true se mostrou: quem chamou deve parar, e "abrir" roda quando a
    // lição fechar. Devolve false se a lição já foi vista (abre normalmente).
    public static bool Antes(string id, Action abrir)
    {
        if (!Ligado || instancia == null || !Licoes.ContainsKey(id) || Visto(id)) return false;
        if (instancia.caixa != null) return false;
        fila.Remove(id);
        instancia.Abrir(id, abrir);
        return true;
    }

    // Para os testes (Editor/TesteTutorialAoVivo): o que está aberto e o texto da página.
    public static string IdAberto => instancia != null && instancia.caixa != null ? instancia.idAtual : null;
    public static string TextoAberto => instancia != null && instancia.caixa != null ? instancia.licao.Paginas[instancia.pagina] : null;
    public static int PaginaAberta => instancia != null && instancia.caixa != null ? instancia.pagina : -1;
    public static IEnumerable<string> Ids => Licoes.Keys;
    public static int NaFila => fila.Count;

    // Para os testes: avança como se a jogadora apertasse E.
    public static void AvancarTeste()
    {
        if (instancia == null || instancia.caixa == null) return;
        instancia.tTexto.maxVisibleCharacters = instancia.tTexto.text.Length;
        instancia.Avancar(true);
    }

    // ------------------------------------------------------------------
    // Gatilhos (o que está acontecendo no jogo)
    // ------------------------------------------------------------------

    private void Update()
    {
        if (caixa != null)
        {
            AtualizarCaixa();
            return;
        }
        if (!Ligado || Time.unscaledTime < proximaChecagem) return;
        proximaChecagem = Time.unscaledTime + 0.25f;

        string cena = SceneManager.GetActiveScene().name;
        if (cena == "MainMenu" || Time.unscaledTime < liberaCenaEm) return;

        Checar(cena);
        if (fila.Count > 0 && PodeMostrar()) Abrir(fila[0], null);
    }

    private void Checar(string cena)
    {
        switch (cena)
        {
            case "MainFarm": Pedir("inicio"); break;
            case "MainVillage": Pedir("vila"); break;
            case "Floresta": Pedir("floresta"); break;
            case "Mines": Pedir("pedreira"); break;
        }
        if (GerenciadorMasmorra.Instancia != null)
        {
            Pedir("masmorra");
            int andar = GerenciadorMasmorra.Instancia.AndarAtual;
            if (andar % 10 == 0) Pedir("guardiao");
            // Primeira vez em cada bioma (1 a cada 20 andares) com perigo novo.
            if (andar >= 81) Pedir("bioma_ceu");
            else if (andar >= 61) Pedir("bioma_pantano");
            else if (andar >= 41) Pedir("bioma_obsidiana");
            else if (andar >= 21) Pedir("bioma_jade");
        }
        if (cena == "MainFarm" && PlayerHealth.Desmaiou) { PlayerHealth.Desmaiou = false; Pedir("morte"); }
        if (Clima.Chovendo) Pedir("chuva");
        if (BauUI.Aberto) Pedir("bau");
        for (int r = 2; r <= 5; r++)
        {
            if (Cultivo.Reino >= r) Pedir("reino_" + r);
        }

        if (inventario == null) inventario = FindAnyObjectByType<InventoryManager>();
        if (vida == null) vida = FindAnyObjectByType<PlayerHealth>();

        ItemData naMao = inventario != null ? inventario.SelectedItem : null;
        if (naMao is ItemFerramenta f)
        {
            if (f.tipo == TipoFerramenta.Enxada) Pedir("enxada");
            else if (f.tipo == TipoFerramenta.Regador) { Pedir("regador"); if (Cultivo.Cultivador) Pedir("regador_qi"); }
            else if (f.tipo == TipoFerramenta.Machado || f.tipo == TipoFerramenta.Picareta) Pedir("ferramentas");
            else if (f.tipo == TipoFerramenta.Espada && GerenciadorMasmorra.Instancia != null) Pedir("espada");   // na mina é que ela importa
            else if (f.tipo == TipoFerramenta.Pesca) Pedir("pesca");
        }
        else if (naMao is ItemConsumivelQi) Pedir("nucleo");
        else if (naMao is ItemPilulaAvanco) Pedir("barreira");
        else if (naMao is ItemPilula) Pedir("pilula");
        else if (naMao is ItemPergaminho) Pedir("pergaminho");
        else if (naMao is ItemMovel movel) { Pedir("movel"); if (movel.name == CanalizadorQi.NomeItem) Pedir("canalizador"); }
        else if (Adubo.EhAdubo(naMao) && Cultivo.Reino >= 2) Pedir("adubo");
        else if (EhSemente(naMao)) Pedir("semente");

        if (Cultivo.Cultivador) Pedir("cultivo");
        if (Cultivo.NaBarreira || Cultivo.ProntoParaRomper) Pedir("barreira");
        if (Escolas.TemEscola) Pedir("escola");
        if (vida != null && vida.Toxicity > 0.5f) Pedir("toxina");
        if (InventoryInputController.Aberta) Pedir("mochila");

        TimeManager relogio = TimeManager.Instance;
        if (relogio != null && relogio.hour >= 20 && GerenciadorMasmorra.Instancia == null) Pedir("noite");
    }

    private static bool EhSemente(ItemData item)
    {
        if (item == null || RegistroItens.Instancia == null) return false;
        foreach (CropData planta in RegistroItens.Instancia.plantas)
        {
            if (planta != null && planta.SeedItem == item) return true;
        }
        return false;
    }

    // Nada mais na tela: nem conversa, janela, minigame, pausa ou troca de cena.
    private static bool PodeMostrar()
    {
        if (DialogoNpc.Aberto || DialogoMasmorra.Aberto || SeletorAndar.Aberto) return false;
        if (TransicaoTela.EmAndamento || (SceneFader.Instance != null && SceneFader.Instance.IsTransitioning)) return false;
        if (MinigameCultivo.Aberto || MinigameRompimento.Aberto || MinigamePesca.Aberto || MinigameAlquimia.Aberto) return false;
        if (LojaUI.Aberta || JanelaEscola.Aberta || JanelaCaldeirao.Aberta || JanelaRompimento.Aberta || BauUI.Aberto) return false;
        if (PauseMenuController.Aberto || MenuAtalhos.Aberto) return false;
        // Com o jogo pausado por outra coisa, só a mochila (que também pausa) deixa.
        if (Time.timeScale == 0f && !InventoryInputController.Aberta) return false;
        Player p = FindAnyObjectByType<Player>();
        PlayerHealth v = p != null ? p.GetComponent<PlayerHealth>() : null;
        return p != null && (v == null || !v.IsDead);
    }

    // ------------------------------------------------------------------
    // Caixa de diálogo
    // ------------------------------------------------------------------

    private void Abrir(string id, Action aoFechar)
    {
        if (!Licoes.TryGetValue(id, out Licao l)) return;
        fila.Remove(id);
        Marcar(id);   // já conta como vista: fechar o jogo no meio não repete
        idAtual = id;
        licao = l;
        depois = aoFechar;
        escalaAntes = Time.timeScale;
        Time.timeScale = 0f;
        jogadora = FindAnyObjectByType<Player>();
        if (jogadora != null) jogadora.DesativarControles();
        Montar();
        liberadoEm = Time.unscaledTime + 0.25f;   // o clique/E que causou a lição não avança
        MostrarPagina(0);
    }

    private void MostrarPagina(int i)
    {
        pagina = i;
        tTitulo.text = licao.Titulo;
        tTexto.text = licao.Paginas[i];
        tTexto.maxVisibleCharacters = 0;
        letras = 0f;
        tPagina.text = licao.Paginas.Length > 1 ? $"{i + 1}/{licao.Paginas.Length}" : "";
    }

    private void AtualizarCaixa()
    {
        int total = tTexto.text.Length;
        if (tTexto.maxVisibleCharacters < total)
        {
            letras += LetrasPorSegundo * Time.unscaledDeltaTime;
            tTexto.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(letras));
        }
        bool completo = tTexto.maxVisibleCharacters >= total;
        bool ultima = pagina >= licao.Paginas.Length - 1;
        tDica.alpha = completo ? 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f) : 0.35f;
        tDica.text = ultima ? "[E] fechar" : "[E] continuar   [Esc] pular";

        if (Time.unscaledTime < liberadoEm) return;
        Keyboard k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame)
        {
            Fechar();
            return;
        }
        bool avancar = (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) ||
                       (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        if (avancar) Avancar(completo);
    }

    private void Avancar(bool completo)
    {
        if (!completo) tTexto.maxVisibleCharacters = tTexto.text.Length;
        else if (pagina < licao.Paginas.Length - 1) MostrarPagina(pagina + 1);
        else Fechar();
    }

    private void Fechar()
    {
        quadroFechado = Time.frameCount;
        GameObject velha = caixa;
        caixa = null;
        idAtual = null;
        Action acao = depois;
        depois = null;
        StartCoroutine(TerminarFechar(velha, acao));
    }

    // Espera um quadro com a caixa (e o bloqueio de cliques) ainda na tela: o
    // clique/E que fechou não vira golpe nem fecha a janela que vem depois.
    private IEnumerator TerminarFechar(GameObject velha, Action acao)
    {
        yield return null;
        if (velha != null) Destroy(velha);
        Time.timeScale = escalaAntes;
        if (jogadora != null) jogadora.AtivarControles();
        jogadora = null;
        proximaChecagem = Time.unscaledTime + 0.6f;   // um respiro entre duas lições
        acao?.Invoke();
    }

    private void Montar()
    {
        Canvas canvas = TemaUI.CriarCanvas("Tutorial (caixa)", 620);
        caixa = canvas.gameObject;

        // Escurece de leve e bloqueia cliques no mundo e na interface por trás.
        Image fundo = TemaUI.CriarImagem("Bloqueio", canvas.transform, null, new Color(0f, 0f, 0f, 0.28f), Vector2.zero, false);
        fundo.raycastTarget = true;
        TemaUI.Esticar((RectTransform)fundo.transform);

        var ancora = new GameObject("Caixa", typeof(RectTransform));
        ancora.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)ancora.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 170f);
        rt.sizeDelta = new Vector2(1300f, 250f);

        RectTransform janela = TemaUI.CriarJanela(ancora.transform, new Vector2(1300f, 250f));

        // Placa em cima, à esquerda: "Tutorial" e o nome da lição.
        Image placa = TemaUI.CriarImagem("Placa", janela, TemaUI.PlacaPequena, Color.white, new Vector2(460f, 70f), true);
        var rtPlaca = (RectTransform)placa.transform;
        rtPlaca.anchorMin = rtPlaca.anchorMax = new Vector2(0f, 1f);
        rtPlaca.anchoredPosition = new Vector2(270f, 18f);
        tTitulo = TemaUI.CriarTexto("Titulo", placa.transform, 30, TemaUI.Ouro, new Vector2(430f, 36f), new Vector2(0f, 10f));
        tTitulo.fontStyle = FontStyles.Bold;
        TemaUI.CaberNumaLinha(tTitulo, 20);
        TextMeshProUGUI tipo = TemaUI.CriarTexto("Tipo", placa.transform, 18, TemaUI.Jade, new Vector2(430f, 24f), new Vector2(0f, -17f));
        tipo.text = "Tutorial";

        tTexto = TemaUI.CriarTexto("Texto", janela, 29, TemaUI.Creme, new Vector2(1180f, 160f), new Vector2(0f, 2f));
        tTexto.alignment = TextAlignmentOptions.TopLeft;
        tPagina = TemaUI.CriarTexto("Pagina", janela, 22, TemaUI.CremeApagado, new Vector2(120f, 30f), new Vector2(-525f, -86f));
        tPagina.alignment = TextAlignmentOptions.Left;
        tDica = TemaUI.CriarTexto("Dica", janela, 22, TemaUI.Ouro, new Vector2(420f, 30f), new Vector2(375f, -86f));
        tDica.alignment = TextAlignmentOptions.Right;
    }
}
