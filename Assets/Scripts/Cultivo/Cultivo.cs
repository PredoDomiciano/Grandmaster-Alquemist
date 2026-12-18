using System;
using UnityEngine;

// Caminho de cultivo do personagem. Começa como Humano Comum e só aprende a
// cultivar estudando um Tomo de Cultivo Simples (cai dos inimigos da
// masmorra). Daí em diante, meditando, junta Qi de cultivo e, ao encher a
// barra, avança uma camada. Os 5 reinos do Houtian têm 9 camadas cada, e a
// mina tem um reino a cada 20 andares:
//
//   nível 0       Humano Comum
//   nível 1..9    Condensação de Qi          (andares 1-20)
//   nível 10..18  Condensação de Sangue      (21-40)
//   nível 19..27  Transformação de Tendões   (41-60)
//   nível 28..36  Forjamento de Ossos        (61-80)
//   nível 37..45  Abertura de Meridianos     (81-100) -> auge do Houtian
//
// Poder: aprender a cultivar deixa 45% mais forte; cada camada, +6%; cada
// reino novo, x1,5. O poder multiplica o dano, a vida, a estamina e o Qi
// máximos; a Fundação (Fundacao.cs) multiplica por cima.
//
// Romper para um reino novo (9ª camada -> 1ª do próximo) custa muito Qi,
// exige ter vencido o guardião que fecha a faixa (andar 20, 40, 60, 80) e
// não é automático: com a barra cheia, a jogadora oferece um minério e uma
// planta da faixa, ou uma pílula de avanço, na JanelaRompimento.
//
// O estado é estático (passa entre cenas sozinho) e vai para o jogo.json
// pelo EstadoMundo.
public static class Cultivo
{
    public const int CamadasPorReino = 9;
    public const int NivelMaximo = 45;
    public const int ReinoMaximo = 5;

    private const float BonusDespertar = 1.45f;
    private const float BonusCamada = 1.06f;
    private const float BonusReino = 1.5f;

    public static readonly string[] NomesReinos =
    {
        "Humano Comum",
        "Condensação de Qi",
        "Condensação de Sangue",
        "Transformação de Tendões",
        "Forjamento de Ossos",
        "Abertura de Meridianos",
    };

    // Andar cujo desafio (chefe + inimigos) precisa estar vencido para
    // entrar em cada reino. Índice = reino de destino. Cada reino cobre uma
    // faixa de 20 andares: romper para o Sangue exige o guardião do andar 20,
    // para os Tendões o do 40, e assim por diante.
    private static readonly int[] AndarExigido = { 0, 0, 20, 40, 60, 80 };

    public static int AndarDoRompimento(int reinoDestino) =>
        reinoDestino >= 0 && reinoDestino < AndarExigido.Length ? AndarExigido[reinoDestino] : 0;

    // Cor de cada reino (aura e barra).
    public static readonly Color[] CoresReinos =
    {
        new Color32(220, 214, 196, 255),
        new Color32(120, 210, 170, 255),
        new Color32(235, 90, 90, 255),
        new Color32(255, 204, 90, 255),
        new Color32(226, 232, 250, 255),
        new Color32(170, 130, 255, 255),
    };

    public static int Nivel { get; private set; }
    public static float Qi { get; private set; }

    // Avisa barra e aura quando o Qi ou o nível mudam (o bool = houve avanço).
    public static event Action<bool> OnMudou;

    public static bool Cultivador => Nivel > 0;
    public static int Reino => Nivel == 0 ? 0 : (Nivel - 1) / CamadasPorReino + 1;
    public static int Camada => Nivel == 0 ? 0 : (Nivel - 1) % CamadasPorReino + 1;
    public static bool NoMaximo => Nivel >= NivelMaximo;
    public static string NomeReino => NomesReinos[Reino];
    public static Color CorReino => CoresReinos[Reino];

    // O próximo avanço é a passagem para outro reino?
    public static bool ProximoEhRompimento => Cultivador && !NoMaximo && Camada == CamadasPorReino;

