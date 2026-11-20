using System.Collections.Generic;
using UnityEngine;

public enum PapelNpc { Morador, Lojista, Mestre, MestreEscola }
public enum Penteado { Coque, CoqueDuplo, Topete, Longo, Careca, ChapeuPalha, Capuz }
public enum Atividade { Casa, Trabalhar, Passear }

// Aparência desenhada pelo ArteNpc (cores do hanfu, cabelo, chapéu...).
public struct Aparencia
{
    public Color32 Roupa, Barra, Faixa, Cabelo, Pele;
    public Penteado Penteado;
    public bool Barba, Mulher, Espada, Cajado;
}

// Um trecho da rotina: a partir de "hora", o morador faz "atividade".
public struct Rotina
{
    public int Hora;
    public Atividade Atividade;
    public Rotina(int hora, Atividade atividade) { Hora = hora; Atividade = atividade; }
}

public class DadosNpc
{
    public string Id, Nome, Titulo;
    public PapelNpc Papel;
    public Aparencia Aparencia;
    public Vector2 PontoTrabalho;          // onde fica quando está "trabalhando"
    public Vector2? PontoEntrada;          // se trabalha num interior: onde entra, na rua (some aqui e aparece no PontoTrabalho)
    public Vector2 OlharTrabalho = Vector2.down;
    public Rotina[] Rotina;
    public EscolaMarcial Escola;            // mestre de escola: qual ensina (Escolas/JanelaEscola)
    public string[] Apresentacao;          // só na primeira conversa de todas (opcional)
    public string[] Falas;                 // falas do dia a dia (uma por conversa, em sequência)
    public string[] Segredos;              // liberadas com 3, 5 e 7 dias de conversa
    // A história escondida do morador, para o jogador descobrir aos poucos
    // (base para as próximas missões; ainda não aparece inteira no jogo).
    public string HistoriaOculta;
}

// Os moradores da vila. Coordenadas em unidades do mundo da MainVillage
// (praça: x -5..13, y 7..22; calçadão do lago: x -44..-29, y -21..-20).
public static class BancoNpcs
{
    private static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

    private static readonly Color32 PeleClara = C(244, 204, 168), PeleMorena = C(214, 166, 122);

    // Porta da loja, ao norte da praça; o Wang Fu fica atrás do balcão, no interior.
    public static readonly Vector2 PortaLoja = new Vector2(4.5f, 23f);

