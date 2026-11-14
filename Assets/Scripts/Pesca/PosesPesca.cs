using UnityEngine;

// Quadros da jogadora pescando (sem ferramenta na mão; a vara é desenhada pela
// Pescaria a partir da mão) e onde fica a mão em cada quadro, em unidades a
// partir do pivô. Tirados das poses do machado pelo menu
// Ferramentas/Itens/Criar Poses de Pesca (Editor/ArtePescaPersonagem.cs).
// O lado esquerdo usa os quadros do lado direito espelhados.
public class PosesPesca : ScriptableObject
{
    public Sprite[] lado, baixo, cima;
    public Vector2[] maoLado, maoBaixo, maoCima;

    private static PosesPesca carregadas;
    public static PosesPesca Carregar() => carregadas != null ? carregadas : (carregadas = Resources.Load<PosesPesca>("Pesca/PosesPesca"));
}
