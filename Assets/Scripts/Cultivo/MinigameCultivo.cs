using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Minigame do Tomo de Cultivo ("Circulação do Qi"): uma bolinha de Qi gira
// pelo meridiano (o anel) e o jogador aperta Espaço/clique quando ela passa
// pela marca dourada. 5 acertos = aprende a cultivar (o tomo é gasto);
// 3 erros = o Qi se dispersa e o tomo continua na mochila.
// A cada acerto a bolinha gira mais rápido e a marca fica menor.
// Desenho (17/12): a mesma cena do rompimento (CenaCultivo); a cada volta certa acende um quinto dos meridianos.
public class MinigameCultivo : MonoBehaviour
{
    private const int AcertosNecessarios = 5;
    private const int ErrosPermitidos = 3;
    private const float Folga = 5f;   // graus de tolerância nas bordas da marca

    private static MinigameCultivo aberto;

    private InventoryManager inventario;
    private float escalaDeTempoAnterior;

    private const float RaioTrilha = 78f;
    private static readonly Vector2 Centro = new Vector2(240f, 146f);

    private CenaCultivo cena;
    private AnelPixel trilha, marca;
    private Image bolinha;
    private readonly Image[] rastro = new Image[4];
    private readonly Image[] flores = new Image[ErrosPermitidos];
    private TextMeshProUGUI textoDica;
    private RectTransform botaoDesistir;
    private float clarao;             // trilha acesa logo depois de apertar
    private Color corClarao;

    private float angulo;             // posição da bolinha, graus no sentido horário a partir do topo
    private float velocidade = 150f;  // graus por segundo
    private float inicioMarca;
    private float tamanhoMarca = 55f;
    private int acertos;
    private int erros;
    private float bloqueioEntrada;    // ignora o clique que abriu o minigame
    private bool terminou;

    public static bool Aberto => aberto != null;

