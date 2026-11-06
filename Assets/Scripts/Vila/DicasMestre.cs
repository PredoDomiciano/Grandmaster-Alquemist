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

        if (Cultivo.ProximoEhRompimento && !Cultivo.RequisitoCumprido)
            return $"Seu Qi bate numa muralha que meditação nenhuma derruba. {Cultivo.DescricaoRequisito}... só assim ela se abre.";

        if (!PersistenciaMasmorra.DesafioVencido(PersistenciaMasmorra.IntervaloDesafio))
            return "No décimo andar, uma couraça de bronze rola como trovão. Não bata quando ela gira; espere que ela se choque contra a pedra.";

        if (Cultivo.MultiplicadorFadiga < 1f)
            return "Uma mente cansada não absorve nada. Lute, durma, ou consuma o núcleo de uma fera.";

        string[] gerais =
        {
            "Seu Qi já move mais do que o seu corpo. Solte a espada da mão (Z) e guie-a com a mente.",
            "Os núcleos das feras são Qi condensado. Meditar é a raiz; a caça é o adubo.",
            "Venda o que achar na mina ao Wang Fu, na loja ao norte da praça. Pedras Espirituais abrem muitas portas.",
            "A meditação rende mais nas profundezas. O Qi da montanha é mais denso lá embaixo.",
            "Ao norte da vila há uma mata tranquila, cheia de bichos. Quem a atravessa encontra a escola de artes marciais, entre as árvores rosa.",
            "Converse com os moradores em dias diferentes. Esta vila guarda mais segredos do que parece.",
        };
        int dia = TimeManager.Instance != null ? TimeManager.Instance.day : 0;
        return gerais[dia % gerais.Length];
    }
}