    public static readonly List<DadosNpc> Todos = new List<DadosNpc>
    {
        new DadosNpc
        {
            Id = "mestre", Nome = "???", Titulo = "Velho encapuzado", Papel = PapelNpc.Mestre,
            Aparencia = new Aparencia { Roupa = C(58, 64, 84), Barra = C(150, 140, 110), Faixa = C(40, 40, 50), Cabelo = C(230, 230, 224), Pele = PeleClara, Penteado = Penteado.Capuz, Barba = true },
            PontoTrabalho = new Vector2(-37.5f, -20.2f), OlharTrabalho = Vector2.down,
            Rotina = new[] { new Rotina(0, Atividade.Casa), new Rotina(5, Atividade.Trabalhar), new Rotina(23, Atividade.Casa) },
            Falas = new[] { "..." },
            Segredos = new[]
            {
                "Esse brilho nos seus olhos... eu já vi antes. Há muito tempo, em alguém que também desceu aquela mina.",
                "A mina não foi cavada por mineiros. Foi selada. E selos, com o tempo, enfraquecem.",
                "Pergunte ao erudito pelas páginas arrancadas. Ele finge que não sabe.",
            },
            HistoriaOculta = "Último ancião da Seita do Caldeirão Celeste, que selou uma fera ancestral sob a montanha. Vigia o selo há décadas e reconhece no jogador o sangue do Grande Alquimista que desapareceu na mina.",
        },
        new DadosNpc
        {
            Id = "wang_fu", Nome = "Wang Fu", Titulo = "Lojista", Papel = PapelNpc.Lojista,
            Aparencia = new Aparencia { Roupa = C(150, 96, 44), Barra = C(232, 186, 90), Faixa = C(110, 30, 26), Cabelo = C(40, 30, 26), Pele = PeleClara, Penteado = Penteado.Topete },
            PontoTrabalho = new Vector2(408f, 308f), PontoEntrada = PortaLoja + new Vector2(0f, -0.7f),
            Rotina = new[] { new Rotina(0, Atividade.Casa), new Rotina(7, Atividade.Trabalhar), new Rotina(19, Atividade.Casa) },
            Falas = new[]
            {
                "Bem-vindo à loja do Wang Fu! Compro tudo o que você trouxer da mina e vendo sementes, até as espirituais, para quem desce fundo. Tudo em Pedras Espirituais.",
                "Carvão, cobre, jade... e núcleos de fera, então? Esses valem ouro! Quer dizer... valem pedras.",
                "Negócio é negócio. Mostre o que tem aí na mochila.",
                "Pedras Espirituais não crescem em árvore. Bom, algumas crescem na mina, o que é quase a mesma coisa.",
                "Se pescar um peixe raro, traga aqui. Um Koi Espiritual, então... por um desses eu fecho a loja e dou festa.",
                "Desconto? Essa palavra não existe no meu dicionário. Aliás, nem dicionário eu tenho.",
                "As sementes que eu vendo são as melhores da montanha. Também são as únicas, mas isso é detalhe.",
            },
            Segredos = new[]
            {
                "Você pergunta demais para quem só vende pedra... Digamos que o jade não fica comigo por muito tempo.",
                "Toda lua cheia, alguém sem rosto vem buscar o jade que eu junto. Paga bem. Não faço perguntas.",
                "Ouvi o comprador dizer que o jade \"reforça a tampa\". Tampa de quê, eu não quero saber.",
            },
            HistoriaOculta = "Revende o jade da mina para um mensageiro misterioso que o usa para reforçar o selo da montanha. Não sabe disso, mas sente que é perigoso perguntar.",
        },
        new DadosNpc
        {
            Id = "li_hua", Nome = "Li Hua", Titulo = "Vovó", Papel = PapelNpc.Morador,
            Aparencia = new Aparencia { Roupa = C(110, 70, 120), Barra = C(220, 200, 230), Faixa = C(70, 40, 80), Cabelo = C(196, 196, 200), Pele = PeleClara, Penteado = Penteado.Coque, Mulher = true },
            PontoTrabalho = new Vector2(1.4f, 13.5f),
            Rotina = new[] { new Rotina(0, Atividade.Casa), new Rotina(8, Atividade.Passear), new Rotina(11, Atividade.Trabalhar), new Rotina(17, Atividade.Passear), new Rotina(20, Atividade.Casa) },
            Falas = new[]
            {
                "Ah, mocinha... sente aqui um pouco. O sol da praça faz bem para os ossos.",
                "Quando eu era jovem, essa vila era cheia de cultivadores. Hoje só restou o silêncio.",
                "Cuidado na mina, viu? Leve comida e volte antes do anoitecer.",
                "Coma direito, viu? Cultivador que pula refeição cai na primeira escada da mina.",
                "Esta praça já teve feira todo domingo. Cheiro de bolinho de arroz até no lago.",
                "A Mei Lin corre por aí o dia inteiro. Ela me lembra o meu menino.",
                "Quando o vento sopra da montanha, eu fecho a janela. Ele traz cheiro de enxofre.",
            },
            Segredos = new[]
            {
                "Meu filho também desceu a mina. Faz trinta anos. Disse que voltava antes do anoitecer.",
                "Às vezes, à noite, ouço a voz dele vindo de dentro do poço. Ninguém acredita em mim.",
                "Deixo bolinhos de arroz na beira do poço toda semana. E toda semana eles somem.",
            },
            HistoriaOculta = "O filho de Li Hua era discípulo do Grande Alquimista e sumiu na mina junto com ele. O poço da praça se liga aos túneis profundos.",
        },
        new DadosNpc
        {
            Id = "zhang_wei", Nome = "Zhang Wei", Titulo = "Ferreiro", Papel = PapelNpc.Morador,
            Aparencia = new Aparencia { Roupa = C(90, 70, 56), Barra = C(150, 120, 90), Faixa = C(50, 36, 28), Cabelo = C(30, 24, 22), Pele = PeleMorena, Penteado = Penteado.Careca, Barba = false },
            PontoTrabalho = new Vector2(-1.4f, 7.6f),
            Rotina = new[] { new Rotina(0, Atividade.Casa), new Rotina(7, Atividade.Trabalhar), new Rotina(18, Atividade.Passear), new Rotina(21, Atividade.Casa) },
            Falas = new[]
            {
                "Ferramenta boa é ferramenta cuidada. Essa sua picareta já viu dias melhores.",
                "Traga minério da mina. Um dia eu forjo algo que preste para você.",
                "Calor de forja e cheiro de carvão. Melhor coisa do mundo.",
                "Martelo leve, mão firme. Martelo pesado, mão mais firme ainda.",
                "Ferro Estelar é teimoso. Precisa de três esquentadas antes de aceitar a forma.",
                "Já fiz arado, panela, dobradiça... espada, só uma. E não gosto de falar dela.",
                "Ferramenta lascada não se joga fora. Todo metal volta para a forja.",
            },
            Segredos = new[]
            {
                "Meu martelo foi forjado com uma pedra que caiu do céu. Perto da mina, ele... sussurra.",
                "Ontem ele sussurrou um nome. \"Bai\". Não conheço nenhum Bai.",
                "O metal da mina responde ao Qi. Se você cultiva, talvez consiga ouvir também.",
            },
            HistoriaOculta = "O martelo de meteorito de Zhang Wei é um fragmento do caldeirão da antiga seita; ele ecoa o nome do Mestre (Bai) e reage ao selo.",
        },
        new DadosNpc
        {
            Id = "chen_bo", Nome = "Chen Bo", Titulo = "Pescador", Papel = PapelNpc.Morador,
            Aparencia = new Aparencia { Roupa = C(60, 100, 140), Barra = C(180, 200, 220), Faixa = C(40, 60, 80), Cabelo = C(30, 26, 24), Pele = PeleMorena, Penteado = Penteado.ChapeuPalha },
            PontoTrabalho = new Vector2(-41.5f, -20.2f),
            Rotina = new[] { new Rotina(0, Atividade.Casa), new Rotina(6, Atividade.Trabalhar), new Rotina(17, Atividade.Passear), new Rotina(20, Atividade.Casa) },
            Falas = new[]
            {
                "Shhh... vai espantar os peixes.",
                "O lago está calmo hoje. Calmo demais.",
                "Pesca é paciência. Igual a meditar, dizem os cultivadores.",
                "Carpa prateada de manhã, bagre à noite. O lago tem horário, igual gente.",
                "Linha esticada demais arrebenta. Solte um pouco quando o peixe puxar.",
                "Já ouvi falar de um koi que brilha como Qi. Um em cem mordidas, se tanto.",
                "O silêncio do lago ensina mais que muito livro do Liu Yang. Não conte para ele que eu disse isso.",
            },
            Segredos = new[]
            {
                "Semana passada pesquei um peixe que brilhava por dentro. Soltei. Ele me olhou como gente.",
                "O lago não tem fundo. Já desci uma corda de cem braças e ela voltou molhada de... água quente.",
                "Acho que o lago e a mina são a mesma coisa, só que por baixo.",
            },
            HistoriaOculta = "O lago é alimentado pelas fontes termais do coração da mina; criaturas tocadas pelo Qi do selo sobem por ele.",
        },
        new DadosNpc
        {
            Id = "mei_lin", Nome = "Mei Lin", Titulo = "Menina", Papel = PapelNpc.Morador,
            Aparencia = new Aparencia { Roupa = C(232, 130, 150), Barra = C(255, 220, 230), Faixa = C(180, 60, 90), Cabelo = C(40, 28, 24), Pele = PeleClara, Penteado = Penteado.CoqueDuplo, Mulher = true },
            PontoTrabalho = new Vector2(6.5f, 12.8f),
            Rotina = new[] { new Rotina(0, Atividade.Casa), new Rotina(8, Atividade.Passear), new Rotina(19, Atividade.Casa) },
            Falas = new[]
            {
                "Oi! Você é a moça que foi na mina? Uau! Tinha monstro?",
                "Quando eu crescer vou ser cultivadora e voar numa espada!",
                "Brinca de pega-pega comigo? Não? Tá bom...",
                "Sabia que a vovó Li Hua faz o melhor bolinho de arroz do mundo? Ela me dá um se eu varrer a praça.",
                "Eu vi um cervo na Floresta! Ele me olhou e saiu pulando. Era tão bonito!",
                "Quando eu for cultivadora, vou ter uma escola só minha. A Escola da Mei Lin!",
                "O seu Wang Fu disse que me dá uma Pedra Espiritual se eu parar de fazer perguntas. Por quê?",
            },
            Segredos = new[]
            {
                "Promete não contar? À noite, umas luzinhas dançam em volta do poço.",
                "Desenhei um mapa da vila. Tem uma porta escondida atrás da casa do erudito!",
                "As luzinhas cantam. Uma delas disse que está com fome. Eu levo bolinho pra ela.",
            },
            HistoriaOculta = "As luzes do poço são espíritos dos discípulos perdidos; Mei Lin consegue vê-los por ter uma raiz espiritual rara. A porta escondida leva à antiga biblioteca da seita.",
        },
        new DadosNpc
        {
            Id = "liu_yang", Nome = "Liu Yang", Titulo = "Erudito", Papel = PapelNpc.Morador,
            Aparencia = new Aparencia { Roupa = C(70, 120, 90), Barra = C(220, 230, 200), Faixa = C(40, 70, 50), Cabelo = C(26, 22, 20), Pele = PeleClara, Penteado = Penteado.Longo },
            PontoTrabalho = new Vector2(0.5f, 19.4f), OlharTrabalho = Vector2.up,
            Rotina = new[] { new Rotina(0, Atividade.Casa), new Rotina(9, Atividade.Trabalhar), new Rotina(17, Atividade.Passear), new Rotina(21, Atividade.Casa) },
            Falas = new[]
            {
                "Estou escrevendo a história desta vila. Coisa séria, não é conto de vovó.",
                "Antigamente aqui havia uma seita inteira de alquimistas. Os registros dizem que eles... partiram.",
                "Você lê? Os clássicos dizem que o Qi flui como água: força demais e a represa rompe.",
                "Tinta, papel e paciência: os três tesouros do escriba.",
                "Os registros falam de cinco alquimistas que desenharam um círculo enorme. Para quê, eles não dizem.",
                "Um clássico diz: quem planta de manhã e medita à noite nunca passa fome, nem de corpo nem de espírito.",
                "Se encontrar textos antigos na mina, traga para mim. Prometo não rasgar nenhum.",
            },
            Segredos = new[]
            {
                "Há páginas arrancadas no livro da vila. Todas sobre o mesmo homem: o \"Grande Alquimista\".",
                "Quem arrancou as páginas escreveu na margem: \"para que ninguém o siga\".",
                "Achei um pedaço de uma página no fundo de uma gaveta. Fala de um caldeirão e de um selo sob a montanha.",
            },
            HistoriaOculta = "Liu Yang é descendente do escriba da seita. As páginas foram arrancadas pelo próprio Mestre, para que ninguém seguisse o Grande Alquimista para dentro do selo.",
        },
        new DadosNpc
        {
            Id = "zhao_xiu", Nome = "Zhao Xiu", Titulo = "Fazendeira", Papel = PapelNpc.Morador,
            Aparencia = new Aparencia { Roupa = C(150, 160, 70), Barra = C(230, 220, 160), Faixa = C(100, 80, 40), Cabelo = C(50, 34, 24), Pele = PeleMorena, Penteado = Penteado.ChapeuPalha, Mulher = true },
            PontoTrabalho = new Vector2(-30f, 14.5f),
            Rotina = new[] { new Rotina(0, Atividade.Casa), new Rotina(6, Atividade.Trabalhar), new Rotina(12, Atividade.Passear), new Rotina(18, Atividade.Casa) },
            Falas = new[]
            {
                "Bom dia, vizinha! Como vai a sua fazenda? Regue todo dia, viu?",
                "Ginseng gosta de paciência. E de água. Muita água.",
                "Se precisar de dica de plantio, é só chamar a Zhao!",
                "Terra arada e regada é meia colheita. A outra metade é esperar.",
                "O Lingzhi Púrpura é manhoso: demora, mas vale cada dia.",
                "Se uma planta murchar, não desanime. Até eu perco algumas por estação.",
                "As plantas da mina pedem água com Qi. A terra comum não basta para elas.",
            },
            Segredos = new[]
            {
                "Tem um canto do meu campo onde nada nasce. Nada. Nem mato.",
                "Cavei lá uma vez. Achei uma placa de pedra com runas que esquentavam a mão.",
                "Enterrei de volta. Desde então sonho com um caldeirão fervendo debaixo da terra.",
            },
            HistoriaOculta = "No campo de Zhao Xiu está enterrada uma das pedras-âncora do selo; a terra morta é o Qi sendo drenado para mantê-lo.",
        },
    };

