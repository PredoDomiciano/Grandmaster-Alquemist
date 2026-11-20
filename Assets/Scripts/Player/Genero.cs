// Feminino ou masculino nos textos, pela skin escolhida na criação do
// personagem (EstadoMundo.Atual.skin). A skin masculina usa as formas
// masculinas ("vizinho", "discípulo"); as outras duas, as femininas.
// Os dois textos ficam inteiros no código para o tradutor (Docs/Idiomas) achar.
public static class Genero
{
    public static bool Masculino => EstadoMundo.Atual != null && EstadoMundo.Atual.skin == SkinJogador.Masculino;

    public static string G(string feminino, string masculino) => Masculino ? masculino : feminino;
}
