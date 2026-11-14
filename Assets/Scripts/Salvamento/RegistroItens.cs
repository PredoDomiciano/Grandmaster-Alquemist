using UnityEngine;

// Lista de todos os itens e plantas do jogo, para o save (que só guarda
// textos) achar de volta o asset certo pelo nome. Fica em
// Assets/Resources/RegistroItens.asset e é preenchida pelo menu
// Ferramentas/Itens/Atualizar Registro de Itens.
public class RegistroItens : ScriptableObject
{
    public ItemData[] itens = new ItemData[0];
    public CropData[] plantas = new CropData[0];

    private static RegistroItens instancia;

    public static RegistroItens Instancia => instancia != null ? instancia : (instancia = Resources.Load<RegistroItens>("RegistroItens"));

    public static ItemData Item(string nome)
    {
        if (string.IsNullOrEmpty(nome) || Instancia == null) return null;
        foreach (ItemData i in Instancia.itens) if (i != null && i.name == nome) return i;
        return ArmasEscola.PorNome(nome);   // armas das escolas são criadas em tempo de execução
    }

    public static CropData Planta(string nome)
    {
        if (string.IsNullOrEmpty(nome) || Instancia == null) return null;
        foreach (CropData c in Instancia.plantas) if (c != null && c.name == nome) return c;
        return null;
    }
}