    // O mestre da escola não mora na vila: fica no salão, na cena Floresta
    // (PovoarVila). Trabalha o tempo todo, então nunca precisa das ruas.
    public static readonly DadosNpc MestreEspada = new DadosNpc
    {
        Id = "yun_feng", Nome = "Yun Feng", Titulo = "Mestra da Espada", Papel = PapelNpc.MestreEscola, Escola = EscolaMarcial.Espada,
        Aparencia = new Aparencia { Roupa = C(226, 228, 224), Barra = C(52, 84, 136), Faixa = C(36, 46, 76), Cabelo = C(128, 130, 140), Pele = PeleClara, Penteado = Penteado.Coque, Mulher = true, Espada = true },
        PontoTrabalho = new Vector2(310f, 310.6f), OlharTrabalho = Vector2.down,
        Rotina = new[] { new Rotina(0, Atividade.Trabalhar) },
        Apresentacao = new[]
        {
            "Então alguém ainda sobe até aqui. Sou Yun Feng, a última mestra desta escola.",
            "Vejo uma espada na sua mão, mas você a segura como quem segura uma enxada.",
            "O Caminho da Espada não começa na lâmina. Começa no passo, na respiração e na paciência.",
            "Se quiser seguir a espada, é comigo. Mas saiba: quem anda o Caminho da Espada larga o escudo.",
            "Menos vida, menos Qi guardado, e golpes que nenhuma outra escola alcança.",
        },
        Falas = new[]
        {
            "Mil golpes no boneco valem mais que um golpe de sorte na mina. Treine antes de o sol subir.",
            "A lâmina segue o Qi e o Qi segue a intenção. Sem intenção, sua espada é só ferro afiado.",
            "Quem corre atrás da força tropeça nela. Ande o Caminho da Espada um passo por dia.",
            "Os bichos da mata não são seus inimigos. Uma espada que corta sem motivo já perdeu o Caminho.",
            "Sente-se nas almofadas e medite antes de empunhar. Uma mente parada vê o golpe antes que ele nasça.",
            "Uma espada guardada também é uma espada. Saber quando não cortar é metade do Caminho.",
            "O vento nas árvores rosa avisa quem se aproxima. Eu ouvi você subir a trilha.",
        },
        Segredos = new[]
        {
            "Esta escola não nasceu para vencer torneios. Nasceu para guardar a montanha.",
            "Vi a seita descer a mina com o Grande Alquimista. Os outros voltaram. Ele, nem morto.",
            "Existe uma técnica que não ensino a ninguém: a que corta selos. Reze para nunca precisar dela.",
        },
        HistoriaOculta = "Foi espadachim da guarda da Seita do Caldeirão Celeste. Ficou na escola esperando alguém capaz de herdar a técnica que corta o selo da montanha, e teme que esse dia chegue.",
    };