    public static void Abrir(InventoryManager inventario)
    {
        if (aberto != null) return;
        aberto = Criar();
        aberto.inventario = inventario;
        aberto.escalaDeTempoAnterior = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        aberto.bloqueioEntrada = Time.unscaledTime + 0.35f;
        aberto.NovaMarca();
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        clarao = Mathf.MoveTowards(clarao, 0f, dt * 4f);
        cena.Progresso = acertos / (float)AcertosNecessarios;
        cena.Atualizar(dt);
        trilha.color = Color.Lerp(new Color(0.62f, 0.6f, 0.78f, 0.5f), corClarao, clarao);
        if (terminou) return;

        angulo = Mathf.Repeat(angulo + velocidade * dt, 360f);
        PorNaTrilha(bolinha, angulo);
        for (int i = 0; i < rastro.Length; i++) PorNaTrilha(rastro[i], angulo - (i + 1) * 7f);

        bool apertou = (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
                       (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !SobreBotao());
        if (apertou && Time.unscaledTime >= bloqueioEntrada)
        {
            Tentar();
        }
    }

    // O clique no botão "Desistir" não conta como tentativa.
    private bool SobreBotao()
    {
        return botaoDesistir != null &&
               RectTransformUtility.RectangleContainsScreenPoint(botaoDesistir, Mouse.current.position.ReadValue(), null);
    }

    private void Tentar()
    {
        float dentro = Mathf.Repeat(angulo - inicioMarca + Folga, 360f);
        bool acertou = dentro <= tamanhoMarca + 2f * Folga;

        if (acertou)
        {
            acertos++;
            Piscar(TemaUI.Jade);
            cena.Golpe(0.8f);
            if (acertos >= AcertosNecessarios)
            {
                StartCoroutine(Terminar(true));
                return;
            }
            velocidade *= 1.22f;
            tamanhoMarca = Mathf.Max(28f, tamanhoMarca - 6f);
        }
        else
        {
            erros++;
            Piscar(TemaUI.VermelhoAviso);
            cena.Tremer(2.5f);
            flores[ErrosPermitidos - erros].sprite = ArteMinijogo.S("Romp_Petala_Caida");
            if (erros >= ErrosPermitidos)
            {
                StartCoroutine(Terminar(false));
                return;
            }
        }
        NovaMarca();
    }

    // A marca nova fica pelo menos um quarto de volta à frente da bolinha.
    private void NovaMarca()
    {
        inicioMarca = Mathf.Repeat(angulo + Random.Range(100f, 260f), 360f);
        marca.Definir(RaioTrilha, 7f, inicioMarca, tamanhoMarca);
    }

    private void Piscar(Color cor)
    {
        corClarao = cor;
        clarao = 1f;
    }

    private void PorNaTrilha(Image img, float graus)
    {
        float a = graus * Mathf.Deg2Rad;
        Vector2 p = Centro + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * RaioTrilha;
        img.rectTransform.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)) * ArteMinijogo.E;
    }

    private IEnumerator Terminar(bool sucesso)
    {
        terminou = true;
        marca.color = Color.clear;
        if (sucesso) cena.Quebrar(); else cena.Apagada = true;
        textoDica.text = sucesso ? "O Qi circulou por todo o corpo!" : "O Qi se dispersou...";
        textoDica.color = sucesso ? TemaUI.Jade : TemaUI.VermelhoAviso;
        yield return new WaitForSecondsRealtime(sucesso ? 1.8f : 1.3f);
        Fechar();

        if (sucesso)
        {
            if (inventario != null && ItemTomo.Simples != null && inventario.SelectedItem == ItemTomo.Simples)
            {
                inventario.ConsumirSelecionado(1);
            }
            Cultivo.AprenderCultivo();
        }
        else
        {
            AvisoTela.Mostrar("O Qi se dispersou", "O tomo continua com você. Respire e tente de novo.", TemaUI.CremeApagado, 2.8f);
        }
    }

    private void Desistir()
    {
        if (terminou) return;
        Fechar();
    }

    private void Fechar()
    {
        Time.timeScale = escalaDeTempoAnterior;
        aberto = null;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (aberto == this)
        {
            aberto = null;
            Time.timeScale = escalaDeTempoAnterior;
        }
    }

    // ------------------------------------------------------------------
    // Montagem da tela
    // ------------------------------------------------------------------

    private static MinigameCultivo Criar()
    {
        RectTransform tela = ArteMenu.CriarTela("Minigame do Cultivo", 480, out Canvas canvas);
        var jogo = canvas.gameObject.AddComponent<MinigameCultivo>();
        Color qi = Cultivo.CoresReinos[1];

        ArteMenu.Veu(canvas.transform, Color.black);
        ArteMinijogo.Imagem("Fundo", tela, ArteMinijogo.S("Romp_Fundo"), 0f, 0f);
        RectTransform area = ArteMinijogo.Janela("Area", tela, 0f, 0f, 480f, 270f);
        jogo.cena = new CenaCultivo(area, Centro, qi, false);

        // Trilha do Qi em volta do corpo, a marca dourada (arco) e a bolinha com o rastro.
        jogo.trilha = AnelPixel.Criar("Trilha", area, Centro.x, Centro.y, Color.white);
        jogo.trilha.Definir(RaioTrilha, 3f);
        jogo.marca = AnelPixel.Criar("Marca", area, Centro.x, Centro.y, TemaUI.Ouro);
        for (int i = jogo.rastro.Length - 1; i >= 0; i--)
        {
            jogo.rastro[i] = ArteMinijogo.Solta("Rastro", area, ArteMinijogo.S("Romp_No"), Centro.x, Centro.y);
            jogo.rastro[i].color = new Color(qi.r, qi.g, qi.b, 0.7f - i * 0.16f);
        }
        jogo.bolinha = ArteMinijogo.Solta("Qi", area, ArteMinijogo.Quadros("Romp_Dantian", 3)[0], Centro.x, Centro.y);
        jogo.bolinha.color = new Color32(214, 255, 234, 255);

        ArteMinijogo.Imagem("Placa", tela, ArteMinijogo.S("Alq_Placa"), 130f, 4f);
        ArteMinijogo.Texto("Titulo", tela, "Circulação do Qi", 140f, 6f, 200f, 19f, 46f, ArteMenu.OuroTexto, TextAlignmentOptions.Center, true, ArteMenu.ContornoTitulo);
        ArteMenu.Bloco("Rodape", tela, new Color(0.04f, 0.02f, 0.08f, 0.72f), 96f, 239f, 288f, 18f);
        jogo.textoDica = ArteMinijogo.Texto("Dica", tela, "Aperte <color=#ECC468>Espaço</color> (ou clique) quando o Qi passar pela marca dourada.",
            100f, 241f, 280f, 14f, 27f, ArteMenu.CremeTexto);

        // Três pétalas: cada erro derruba uma.
        for (int i = 0; i < ErrosPermitidos; i++) jogo.flores[i] = ArteMinijogo.Solta("Petala " + (i + 1), tela, ArteMinijogo.S("Romp_Petala"), 20f + i * 16f, 18f);

        Button desistir = ArteMenu.Botao("Desistir", tela, "Desistir", 398f, 243f, 70, jogo.Desistir);
        desistir.navigation = new Navigation { mode = Navigation.Mode.None };
        jogo.botaoDesistir = (RectTransform)desistir.transform;
        return jogo;
    }
}
