using System;
using UnityEngine;

// As 3 escolas de técnicas (decididas em 12/11). A jogadora entra em UMA, para
// sempre, conversando com o mestre dela:
//  - Corpo (Tie Shan, Salão do Punho de Ferro na Montanha de Ferro): soco e chute, sem
//    equipamento; as técnicas gastam ESTAMINA.
//  - Espada (Yun Feng, escola da Floresta): canhão de vidro — menos vida e Qi,
//    muito mais dano; técnicas gastam Qi.
//  - Cinco Elementos (Lan Yue, Templo do Grande Ciclo no Lago da Lua Azul): maga de cajado,
//    clique = tirinho; uma técnica por elemento, gastam Qi.
// Cada escola tem 5 técnicas nas teclas Z X C V B (B = a mais forte), compradas
// do mestre com Pedras Espirituais e um reino mínimo. Os tomos que caem na mina
// só ensinam a cultivar o Qi; as técnicas só vêm das escolas.
// Guardado no save (EstadoMundo: escola + tecnicas).
public enum EscolaMarcial { Nenhuma, Corpo, Espada, Elementos }

public class TecnicaInfo
{
    public string Tecla, Nome, Descricao;
    public int Preco, Reino;
    public int Custo;          // estamina (Corpo) ou Qi (as outras)
    public float Recarga;      // segundos
    public string Dano;        // texto para a janela (ex.: "180%")
}

public static class Escolas
{
    public const int Quantidade = 5;
    public static readonly string[] Teclas = { "Z", "X", "C", "V", "B" };

    public static EscolaMarcial Atual { get; private set; }
    private static int aprendidas;   // um bit por técnica (Z = bit 0 ... B = bit 4)

    public static event Action OnMudou;

    public static bool TemEscola => Atual != EscolaMarcial.Nenhuma;
    public static bool Aprendeu(int i) => (aprendidas & (1 << i)) != 0;
    public static int Mascara => aprendidas;
    public static bool GastaEstamina => Atual == EscolaMarcial.Corpo;

    // ------------------------------------------------------------------
    // Modificadores de cada escola
    // ------------------------------------------------------------------

    // Espada = canhão de vidro. Corpo aguenta mais estamina (é o que ela gasta).
    public static float MultDano => Atual == EscolaMarcial.Espada ? 1.4f : 1f;
    public static float MultVida => Atual == EscolaMarcial.Espada ? 0.8f : 1f;
    public static float MultQi => Atual == EscolaMarcial.Espada ? 0.85f : 1f;
    public static float MultEstamina => Atual == EscolaMarcial.Corpo ? 1.2f : 1f;

    // Cor da arma (punhos, espada e cajado) por reino: no Houtian vai do aço quase
    // sem cor (reino 1) ao azul mais forte (reino 5). Docs/Escolas/gerador/armas.js.
    private static readonly Color[] CoresArma =
    {
        new Color32(200, 210, 222, 255),
        new Color32(185, 205, 225, 255),
        new Color32(150, 195, 240, 255),
        new Color32(110, 180, 255, 255),
        new Color32(70, 155, 255, 255),
        new Color32(40, 130, 255, 255),
    };
    public static Color CorArma => CoresArma[Mathf.Clamp(Cultivo.Reino, 0, CoresArma.Length - 1)];

    // ------------------------------------------------------------------
    // Dados das técnicas
    // ------------------------------------------------------------------

    public static string Nome(EscolaMarcial e) => e switch
    {
        EscolaMarcial.Corpo => "Escola do Corpo",
        EscolaMarcial.Espada => "Escola da Espada",
        EscolaMarcial.Elementos => "Escola dos Cinco Elementos",
        _ => "Sem escola",
    };

    public static string Resumo(EscolaMarcial e) => e switch
    {
        EscolaMarcial.Corpo => "Punhos e pernas, sem arma. As técnicas gastam estamina, não Qi. +20% de estamina.",
        EscolaMarcial.Espada => "Canhão de vidro: -20% de vida e -15% de Qi, mas +40% de dano em tudo.",
        EscolaMarcial.Elementos => "Cajado: o clique solta um tirinho de Qi. Uma técnica por elemento; usadas na ordem, a Fênix fica mais forte.",
        _ => "",
    };

    // Preço e reino de cada tecla (iguais nas 3 escolas): 50/150/300/700/1500 pedras, reinos 1 a 5.
    private static readonly int[] Precos = { 50, 150, 300, 700, 1500 };

    private static readonly TecnicaInfo[] Corpo =
    {
        T("Z", "Punho Trovejante", "Avança 2 passos num soco que estoura em trovão.", 15, 3f, "180%"),
        T("X", "Chute Giratório", "Gira com a perna esticada: acerta todos em volta e empurra para longe.", 20, 6f, "150%"),
        T("C", "Palma da Montanha", "Onda de choque em cone à frente; quem for pego fica tonto 1 s.", 25, 9f, "220%"),
        T("V", "Corpo de Ferro", "Por 4 s: metade do dano, golpes não interrompem e 30% volta para o bicho.", 30, 18f, "—"),
        T("B", "Cem Punhos do Dragão", "2,5 s de socos sem parar (sem sair do lugar) e um chute final que lança o bicho.", 60, 45f, "~900%"),
    };

