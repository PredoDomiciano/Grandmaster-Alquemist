using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Placa que se lê com E: perto dela aparece a teclinha, e a leitura abre a mesma
// caixa de diálogo dos moradores. O id diz qual texto mostrar. As placas são
// colocadas nas cenas pelo Editor/CarinhoNasCenas (saídas da vila, escola da
// Floresta e portal da pedreira).
public class PlacaInformativa : MonoBehaviour
{
    private const float Alcance = 2.1f;

    public string id;

    private class Texto
    {
        public string Titulo, Subtitulo;
        public string[] Falas;
    }

    private static readonly Dictionary<string, Texto> Textos = new Dictionary<string, Texto>
    {
        ["floresta"] = new Texto
        {
            Titulo = "Floresta", Subtitulo = "Ao norte da vila",
            Falas = new[]
            {
                "Siga a trilha das cerejeiras. Lebres e cervos vivem em paz na mata e só atacam quem os fere.",
                "No fim da trilha fica a Escola da Espada. A mestra Yun Feng recebe quem já sabe cultivar o Qi.",
            },
        },
        ["pedreira"] = new Texto
        {
            Titulo = "Pedreira", Subtitulo = "A leste da vila",
            Falas = new[]
            {
                "Muita rocha para quebrar com a picareta, e nenhum monstro por perto.",
                "No fundo da pedreira está o portal da mina. Lá dentro os monstros atacam: leve a espada e cuide da sua vida.",
            },
        },
        ["montanha"] = new Texto
        {
            Titulo = "Montanha de Ferro", Subtitulo = "Ao sul da vila",
            Falas = new[]
            {
                "A estrada segue entre os paredões até o pátio de treino do Salão do Punho de Ferro.",
                "Ali fica a Escola do Corpo. O mestre Tie Shan ensina a lutar com os punhos, gastando estamina.",
            },
        },
        ["lago"] = new Texto
        {
            Titulo = "Lago da Lua Azul", Subtitulo = "A oeste da vila",
            Falas = new[]
            {
                "É neste lago que nasce o rio da vila. Traga a vara: dá para pescar na margem.",
                "O Templo do Grande Ciclo é a Escola dos Cinco Elementos. O mestre Lan Yue ensina as técnicas do cajado.",
            },
        },
        ["escola_espada"] = new Texto
        {
            Titulo = "Escola da Espada", Subtitulo = "Pavilhão da Espada Celeste",
            Falas = new[]
            {
                "Passe pelo portão e entre no pavilhão para falar com a mestra Yun Feng.",
                "Escolha com calma: quem entra em uma escola fica nela para sempre.",
            },
        },
        ["masmorra"] = new Texto
        {
            Titulo = "Portal da Mina", Subtitulo = "100 andares",
            Falas = new[]
            {
                "A mina muda a cada entrada. Há um guardião a cada 10 andares, e os monstros ficam mais fortes lá embaixo.",
                "A cada 5 andares você ganha um ponto de partida para voltar depois.",
            },
        },
    };

    private Transform jogadora;
    private AvisoTecla aviso;

    public bool Perto { get; private set; }
    public string[] Falas => Textos.TryGetValue(id ?? "", out Texto t) ? t.Falas : new string[0];

    private void Start()
    {
        Player p = FindAnyObjectByType<Player>();
        if (p != null) jogadora = p.transform;
        SpriteRenderer desenho = GetComponentInChildren<SpriteRenderer>();
        aviso = AvisoTecla.Criar(transform, desenho.bounds.max.y - transform.position.y + 0.15f);
    }

    private void Update()
    {
        // A distância é dos pés dela (1 unidade abaixo do meio do corpo) até a base da placa.
        Perto = jogadora != null && Vector2.Distance((Vector2)jogadora.position + Vector2.down, transform.position) < Alcance
                && !DialogoNpc.Aberto && !NpcVila.InteracaoDisponivel && Time.timeScale > 0f;
        aviso.Mostrar(Perto);
        if (Perto && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Ler();
    }

    public void Ler()
    {
        if (Textos.TryGetValue(id ?? "", out Texto t)) DialogoNpc.Abrir(t.Titulo, t.Subtitulo, new List<string>(t.Falas), null);
    }
}
