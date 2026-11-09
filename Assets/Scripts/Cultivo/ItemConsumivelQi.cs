using UnityEngine;

// Núcleos de fera e Cristais de Qi Celeste (caem dos inimigos da masmorra).
// Com o item na mão, o clique esquerdo consome um e soma Qi de cultivo na hora:
//  - núcleo: "qi" fixo, que rende 20% a menos para cada camada que o jogador
//    está acima do nível do bicho (mínimo 10%), e soma um pouco de toxicidade;
//  - cristal: "fracaoBarra" da barra atual.
// Nada disso passa por cima da barreira de um reino (o requisito do chefe).
[CreateAssetMenu(fileName = "Novo Consumivel de Qi", menuName = "Inventory/Consumível de Qi")]
public class ItemConsumivelQi : ItemData
{
    public float qi;
    [Range(0f, 1f)] public float fracaoBarra;
    [Tooltip("Nível de cultivo do bicho (0 = humano, 1-9 Condensação de Qi...).")]
    public int nivelFonte;
    [Tooltip("Toxicidade somada ao consumir (indigestão de Qi).")]
    public float toxicidade;

    // Qi que este item daria agora.
    public float QiAgora
    {
        get
        {
            int acima = Mathf.Max(0, Cultivo.Nivel - nivelFonte);
            float eficiencia = Mathf.Max(0.1f, Mathf.Pow(0.8f, acima));
            return (qi * eficiencia + fracaoBarra * Cultivo.QiNecessario) * Cultivo.MultiplicadorTeste;
        }
    }

    public void Usar(InventoryManager inventario)
    {
        if (!Cultivo.Cultivador)
        {
            AvisoTela.Mostrar(itemName, "Você ainda não sabe absorver Qi. Encontre um Tomo de Cultivo.", TemaUI.CremeApagado, 2.6f);
            return;
        }
        if (Cultivo.NoMaximo)
        {
            AvisoTela.Mostrar(itemName, "Seu cultivo já está no auge.", TemaUI.CremeApagado, 2f);
            return;
        }
        if (Cultivo.Qi >= Cultivo.QiNecessario)
        {
            AvisoTela.Mostrar("Barreira do reino", Cultivo.ProntoParaRomper
                ? "Seu Qi já está cheio. Ofereça os materiais para romper (aba Atributos ou M)."
                : "Seu Qi já está cheio. Cumpra o requisito para romper.", TemaUI.VermelhoAviso, 2.6f);
            return;
        }

        float ganho = QiAgora;
        inventario.ConsumirSelecionado(1);
        Cultivo.ZerarFadiga();
        PlayerHealth vida = FindAnyObjectByType<PlayerHealth>();
        if (vida != null && toxicidade > 0f) vida.AddToxicity(toxicidade);
        int nivelAntes = Cultivo.Nivel;
        Cultivo.AdicionarQi(ganho);
        if (Cultivo.Nivel == nivelAntes)   // se avançou, o aviso de avanço fica na tela
        {
            AvisoTela.Mostrar(itemName, $"+{ganho:0} Qi de cultivo", TemaUI.Jade, 1.6f);
        }
    }
}
