#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;

// Os materiais da mochila (gemas, minérios, partes dos bichos, colheitas, sementes e mutantes) são desenhados por
// Docs/Itens/gerador/itens.js. Os menus que criavam esses ícones consultam esta lista e mantêm a arte nova.
public static class ArteItens
{
    private static HashSet<string> lista;

    public static bool Nova(string png)
    {
        if (lista == null)
        {
            const string arquivo = "Docs/Itens/lista.txt";
            lista = new HashSet<string>(File.Exists(arquivo) ? File.ReadAllLines(arquivo) : new string[0]);
        }
        return lista.Contains(png.Replace('\\', '/')) && File.Exists(png);
    }
}
#endif
