using System.Collections.Generic;
using UnityEngine;

// Falas que comentam o que está acontecendo agora: chuva, a escola em que a
// jogadora treina (e como o mestre dela é forte), o reino do cultivo, até onde
// ela já desceu na mina, a hora do dia, vida baixa, toxina, dinheiro...
// O NpcVila junta, a cada conversa, a fala do dia (BancoNpcs) com UM destes
// comentários, sorteado entre os que valem no momento. Cada morador tem o seu
// jeito de falar; o que não tem fala própria usa as falas gerais.
// Também troca as falas do BancoNpcs que tratam a jogadora no feminino pela
// versão masculina quando a skin é a masculina (ver Player/Genero).
public static class FalasContexto
{
    // Chance de um comentário entrar na conversa quando há algum que vale.
    private const float Chance = 0.8f;

    public static string Comentario(DadosNpc npc)
    {
        if (npc == null) return null;
        var opcoes = new List<string>();
        string id = npc.Id;

        // Chuva: quase sempre o primeiro assunto do dia.
        if (Clima.ChoveHoje && Pegar(Chuva, id, out string chuva))
        {
            if (Random.value < 0.7f) return chuva;
            opcoes.Add(chuva);
        }

        if (npc.Papel == PapelNpc.MestreEscola) SobreAEscolaDoMestre(npc, opcoes);
        else SobreAEscola(id, opcoes);

        SobreOCultivo(id, opcoes);
        SobreAMina(id, opcoes);
        SobreAHora(id, opcoes);
        SobreOCorpo(id, opcoes);

        if (id == "wang_fu" && Dinheiro.Pedras >= 3000)
            opcoes.Add("Com tantas Pedras Espirituais no bolso, você podia comprar meia vila! Começando pela minha loja, de preferência.");

        string nome = EstadoMundo.Atual != null ? EstadoMundo.Atual.nome : "";
        string fazenda = EstadoMundo.Atual != null ? EstadoMundo.Atual.nomeFazenda : "";
        if (!string.IsNullOrWhiteSpace(nome))
        {
            if (id == "zhao_xiu" && !string.IsNullOrWhiteSpace(fazenda)) opcoes.Add($"{nome}! E a fazenda {fazenda}, como vai? Vi a sua plantação lá do caminho.");
            if (id == "li_hua") opcoes.Add($"{nome}... que nome bonito. Meu filho dizia que nome bonito dá sorte na mina.");
            if (id == "mei_lin") opcoes.Add($"{nome}! {nome}! Escrevi o seu nome no chão com graveto. Ficou torto, mas ficou.");
        }

        if (opcoes.Count == 0 || Random.value > Chance) return null;
        return opcoes[Random.Range(0, opcoes.Count)];
    }

    private static bool Pegar(Dictionary<string, string> tabela, string id, out string fala) => tabela.TryGetValue(id, out fala);

    // ------------------------------------------------------------------
    // Chuva
    // ------------------------------------------------------------------

    private static readonly Dictionary<string, string> Chuva = new Dictionary<string, string>
    {
        ["wang_fu"] = "Chuva é bom para os negócios: todo mundo corre para dentro da loja. Ninguém compra nada, mas corre.",
        ["li_hua"] = "Essa chuva... meus ossos avisaram ontem à noite. Eles nunca erram.",
        ["zhang_wei"] = "Chuva e forja não se dão. O carvão fica úmido e o fogo reclama o dia inteiro.",
        ["chen_bo"] = "Dia de chuva é dia de peixe! Eles sobem para comer os bichinhos que caem na água.",
        ["mei_lin"] = "Tá chovendo! Pulei em todas as poças da praça. A vovó Li Hua vai brigar comigo...",
        ["liu_yang"] = "A chuva molha o papel e borra a tinta. Hoje a história da vila vai ter que esperar.",
        ["zhao_xiu"] = "Chuva boa! Hoje a terra bebe sozinha. Aproveite e descanse o braço do regador.",
        ["yun_feng"] = "A chuva não para a lâmina. Cada gota é um alvo: treine o olho para vê-las cair.",
        ["tie_shan"] = "Chuva? Melhor ainda. Treinar molhado ensina o corpo a não escorregar.",
        ["lan_yue"] = "A água desce do céu para visitar o lago. Hoje o elemento da água está forte: sinta.",
    };