    private static readonly TecnicaInfo[] Espada =
    {
        T("Z", "Espada Voadora", "A espada sai da mão e segue o mouse, cortando o que tocar. Z de novo e ela volta. Gasta Qi enquanto voa.", 4, 2f, "80%/corte"),
        T("X", "Corte Lua Crescente", "Uma lua de Qi voa 6 passos na direção do mouse e atravessa todos.", 12, 4f, "200%"),
        T("C", "Passo Relâmpago", "Some e aparece 4 passos à frente, sem levar dano, cortando quem estava no caminho.", 15, 7f, "250%"),
        T("V", "Chuva de Espadas", "12 espadas caem do céu no círculo marcado no mouse.", 30, 14f, "600%"),
        T("B", "Espada que Corta o Céu", "Carrega 1,2 s sem se mexer e solta um corte em linha de 10 passos.", 50, 60f, "1500%"),
    };

    private static readonly TecnicaInfo[] Elementos =
    {
        T("Z", "Terra: Espinhos da Terra", "Linha de espinhos até o mouse; quem for furado anda devagar.", 8, 4f, "160%"),
        T("X", "Metal: Lâminas de Metal", "5 lâminas em leque na direção do mouse.", 10, 5f, "5x60%"),
        T("C", "Água: Onda", "Onda em cone que empurra, deixa lento 2 s e apaga a queimadura dela.", 12, 7f, "140%"),
        T("V", "Madeira: Raízes", "Raízes prendem 2,5 s quem estiver no círculo (chefes só ficam lentos) e curam você.", 18, 12f, "50%/s"),
        T("B", "Fogo: Fênix do Grande Ciclo", "Uma fênix cai na marca e explode em fogo. Se Z, X, C e V vierem antes, na ordem, o dano é x1,6.", 40, 40f, "900%"),
    };

    private static TecnicaInfo T(string tecla, string nome, string desc, int custo, float recarga, string dano)
    {
        int i = Array.IndexOf(Teclas, tecla);
        return new TecnicaInfo { Tecla = tecla, Nome = nome, Descricao = desc, Custo = custo, Recarga = recarga, Dano = dano, Preco = Precos[i], Reino = i + 1 };
    }

    public static TecnicaInfo[] Tecnicas(EscolaMarcial e) => e switch
    {
        EscolaMarcial.Corpo => Corpo,
        EscolaMarcial.Espada => Espada,
        EscolaMarcial.Elementos => Elementos,
        _ => null,
    };

    public static TecnicaInfo Tecnica(int i) => Tecnicas(Atual)?[i];

    // ------------------------------------------------------------------
    // Entrar, aprender, save
    // ------------------------------------------------------------------

    // Entrar numa escola é para sempre (a janela pergunta duas vezes). O F10 usa
    // "forcar" para trocar de escola nos testes.
    public static bool Entrar(EscolaMarcial e, bool forcar = false)
    {
        if (e == EscolaMarcial.Nenhuma) return false;
        if (TemEscola && !forcar) return false;
        if (Atual != e) aprendidas = 0;
        Atual = e;
        AoMudar();
        return true;
    }

    // Só para teste (F10): volta a não ter escola.
    public static void Sair()
    {
        Atual = EscolaMarcial.Nenhuma;
        aprendidas = 0;
        AoMudar();
    }

    // Por que a técnica i ainda não pode ser comprada ("" = pode).
    public static string Impedimento(int i)
    {
        TecnicaInfo t = Tecnica(i);
        if (t == null) return "Sem escola";
        if (Aprendeu(i)) return "Aprendida";
        if (Cultivo.Reino < t.Reino) return $"Exige reino {t.Reino}";
        if (Dinheiro.Pedras < t.Preco) return "Pedras insuficientes";
        return "";
    }

    public static bool Comprar(int i)
    {
        if (Impedimento(i) != "") return false;
        if (!Dinheiro.Gastar(Tecnica(i).Preco)) return false;
        aprendidas |= 1 << i;
        AoMudar();
        return true;
    }

    public static void AprenderTodas()
    {
        if (!TemEscola) return;
        aprendidas = (1 << Quantidade) - 1;
        AoMudar();
    }

    public static void Carregar(int escola, int mascara)
    {
        Atual = Enum.IsDefined(typeof(EscolaMarcial), escola) ? (EscolaMarcial)escola : EscolaMarcial.Nenhuma;
        aprendidas = Atual == EscolaMarcial.Nenhuma ? 0 : mascara;
        OnMudou?.Invoke();
    }

    public static void Resetar() => Carregar(0, 0);

    // Vida, Qi e estamina máximos mudam com a escola: reaplica o cultivo.
    private static void AoMudar()
    {
        Cultivo.AplicarNoJogador(UnityEngine.Object.FindAnyObjectByType<PlayerHealth>(), false);
        OnMudou?.Invoke();
    }
}