    // Escola do Corpo: o velho lutador que tomou conta da barraca abandonada
    // da praça (lado leste). Fica ali o dia todo; à noite também (dorme lá).
    public static readonly Vector2 BarracaCorpo = new Vector2(10.4f, 18.0f);

    public static readonly DadosNpc MestreCorpo = new DadosNpc
    {
        Id = "tie_shan", Nome = "Tie Shan", Titulo = "Mestre do Punho", Papel = PapelNpc.MestreEscola, Escola = EscolaMarcial.Corpo,
        Aparencia = new Aparencia { Roupa = C(150, 92, 52), Barra = C(214, 132, 52), Faixa = C(70, 44, 30), Cabelo = C(168, 168, 162), Pele = PeleMorena, Penteado = Penteado.Careca, Barba = true },
        PontoTrabalho = BarracaCorpo, OlharTrabalho = Vector2.down,
        Rotina = new[] { new Rotina(0, Atividade.Trabalhar) },
        Apresentacao = new[]
        {
            "Hã? Gente da fazenda olhando para os meus punhos. Sou Tie Shan. Esta barraca agora é minha escola.",
            "Espada quebra, cajado racha. O corpo, se for bem forjado, só fica mais duro.",
            "Na Escola do Corpo não se gasta Qi para bater: gasta-se fôlego. Quem treina comigo aguenta mais.",
            "Se quiser aprender, já sabe onde me achar.",
        },
        Falas = new[]
        {
            "Soco, soco, chute. Repete até as pernas pararem de reclamar.",
            "Fôlego é tudo. Quem cansa primeiro, cai primeiro.",
            "Os mineiros riam de mim. Hoje carregam as pedras que eu quebro com a mão.",
            "Pele de ferro não nasce pronta: nasce de mil pancadas.",
            "Um bom chute empurra o problema para longe. Literalmente.",
            "Alongue antes de bater. Músculo frio é músculo rasgado.",
            "Comida, sono e soco. Nessa ordem.",
        },
        Segredos = new[]
        {
            "Já fui guarda da seita, como a espadachim da mata. Ela ficou com a lâmina; eu fiquei com as cicatrizes.",
            "Quando a montanha tremeu, segurei a porta da mina com as costas para os outros saírem.",
            "O Grande Alquimista me pediu para não seguir ninguém lá para baixo. Até hoje não sei se obedeci por medo ou por respeito.",
        },
        HistoriaOculta = "Guarda da Seita do Caldeirão Celeste que segurou a entrada da mina no dia do selamento. Quebrou o corpo e o reconstruiu com as técnicas do Corpo de Ferro; sente culpa por não ter descido atrás do Grande Alquimista.",
    };