    // ------------------------------------------------------------------
    // A escola da jogadora, vista pelos moradores
    // ------------------------------------------------------------------

    private static readonly Dictionary<string, string> AlunoCorpo = new Dictionary<string, string>
    {
        ["wang_fu"] = "Ouvi dizer que você treina com o Tie Shan. Ele rachou o balcão da minha loja com um dedo. Um dedo!",
        ["li_hua"] = "Treinando com aquele velho da Montanha de Ferro? O Tie Shan é forte como um boi... e teimoso como um também.",
        ["zhang_wei"] = "Então agora você treina com o Tie Shan? Ele dobra ferro com as mãos nuas. Quase me tirou o emprego.",
        ["chen_bo"] = "O Tie Shan treina na beira do lago de madrugada. Espanta todos os peixes, mas ninguém tem coragem de reclamar.",
        ["mei_lin"] = "Você aprende a lutar com o Tie Shan? Ele parte pedra com a mão! Me ensina um soco?",
        ["liu_yang"] = "Os registros dizem que a Escola do Corpo é a mais antiga das três. E o Tie Shan, dizem, é mais duro que a muralha da vila.",
        ["zhao_xiu"] = "O Tie Shan tirou uma pedra enorme do meu campo. Sozinho, com uma mão só. Você está em boas mãos.",
    };

    private static readonly Dictionary<string, string> AlunoEspada = new Dictionary<string, string>
    {
        ["wang_fu"] = "A Yun Feng aceitou você? Ela não compra nada de mim há anos, mas uma vez cortou uma mosca no ar aqui dentro.",
        ["li_hua"] = "A moça da espada, lá na mata... A Yun Feng parece jovem, mas já era mestra quando eu era menina.",
        ["zhang_wei"] = "Você treina com a Yun Feng! A espada dela nunca passou pela minha forja. Nem precisa: nada a lasca.",
        ["chen_bo"] = "Vi a Yun Feng cortar uma folha caindo no lago em quatro pedaços. Sem fazer onda na água.",
        ["mei_lin"] = "Você estuda com a Yun Feng?! Ela é a pessoa mais forte do mundo! Já te ensinou a voar na espada?",
        ["liu_yang"] = "O Caminho da Espada exige disciplina. Dizem que a Yun Feng venceu cem duelos sem tirar a lâmina da bainha.",
        ["zhao_xiu"] = "A Yun Feng passou pela minha plantação uma vez. Quando ela foi embora, o mato tinha caído todo, cortado rente ao chão.",
    };

    private static readonly Dictionary<string, string> AlunoElementos = new Dictionary<string, string>
    {
        ["wang_fu"] = "Então você segue o Lan Yue? Ele quer pagar tudo com conchas do lago. Mas não se discute com quem chama o fogo.",
        ["li_hua"] = "O Lan Yue, do templo, conversa com a água. Já o vi apagar um incêndio com um gesto.",
        ["zhang_wei"] = "Os Cinco Elementos, é? O Lan Yue acendeu a minha forja com um estalar de dedos. O fogo mais quente que já vi.",
        ["chen_bo"] = "Desde que você treina no templo do Lan Yue, o lago anda mais calmo. Ele manda na água, sabia?",
        ["mei_lin"] = "O Lan Yue fez uma flor nascer na minha mão! Você já sabe fazer isso? Faz pra mim?",
        ["liu_yang"] = "O ciclo dos cinco elementos está nos clássicos mais antigos. E poucos na história o dominaram como o Lan Yue.",
        ["zhao_xiu"] = "O Lan Yue fez chover no meu campo na seca do ano passado. Que mestre forte, esse seu!",
    };