    // Qi necessário para sair do nível atual: +22% por nível e o rompimento
    // de reino custa 5x. Com 45 níveis, os +35% de antes passavam de 80
    // milhões de Qi no auge; +22% deixa o nível 45 perto do que o nível 27
    // custava. Nos reinos altos o caminho é farmar núcleos na masmorra.
    public static float QiNecessario
    {
        get
        {
            float custo = 150f * Mathf.Pow(1.22f, Mathf.Max(0, Nivel - 1));
            if (ProximoEhRompimento) custo *= 5f;
            return Mathf.Round(custo);
        }
    }

    public static float Progresso => NoMaximo ? 1f : Mathf.Clamp01(Qi / QiNecessario);

    // Qi de cultivo por segundo meditando, antes dos modificadores.
    public static float QiPorSegundoBase => 3f * (1f + 0.05f * Nivel);

    // ------------------------------------------------------------------
    // Fadiga, ambiente e toxicidade (meditação)
    // ------------------------------------------------------------------

    // Segundos meditados sem lutar, dormir ou consumir um núcleo. Depois de
    // 2 min a meditação rende metade; depois de 5 min, um quarto.
    public static float Fadiga { get; private set; }

    public static float MultiplicadorFadiga => Fadiga < 120f ? 1f : Fadiga < 300f ? 0.5f : 0.25f;

    // Na masmorra o Qi do ambiente é mais denso: +3% por andar.
    public static float MultiplicadorAmbiente =>
        GerenciadorMasmorra.Instancia != null ? 1f + 0.03f * GerenciadorMasmorra.Instancia.AndarAtual : 1f;

    // Toxicidade atrapalha: com 100% a meditação rende metade.
    public static float MultiplicadorToxicidade(PlayerHealth vida) =>
        vida != null ? 1f - vida.Toxicity / 200f : 1f;

    public static float TaxaMeditacao(PlayerHealth vida) =>
        QiPorSegundoBase * MultiplicadorFadiga * MultiplicadorAmbiente * MultiplicadorToxicidade(vida) * MultiplicadorTeste;

    // F10 (Meditacao): Qi x100 na meditação e nos núcleos, para testar e
    // apresentar o jogo sem passar horas meditando. Não é salvo.
    public static float MultiplicadorTeste { get; private set; } = 1f;

    public static void AlternarModoTeste()
    {
        MultiplicadorTeste = MultiplicadorTeste > 1f ? 1f : 100f;
        AvisoTela.Mostrar(MultiplicadorTeste > 1f ? "Modo apresentação: Qi x100" : "Modo apresentação desligado",
            MultiplicadorTeste > 1f ? "Meditação e núcleos rendem 100 vezes mais. Desliga no menu de atalhos (F10)." : "O Qi volta ao normal.",
            TemaUI.Jade, 2.4f);
    }

    public static void RegistrarMeditacao(float segundos)
    {
        float antes = Fadiga;
        Fadiga += segundos;
        if (antes < 120f && Fadiga >= 120f)
        {
            AvisoTela.Mostrar("Mente cansada", "A meditação rende metade. Lute, durma ou consuma um núcleo.", TemaUI.CremeApagado, 3f);
        }
        else if (antes < 300f && Fadiga >= 300f)
        {
            AvisoTela.Mostrar("Mente exausta", "A meditação quase não rende mais.", TemaUI.VermelhoAviso, 3f);
        }
    }

    public static void ZerarFadiga() => Fadiga = 0f;

    // Barra cheia, mas falta cumprir o requisito do próximo reino.
    public static bool NaBarreira => ProximoEhRompimento && Qi >= QiNecessario && !RequisitoCumprido;

    // Barra cheia e guardião vencido: falta só oferecer os materiais.
    public static bool ProntoParaRomper => ProximoEhRompimento && Qi >= QiNecessario && RequisitoCumprido;

    // Reino de destino do próximo rompimento (0 se não há).
    public static int ReinoDestino => ProximoEhRompimento ? Reino + 1 : 0;

