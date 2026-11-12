using UnityEngine;

// Toxina do ambiente (névoa do pântano nos andares 61–80, sopro da serpente,
// poças tóxicas): soma toxicidade na jogadora, a mesma das pílulas, que
// atrapalha a meditação e só baixa dormindo ou com a pílula purificadora.
// A partir do Forjamento de Ossos (reino 4) o corpo resiste e leva metade.
// A cada pouco sobe uma bolha verde nela; na primeira vez avisa na tela.
public static class ToxinaMasmorra
{
    private const float IntervaloBolha = 0.6f;
    private const float IntervaloAviso = 120f;
    private static readonly Color CorBolha = new Color(0.65f, 1f, 0.3f, 0.8f);

    private static float acumulado, proximaBolha, ultimoAviso = -999f;

    public static float Resistencia => Cultivo.Reino >= 4 ? 0.5f : 1f;

    // "quanto" em pontos de toxicidade (0 a 100). Pode ser fração por quadro:
    // junta até dar meio ponto antes de passar para a vida (menos avisos à HUD).
    public static void Somar(float quanto)
    {
        PlayerHealth vida = ProjetilMasmorra.VidaJogadora;
        if (vida == null || vida.IsDead || quanto <= 0f) return;

        acumulado += quanto * Resistencia;
        if (acumulado >= 0.5f)
        {
            vida.AddToxicity(acumulado);
            acumulado = 0f;
        }

        if (Time.time >= proximaBolha)
        {
            proximaBolha = Time.time + IntervaloBolha;
            EfeitoMasmorra.Anel((Vector2)vida.transform.position + new Vector2(0f, 0.3f), CorBolha, 0.4f, 0.4f);
        }
        if (Time.time - ultimoAviso > IntervaloAviso)
        {
            ultimoAviso = Time.time;
            string linha = Resistencia < 1f
                ? "O corpo forjado resiste: soma só metade da toxina."
                : "Respirar aqui soma toxina (atrapalha a meditação).";
            AvisoTela.Mostrar("Ar tóxico", linha, new Color(0.7f, 1f, 0.35f));
        }
    }
}