    private static readonly string[] SemEscola =
    {
        "Dá para ver no seu olhar que você já sente o Qi. Mas, sem um mestre, Qi é só fôlego. Procure uma das escolas.",
        "Dizem que você despertou o cultivo! Agora falta um mestre: o Tie Shan na Montanha de Ferro, a Yun Feng na mata ou o Lan Yue no Lago da Lua Azul.",
        "Cultivar sem técnica é como ter uma enxada e nenhuma terra. As escolas ensinam o que fazer com esse Qi.",
    };

    private static void SobreAEscola(string id, List<string> opcoes)
    {
        Dictionary<string, string> tabela = Escolas.Atual switch
        {
            EscolaMarcial.Corpo => AlunoCorpo,
            EscolaMarcial.Espada => AlunoEspada,
            EscolaMarcial.Elementos => AlunoElementos,
            _ => null,
        };
        if (tabela != null && Pegar(tabela, id, out string fala)) opcoes.Add(fala);
        else if (tabela == null && Cultivo.Cultivador && id != "mestre") opcoes.Add(SemEscola[Mathf.Abs(id.GetHashCode()) % SemEscola.Length]);
    }

    // ------------------------------------------------------------------
    // O mestre de escola fala da própria escola (ou da escola rival)
    // ------------------------------------------------------------------

    private static void SobreAEscolaDoMestre(DadosNpc mestre, List<string> opcoes)
    {
        EscolaMarcial minha = mestre.Escola, dela = Escolas.Atual;
        int aprendidas = 0;
        for (int i = 0; i < 5; i++) if (Escolas.Aprendeu(i)) aprendidas++;

        if (dela == minha)
        {
            if (aprendidas >= 5)
            {
                opcoes.Add(minha switch
                {
                    EscolaMarcial.Corpo => "Você aprendeu tudo o que este salão ensina. Agora é suar até o fim da vida.",
                    EscolaMarcial.Espada => "Não tenho mais técnicas para você. Daqui em diante, a própria espada ensina.",
                    _ => "A fênix já atende ao seu chamado. Poucos chegaram tão longe no ciclo.",
                });
            }
            else if (aprendidas == 0)
            {
                opcoes.Add(minha switch
                {
                    EscolaMarcial.Corpo => "Entrou na escola e ainda não aprendeu nem um soco? Fale comigo e escolha a primeira técnica.",
                    EscolaMarcial.Espada => "Uma discípula sem técnica é uma bainha vazia. Escolha a sua primeira lição.",
                    _ => "O ciclo começa pela terra. Aprenda a primeira técnica e sinta o chão responder.",
                });
            }
            else
            {
                opcoes.Add(minha switch
                {
                    EscolaMarcial.Corpo => "Já sente os punhos mais pesados? É o corpo aprendendo. Continue batendo.",
                    EscolaMarcial.Espada => "Sua lâmina está mais firme. Ainda torta, mas firme.",
                    _ => "Os elementos já respondem ao seu cajado. Lembre-se da ordem: terra, metal, água, madeira e fogo.",
                });
                if (Cultivo.Reino < 5)
                    opcoes.Add("As técnicas mais fortes esperam um reino mais alto. Medite, desça a mina e volte.");
            }
            return;
        }

        if (dela == EscolaMarcial.Nenhuma)
        {
            if (Cultivo.Cultivador)
                opcoes.Add(minha switch
                {
                    EscolaMarcial.Corpo => "Já cultiva e ainda não tem escola? O salão tem lugar. Mas aqui ninguém é carregado no colo.",
                    EscolaMarcial.Espada => "O Qi já corre em você. Falta a lâmina que o guie.",
                    _ => "Sinto o Qi em você, ainda sem forma. Os cinco elementos podem dar forma a ele.",
                });
            return;
        }

        // Aluna de outra escola: o mestre fala bem do rival (são velhos conhecidos da seita).
        opcoes.Add((minha, dela) switch
        {
            (EscolaMarcial.Corpo, EscolaMarcial.Espada) => "A Yun Feng pegou você, hein? Boa escolha. Mas, quando a espada quebrar, lembre-se de que o punho continua aí.",
            (EscolaMarcial.Corpo, _) => "Cajado e faísca... O Lan Yue é forte, admito. Mas um dia você vai precisar de um soco.",
            (EscolaMarcial.Espada, EscolaMarcial.Corpo) => "O Tie Shan ensina bem. É bruto, mas não há corpo mais duro nesta montanha.",
            (EscolaMarcial.Espada, _) => "O Lan Yue vê o que poucos veem. Siga o ciclo dele com respeito.",
            (_, EscolaMarcial.Corpo) => "O Tie Shan já segurou uma montanha nas costas. Literalmente. Aprenda com ele.",
            _ => "A lâmina da Yun Feng corta até a água; eu já vi. Ela é a mais forte de nós três.",
        });
    }