    public static bool RequisitoCumprido
    {
        get
        {
            if (!ProximoEhRompimento) return true;
            int andar = AndarDoRompimento(Reino + 1);
            return andar <= 0 || PersistenciaMasmorra.DesafioVencido(andar);
        }
    }

    public static string DescricaoRequisito =>
        !ProximoEhRompimento ? "" :
        RequisitoCumprido ? "Ofereça um minério e uma planta da faixa (aba Atributos ou M)"
                          : $"Vencer o guardião do andar {AndarDoRompimento(Reino + 1)} da masmorra";

    // ------------------------------------------------------------------
    // Poder
    // ------------------------------------------------------------------

    public static float Poder
    {
        get
        {
            if (Nivel == 0) return 1f;
            int saltosDeReino = Reino - 1;
            int camadas = Nivel - 1 - saltosDeReino;
            return BonusDespertar * Mathf.Pow(BonusCamada, camadas) * Mathf.Pow(BonusReino, saltosDeReino);
        }
    }

    public static float MultiplicadorAtaque => MultiplicadorAtaqueTotal;

    // ------------------------------------------------------------------
    // Estado
    // ------------------------------------------------------------------

    public static void Resetar()
    {
        Nivel = 0;
        Qi = 0f;
        avisouBarreira = false;
        Fundacao.Resetar();
        OnMudou?.Invoke(false);
    }

    public static void Carregar(int nivel, float qi)
    {
        Nivel = Mathf.Clamp(nivel, 0, NivelMaximo);
        Qi = Mathf.Max(0f, qi);
        avisouBarreira = false;
        OnMudou?.Invoke(false);
    }

    // Estudar o tomo: vira cultivador (Condensação de Qi, 1ª camada).
    public static bool AprenderCultivo()
    {
        if (Cultivador) return false;
        Nivel = 1;
        Qi = 0f;
        AplicarNoJogador(UnityEngine.Object.FindAnyObjectByType<PlayerHealth>(), true);
        AvisoTela.Mostrar("Você aprendeu a cultivar!",
            "Condensação de Qi, 1ª camada. Aperte M para meditar.", CorReino, 3.6f);
        OnMudou?.Invoke(true);
        return true;
    }

    private static bool avisouBarreira;

    // Soma Qi de cultivo. Ao encher a barra, avança uma camada (a sobra é
    // perdida, para cada avanço exigir meditação de verdade). Na barreira de
    // um reino, a barra fica cheia esperando o requisito.
    public static void AdicionarQi(float quantidade)
    {
        if (!Cultivador || NoMaximo || quantidade <= 0f) return;

        Qi = Mathf.Min(Qi + quantidade, QiNecessario);
        if (Qi < QiNecessario)
        {
            OnMudou?.Invoke(false);
            return;
        }

        // Passagem de reino: espera o guardião e, depois, os materiais.
        if (ProximoEhRompimento)
        {
            if (!avisouBarreira)
            {
                avisouBarreira = true;
                if (!RequisitoCumprido)
                {
                    AvisoTela.Mostrar("Barreira do reino",
                        $"Para romper para a {NomesReinos[Reino + 1]}: {DescricaoRequisito.ToLower()}.", TemaUI.VermelhoAviso, 3.6f);
                }
                else
                {
                    AvisoTela.Mostrar("Pronta para romper!",
                        $"Ofereça um minério e uma planta para entrar na {NomesReinos[Reino + 1]}: aba Atributos da mochila ou M.", TemaUI.Ouro, 3.6f);
                }
            }
            OnMudou?.Invoke(false);
            return;
        }

        Nivel++;
        Qi = 0f;
        avisouBarreira = false;
        AplicarNoJogador(UnityEngine.Object.FindAnyObjectByType<PlayerHealth>(), true);
        AvisarAvanco(false);
        OnMudou?.Invoke(true);
    }

    // O portão do reino não cedeu (MinigameRompimento): parte do Qi da barreira se dispersa.
    public static void PerderQi(float fracao)
    {
        if (!Cultivador || NoMaximo || fracao <= 0f) return;
        Qi = Mathf.Max(0f, Qi - QiNecessario * fracao);
        avisouBarreira = false;
        OnMudou?.Invoke(false);
    }

