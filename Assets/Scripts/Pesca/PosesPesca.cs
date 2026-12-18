using UnityEngine;

// Quadros da jogadora pescando (sem ferramenta na mão; a vara é desenhada pela
// Pescaria a partir da mão) e onde fica a mão em cada quadro, em unidades a
// partir do pivô. Tirados das poses do machado pelo menu
// Ferramentas/Itens/Criar Poses de Pesca (Editor/ArtePescaPersonagem.cs).
// O lado esquerdo usa os quadros do lado direito espelhados.
// As skins feminina e masculina têm poses próprias (desenhadas pelo Docs/Personagem/gerador/pesca_poses.js,
// 18/12) com a mão em outro lugar: vêm no maos.json da pasta delas (MaosDaSkin).
public class PosesPesca : ScriptableObject
{
    public Sprite[] lado, baixo, cima;
    public Vector2[] maoLado, maoBaixo, maoCima;

    private static PosesPesca carregadas;
    public static PosesPesca Carregar() => carregadas != null ? carregadas : (carregadas = Resources.Load<PosesPesca>("Pesca/PosesPesca"));

    [System.Serializable]
    private class Json { public float[] lado, baixo, cima; }

    // Mãos das poses da skin (Resources/Pesca/<pasta>/maos.json); null = a skin usa as poses da andarilha.
    public class Maos { public Vector2[] lado, baixo, cima; }

    public static Maos MaosDaSkin(string pasta)
    {
        var texto = Resources.Load<TextAsset>("Pesca/" + pasta + "/maos");
        if (texto == null) return null;
        var j = JsonUtility.FromJson<Json>(texto.text);
        return new Maos { lado = Pares(j.lado), baixo = Pares(j.baixo), cima = Pares(j.cima) };
    }

    private static Vector2[] Pares(float[] v)
    {
        if (v == null) return null;
        var r = new Vector2[v.Length / 2];
        for (int i = 0; i < r.Length; i++) r[i] = new Vector2(v[2 * i], v[2 * i + 1]);
        return r;
    }
}