    // ------------------------------------------------------------------
    // Cultivo, mina, hora e corpo
    // ------------------------------------------------------------------

    private static void SobreOCultivo(string id, List<string> opcoes)
    {
        if (!Cultivo.Cultivador || Cultivo.Reino < 2) return;
        string reino = Cultivo.NomeReino;
        switch (id)
        {
            case "li_hua": opcoes.Add($"Seu Qi está diferente... {reino}? Na minha juventude, quem chegava tão longe virava ancião da seita."); break;
            case "mei_lin": opcoes.Add("Você está brilhando! Igualzinho aos cultivadores das histórias da vovó Li Hua!"); break;
            case "liu_yang": opcoes.Add($"Preciso anotar isto: alguém da vila chegou ao reino {reino}. Faz décadas que não escrevo uma linha assim."); break;
            case "zhang_wei": opcoes.Add("Seu aperto de mão quase entortou meus dedos. Esse cultivo está ficando sério."); break;
            default:
                opcoes.Add($"Dá para sentir de longe que você mudou. {reino}, não é? A montanha também deve ter sentido.");
                break;
        }
    }

    private static void SobreAMina(string id, List<string> opcoes)
    {
        int fundo = PersistenciaMasmorra.Dados != null ? PersistenciaMasmorra.Dados.andarMaisFundo : 0;
        if (fundo >= ParametrosAndar.AndarMaximo)
        {
            opcoes.Add("Você chegou ao fundo da mina. Desde então, a montanha parece respirar mais devagar.");
            return;
        }
        if (fundo >= 50)
        {
            opcoes.Add("Você já desceu mais fundo que qualquer pessoa viva desta vila. Cuidado com o que dorme lá embaixo.");
            return;
        }
        if (fundo >= 10)
        {
            if (id == "zhang_wei") opcoes.Add($"Andar {fundo}... os minérios lá de baixo cantam no martelo. Traga um para eu ouvir.");
            else if (id == "li_hua") opcoes.Add($"Andar {fundo} da mina? Meu filho nunca passou do décimo. Volte sempre para casa, ouviu?");
            else if (id == "mei_lin") opcoes.Add($"É verdade que você já foi até o andar {fundo}?! Eu nem sei contar até lá!");
            else opcoes.Add($"Dizem por aí que você já chegou ao andar {fundo} da mina. A vila inteira está falando nisso.");
            return;
        }
        if (fundo == 0 && (id == "li_hua" || id == "zhao_xiu"))
            opcoes.Add("Ainda não desceu a mina? Faz bem. Primeiro cuide da fazenda; a montanha não vai fugir.");
    }