    // Romper para o próximo reino com o que a jogadora ofereceu (categorias
    // 0 = baixo ... 3 = supremo; poderPilula = 0 quando foi cru). A escolha
    // fica gravada na Fundação para sempre.
    public static bool Romper(CategoriaMaterial minerio, CategoriaMaterial planta, float poderPilula)
    {
        if (!ProntoParaRomper) return false;

        int destino = Reino + 1;
        Fundacao.Registrar(destino, minerio, planta, poderPilula);
        Nivel++;
        Qi = 0f;
        avisouBarreira = false;
        AplicarNoJogador(UnityEngine.Object.FindAnyObjectByType<PlayerHealth>(), true);
        AvisarAvanco(true);
        OnMudou?.Invoke(true);
        return true;
    }

    // Passa o poder e a Fundação para os máximos do jogador. "curar" enche
    // tudo (usado no avanço de camada).
    public static void AplicarNoJogador(PlayerHealth vida, bool curar)
    {
        if (vida == null) return;
        float poder = Poder;
        // A escola também mexe: a da Espada tem menos vida e Qi; a do Corpo, mais estamina.
        vida.AplicarBonusCultivo(poder * Fundacao.MultCorpo * Escolas.MultVida, Fundacao.MultCorpo * Escolas.MultEstamina,
            poder * Fundacao.MultQi * Escolas.MultQi, curar);
    }

    // Dano: o poder do reino vezes o que as pílulas de avanço somaram (e +40% na escola da Espada).
    public static float MultiplicadorAtaqueTotal => Poder * Fundacao.MultPoder * Escolas.MultDano;

    public static string DescricaoNivel()
    {
        if (Nivel == 0) return NomeReino;
        return $"{NomeReino} · {Camada}ª camada";
    }

    private static void AvisarAvanco(bool novoReino)
    {
        if (novoReino)
        {
            EntradaFundacao ultima = Fundacao.Ultima;
            if (ultima != null && ultima.Celestial)
            {
                AvisoTela.Mostrar("Fundação Celestial!",
                    $"Dois tesouros supremos: você rompeu para a {NomeReino} com uma fundação perfeita.", TemaUI.Ouro, 4.4f);
            }
            else
            {
                string fundacao = ultima != null ? $" Fundação: {ultima.Descricao}." : "";
                AvisoTela.Mostrar("Avanço de Reino!", $"Você rompeu para: {NomeReino}, 1ª camada.{fundacao}", CorReino, 3.8f);
            }
        }
        else if (NoMaximo)
        {
            AvisoTela.Mostrar("Auge do Houtian!", $"Você chegou à 9ª camada da {NomeReino}. O Xiantian ainda não se abre.", CorReino, 3.6f);
        }
        else
        {
            AvisoTela.Mostrar("Avanço!", $"{NomeReino}, {Camada}ª camada.", CorReino);
        }
    }

    // ------------------------------------------------------------------
    // Cena
    // ------------------------------------------------------------------

    // Chamado pelo EstadoMundo a cada cena carregada, antes de restaurar a
    // vida (senão a vida guardada seria cortada no máximo sem bônus).
    public static void PrepararCena()
    {
        GameObject jogador = GameObject.FindGameObjectWithTag("Player");
        if (jogador == null) return;

        if (jogador.GetComponent<Meditacao>() == null) jogador.AddComponent<Meditacao>();
        if (jogador.GetComponent<EspadaVoadora>() == null) jogador.AddComponent<EspadaVoadora>();
        if (jogador.GetComponent<PoseJogador>() == null) jogador.AddComponent<PoseJogador>();
        if (jogador.GetComponent<TecnicasJogador>() == null) jogador.AddComponent<TecnicasJogador>();
        AplicarNoJogador(jogador.GetComponent<PlayerHealth>(), false);
        HudNova.Aplicar();       // antes: a barra de cultivo é copiada da estamina já no estilo novo
        HudCultivo.Garantir();
        HudTecnicas.Garantir();
    }
}