    // Escola dos Cinco Elementos: o templo entre os pinheiros, logo ao norte do
    // acampamento de pesca do lago (o velho encapuzado fica na frente dele).
    public static readonly Vector2 TemploElementos = new Vector2(-35.4f, -12.4f);

    public static readonly DadosNpc MestreElementos = new DadosNpc
    {
        Id = "lan_yue", Nome = "Lan Yue", Titulo = "Mestre dos Cinco Elementos", Papel = PapelNpc.MestreEscola, Escola = EscolaMarcial.Elementos,
        Aparencia = new Aparencia { Roupa = C(40, 96, 104), Barra = C(214, 178, 82), Faixa = C(200, 160, 60), Cabelo = C(236, 236, 232), Pele = PeleClara, Penteado = Penteado.Longo, Cajado = true },
        PontoTrabalho = TemploElementos + new Vector2(0f, -0.6f), OlharTrabalho = Vector2.down,
        Rotina = new[] { new Rotina(0, Atividade.Trabalhar) },
        Apresentacao = new[]
        {
            "A água do lago me contou que você viria. Sou Lan Yue, guardião deste templo.",
            "Terra, metal, água, madeira e fogo. Um gera o outro, e o ciclo nunca para.",
            "Quem segue os Cinco Elementos luta de longe, com um cajado e paciência.",
            "Use os elementos na ordem do ciclo e a fênix do fogo descerá mais forte.",
        },
        Falas = new[]
        {
            "A terra gera o metal, o metal condensa a água, a água nutre a madeira e a madeira alimenta o fogo.",
            "Não lute de perto. Um cajado não é uma espada.",
            "Quando estiver queimando, chame a água. Ela sempre atende.",
            "As raízes seguram o inimigo e devolvem a vida para quem as chamou.",
            "O fogo vem por último. Ele só chega forte se os outros abrirem caminho.",
            "O metal nasce dentro da terra, como os minérios da mina. Tudo está no ciclo.",
            "A madeira cresce em silêncio. Seja paciente como ela.",
        },
        Segredos = new[]
        {
            "O selo da montanha foi feito com os cinco elementos. Eu desenhei o círculo de madeira.",
            "O velho encapuzado do lago e eu não nos falamos há vinte anos. Ele sabe por quê.",
            "Se o selo romper, o fogo vem primeiro. Por isso guardo a fênix comigo.",
        },
        HistoriaOculta = "Um dos cinco alquimistas que desenharam o círculo do selo. Construiu o templo ao lado do lago para vigiar a nascente que alimenta a montanha, e brigou com o ancião por ele ter deixado o Grande Alquimista descer sozinho.",
    };
}