    private static readonly Dictionary<string, string> Noite = new Dictionary<string, string>
    {
        ["li_hua"] = "Já é tarde, criança. Vá para casa antes que o sereno pegue você.",
        ["zhang_wei"] = "A forja já apagou. Amanhã cedo a gente conversa melhor.",
        ["chen_bo"] = "À noite o lago fica escuro como tinta. E é aí que os peixes grandes aparecem.",
        ["mei_lin"] = "Eu não posso ficar na rua de noite... mas é agora que as luzinhas do poço aparecem!",
        ["liu_yang"] = "A lua está alta. Os antigos diziam que o Qi da noite é frio e quieto.",
        ["zhao_xiu"] = "Hora de dormir! Planta regada e cama quentinha: esse é o segredo.",
        ["tie_shan"] = "Noite é para dormir. Músculo cresce no descanso, não no soco.",
        ["yun_feng"] = "Treinar no escuro afia os ouvidos. Mas não se esqueça de dormir.",
        ["lan_yue"] = "À noite a água fica mais funda e o fogo, mais fraco. Escolha os elementos com cuidado.",
    };

    private static readonly Dictionary<string, string> Manha = new Dictionary<string, string>
    {
        ["zhao_xiu"] = "Acordou cedo! Bom sinal. A terra gosta de quem madruga.",
        ["li_hua"] = "Bom dia! Já tomou o chá da manhã? Não? Ah, essa juventude...",
        ["zhang_wei"] = "Tão cedo e já de pé? Gosto disso.",
        ["chen_bo"] = "O sol mal nasceu e a carpa já está mordendo. Hora boa de pescar.",
    };

    private static void SobreAHora(string id, List<string> opcoes)
    {
        TimeManager t = TimeManager.Instance;
        if (t == null) return;
        if ((t.hour >= 19 || t.hour < 5) && Pegar(Noite, id, out string noite)) opcoes.Add(noite);
        else if (t.hour >= 5 && t.hour < 9 && Pegar(Manha, id, out string manha)) opcoes.Add(manha);
    }

    private static void SobreOCorpo(string id, List<string> opcoes)
    {
        PlayerHealth vida = Object.FindAnyObjectByType<PlayerHealth>();
        if (vida == null) return;
        if (vida.Intoxicada)
        {
            opcoes.Add(id == "li_hua"
                ? "Que cara de doente... é a toxina das pílulas, não é? Descanse e purifique o corpo."
                : "Você está meio verde... Tomou pílula demais? Dizem que a Pílula Purificadora resolve isso.");
        }
        else if (vida.MaxHealth > 0 && vida.CurrentHealth < vida.MaxHealth * 0.35f)
        {
            opcoes.Add(Genero.G("Você está toda machucada! Vá descansar, ou a mina acaba com você.",
                                "Você está todo machucado! Vá descansar, ou a mina acaba com você."));
        }
    }

    // ------------------------------------------------------------------
    // Falas do BancoNpcs com a jogadora no feminino → versão masculina
    // ------------------------------------------------------------------

    private static readonly Dictionary<string, string> Masculinas = new Dictionary<string, string>
    {
        ["Ah, mocinha... sente aqui um pouco. O sol da praça faz bem para os ossos."] = "Ah, mocinho... sente aqui um pouco. O sol da praça faz bem para os ossos.",
        ["Oi! Você é a moça que foi na mina? Uau! Tinha monstro?"] = "Oi! Você é o moço que foi na mina? Uau! Tinha monstro?",
        ["Bom dia, vizinha! Como vai a sua fazenda? Regue todo dia, viu?"] = "Bom dia, vizinho! Como vai a sua fazenda? Regue todo dia, viu?",
        ["Uma discípula sem técnica é uma bainha vazia. Escolha a sua primeira lição."] = "Um discípulo sem técnica é uma bainha vazia. Escolha a sua primeira lição.",
    };

    public static string AjustarGenero(string fala)
    {
        if (fala != null && Genero.Masculino && Masculinas.TryGetValue(fala, out string masc)) return masc;
        return fala;
    }
}
