using System.Collections.Generic;
using UnityEngine;

// O que o Mestre (o velho encapuzado do lago) diz: uma dica sobre o próximo
// passo, escolhida pelo ponto em que o jogador está. Ele nunca diz quem é.
public static class DicasMestre
{
    public static List<string> Falas(int diasConversados)
    {
        var falas = new List<string>();
        if (diasConversados == 0)
        {
            falas.Add("Hm. Então você finalmente veio. O lago me disse que viria.");
            falas.Add("Não pergunte meu nome. Nomes pesam. Pergunte o que precisa saber.");
        }
        // Dia de chuva: às vezes ele comenta antes da dica.
        if (Clima.ChoveHoje && Random.value < 0.5f)
            falas.Add("A chuva lava a montanha, e a montanha devolve o Qi ao lago. Hoje até as pedras respiram.");
        falas.Add(Dica());
        return falas;
    }

    private static string Dica()
    {
        int maisFundo = PersistenciaMasmorra.Dados.andarMaisFundo;
        InventoryManager inventario = Object.FindAnyObjectByType<InventoryManager>();
        bool temTomo = inventario != null && ItemTomo.Simples != null && inventario.Possui(ItemTomo.Simples);

        if (!Cultivo.Cultivador)
        {
            if (temTomo)
                return "Esse tomo que você carrega... segure-o nas mãos e estude. Deixe o Qi correr pelos meridianos, sem pressa.";
            if (maisFundo < GerenciadorMasmorra.AndarDoTomo)
                return $"A mina guarda mais do que pedras. Desça. A partir do {GerenciadorMasmorra.AndarDoTomo}º andar, as feras às vezes protegem um tomo antigo... um tomo de cultivo.";
            return $"Você já passou do {GerenciadorMasmorra.AndarDoTomo}º andar. Continue caçando as feras de lá; uma delas guarda o tomo que você procura.";
        }

        // Na barreira com o guardião vencido, ele ensina a receita baixa da
        // pílula de avanço daquele reino (as outras vêm de pergaminhos da mina).
        if (Cultivo.ProximoEhRompimento && Cultivo.RequisitoCumprido)
        {
            TabelaRompimento tabela = TabelaRompimento.Carregar();
            TabelaRompimento.Conjunto c = tabela != null ? tabela.DoReino(Cultivo.ReinoDestino) : null;
            ReceitaPilula baixa = c != null ? c.receitas[(int)CategoriaMaterial.Baixo] : null;
            string reino = Cultivo.NomesReinos[Cultivo.ReinoDestino];
            if (baixa != null && ReceitasConhecidas.Aprender(baixa))
            {
                AvisoTela.Mostrar("Receita aprendida!", $"{baixa.nome}: já aparece no caldeirão.", TemaUI.Jade, 3f);
                return $"Você venceu o guardião. Agora o próximo reino espera por você: {reino}. Guarde isto: a {baixa.nome}. " +
                       "Um minério e uma planta da mesma categoria, no caldeirão. Ou ofereça os dois crus... mas a fundação que você deitar agora não se desfaz.";
            }
            return "Um minério e uma planta. Quanto mais raros, mais firme a fundação. Dois tesouros supremos juntos... isso eu só vi uma vez.";
        }

        if (Cultivo.ProximoEhRompimento && !Cultivo.RequisitoCumprido)
            return $"Seu Qi bate numa muralha que meditação nenhuma derruba. {Cultivo.DescricaoRequisito}... só assim ela se abre.";

        if (!PersistenciaMasmorra.DesafioVencido(PersistenciaMasmorra.IntervaloDesafio))
            return "No décimo andar, uma couraça de bronze rola como trovão. Não bata quando ela gira; espere que ela se choque contra a pedra.";

        // Auge do Houtian (nível 45): o que vem depois.
        if (Cultivo.NoMaximo)
            return maisFundo >= ParametrosAndar.AndarMaximo
                ? "O dragão caiu e a montanha se calou. Você chegou ao auge do Houtian. Além dele está o Xiantian... e o céu não deixa ninguém passar sem a tribulação dos raios. Guarde as pílulas do Céu Anterior. Ainda não é hora."
                : "Seu corpo chegou ao auge do Houtian. O que falta está no fundo da mina: o centésimo andar, onde o trovão dorme.";

        if (Random.value < 0.5f)
        {
            // O que cada reino liberou (Docs/Plano_Reinos_Houtian.md).
            switch (Cultivo.Reino)
            {
                case 1: return "Regue com Qi, não só com água. Um balde guiado pela mente molha três por três... e as sementes da mina só brotam em terra com Qi.";
                case 2: return "A Essência de Sangue das feras é adubo para quem já condensou o sangue. Às vezes a planta adubada muda... e vale muito mais.";
                case 3: return "Seus tendões já aguentam o peso do minério espiritual. Forje machado e picareta de prata lunar: a obsidiana e os troncos antigos cedem a eles.";
                case 4: return "Ossos forjados resistem ao veneno do pântano. Mesmo assim, não deixe a toxina passar do limite: a Pílula Purificadora limpa o corpo.";
                case 5: return "Com os meridianos abertos, o Qi corre por fora do corpo. Um canalizador de jade rega a lavoura sozinho todas as manhãs.";
            }
        }

        if (Cultivo.MultiplicadorFadiga < 1f)
            return "Uma mente cansada não absorve nada. Lute, durma, ou consuma o núcleo de uma fera.";

        string[] gerais =
        {
            "Três mestres ensinam aqui: Tie Shan na Montanha de Ferro, Yun Feng na escola da mata e Lan Yue no Lago da Lua Azul. Escolha um caminho; só se trilha um.",
            "Os núcleos das feras são Qi condensado. Meditar é a raiz; a caça é o adubo.",
            "Venda o que achar na mina ao Wang Fu, na loja ao norte da praça. Pedras Espirituais abrem muitas portas.",
            "A meditação rende mais nas profundezas. O Qi da montanha é mais denso lá embaixo.",
            "Ao norte da vila há uma mata tranquila, cheia de bichos. Quem a atravessa encontra a escola de artes marciais, entre as árvores rosa.",
            "Converse com os moradores em dias diferentes. Esta vila guarda mais segredos do que parece.",
            "O fogo do caldeirão é como o Qi: alto demais, e tudo se perde. Controle a chama.",
            "Durma quando o corpo pedir. Ninguém rompe um reino cansado.",
        };
        int dia = TimeManager.Instance != null ? TimeManager.Instance.day : 0;
        return gerais[dia % gerais.Length];
    }
}
