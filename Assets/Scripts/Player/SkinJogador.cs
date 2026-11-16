using System.Collections.Generic;
using UnityEngine;

// Uma aparência que se escolhe na tela de criação (Interface/TelaCriarPersonagem).
// Fica em Resources/Skins/<id> e é montada pelo menu Ferramentas/Itens/Montar Skins
// do Personagem (Editor/ArteSkins.cs).
//
//  - previa*: os 4 quadros de andar de cada vista, para a tela de criação girar o boneco.
//  - originais/trocas: no jogo, o Animator continua tocando as animações da jogadora
//    atual (MCFem); a AparenciaJogador troca cada quadro dela pelo quadro de mesmo nome
//    desta skin. Quadro sem par fica como está.
public class SkinJogador : ScriptableObject
{
    public string id;
    public string nome;
    [TextArea] public string descricao;

    public Sprite retrato;
    public Sprite[] previaFrente, previaDireita, previaCostas, previaEsquerda;

    public Sprite[] originais;
    public Sprite[] trocas;

    public const string Masculino = "masculino";
    public const string Feminina = "feminina";
    public const string Classica = "classica";   // a jogadora de sempre (sem trocas)
    public static readonly string[] Todas = { Masculino, Feminina, Classica };

    // Pasta das poses (pesca e escolas) de cada skin dentro de Resources/<Pesca|Escolas>/.
    public static string PastaPoses(string id) => id == Masculino ? "PosesMasc" : id == Feminina ? "PosesFemPrata" : "Poses";

    private static readonly Dictionary<string, SkinJogador> carregadas = new Dictionary<string, SkinJogador>();

    public static SkinJogador Carregar(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (!carregadas.TryGetValue(id, out SkinJogador s) || s == null)
        {
            s = Resources.Load<SkinJogador>("Skins/" + id);
            carregadas[id] = s;
        }
        return s;
    }

    // Quadros de andar de uma vista: 0 frente, 1 direita, 2 costas, 3 esquerda.
    public Sprite[] Previa(int vista)
    {
        switch (vista)
        {
            case 1: return previaDireita;
            case 2: return previaCostas;
            case 3: return previaEsquerda;
            default: return previaFrente;
        }
    }

    private Dictionary<Sprite, Sprite> mapa;

    public Dictionary<Sprite, Sprite> Mapa
    {
        get
        {
            if (mapa != null) return mapa;
            mapa = new Dictionary<Sprite, Sprite>();
            if (originais != null && trocas != null)
            {
                for (int i = 0; i < originais.Length && i < trocas.Length; i++)
                {
                    if (originais[i] != null && trocas[i] != null) mapa[originais[i]] = trocas[i];
                }
            }
            return mapa;
        }
    }
}
