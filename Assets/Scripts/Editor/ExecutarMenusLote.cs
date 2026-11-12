using UnityEditor;
using UnityEngine;

// Roda em sequência os menus que montam os itens dos reinos, para usar pela
// linha de comando sem abrir o Editor:
//   Unity.exe -batchmode -quit -projectPath <pasta> -executeMethod ExecutarMenusLote.Reinos
// A ordem importa: as plantas do conjunto 5 precisam existir antes das mutantes.
public static class ExecutarMenusLote
{
    private static readonly string[] MenusReinos =
    {
        "Ferramentas/Cultivo/Criar Rompimentos",
        "Ferramentas/Itens/Criar Itens dos Reinos",
        "Ferramentas/Fazenda/Colocar Troncos Antigos",
        "Ferramentas/Itens/Atualizar Registro de Itens",
        "Ferramentas/Cultivo/Testar Rompimentos",
    };

    // Só os troncos e o teste do rompimento (para repetir depois de um ajuste).
    public static void TroncosETeste()
    {
        EditorApplication.ExecuteMenuItem("Ferramentas/Fazenda/Colocar Troncos Antigos");
        EditorApplication.ExecuteMenuItem("Ferramentas/Cultivo/Testar Rompimentos");
    }

    public static void Reinos()
    {
        foreach (string menu in MenusReinos)
        {
            bool ok = EditorApplication.ExecuteMenuItem(menu);
            Debug.Log($"[Lote] {menu}: {(ok ? "ok" : "NÃO ACHOU")}");
        }
        AssetDatabase.SaveAssets();
    }
}
