using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Minijogo de puxar o peixe: o lago visto de lado, com a rede (puçá de bambu) e
// o peixe, que sobe e desce sozinho. Segurar o clique esquerdo ou Espaço faz a
// rede subir; soltar faz cair. Com o peixe dentro da rede, o medidor de captura
// enche; fora, esvazia. Cheio = pescou; vazio = o peixe foge.
// Peixes difíceis mudam de lugar mais vezes e mais rápido. Pausa o jogo.
// Arte em Resources/Minijogos (Docs/Minijogos/gerador); coordenadas em pixels da
// arte numa tela de 480x270. À noite o lago fica escuro e azulado.
public class MinigamePesca : MonoBehaviour
{
    private const float AlturaCanal = 176f;       // miolo do tanque, em pixels da arte
    private const float LarguraCanal = 122f;
    private const float TamanhoRede = 0.26f;      // fração do canal
    private const float Empuxo = 2.8f;            // aceleração da rede segurando
    private const float Gravidade = 2.3f;         // queda soltando
    private const float EnchePorSegundo = 0.32f;
    private const float CapturaInicial = 0.3f;
    private const float AlturaMedidor = 174f;

    private static MinigamePesca aberto;

    private ItemPeixe peixe;
    private Action<bool> aoTerminar;

    private RectTransform tela, tanque;
    private Image redeFundo, redeFrente, redeBrilho, cabo, marcaPeixe, linha, raios, superficie, algaA, algaB, cheio, marcaCaptura, silhueta;
    private Sprite[] nado, ondas, quadrosA, quadrosB;
    private Sprite cheioOuro, cheioBaixo;
    private ParticulasUI bolhas;

    private float posRede = 0.5f - TamanhoRede * 0.5f, velRede;   // começa em volta do peixe
    private float carencia = 0.6f;   // segundos iniciais sem perder captura (tempo de reagir)
    private float posPeixe = 0.5f, alvoPeixe = 0.5f, velPeixe;
    private float trocaAlvo;
    private float captura = CapturaInicial;
    private bool terminou;

    // Só desenho (não muda a regra): passeio de lado, quadro do nado, bolhas.
    private float xPeixe = LarguraCanal * 0.5f, alvoX = LarguraCanal * 0.5f, velX, lado = 1f, fase, tempo, proximaBolha, brilho, xSilhueta = -20f;

    // Só para o teste ao vivo (Editor/TesteMinijogosAoVivo): no lugar do clique/Espaço.
    public static bool? SegurarTeste;

    public static bool Aberto => aberto != null;

    public static void Abrir(ItemPeixe peixe, Action<bool> aoTerminar)
    {
        if (aberto != null) return;
        RectTransform tela = ArteMenu.CriarTela("Minigame da Pesca", 480, out Canvas canvas);
        aberto = canvas.gameObject.AddComponent<MinigamePesca>();
        aberto.peixe = peixe;
        aberto.aoTerminar = aoTerminar;
        aberto.tela = tela;
        aberto.Montar(canvas.transform);
        Time.timeScale = 0f;
    }

    // ------------------------------------------------------------------
    // Montagem
    // ------------------------------------------------------------------

    private void Montar(Transform raiz)
    {
        ArteMenu.Veu(raiz, new Color(0f, 0f, 0f, 0.45f));
        ArteMinijogo.Imagem("Painel", tela, ArteMinijogo.S("Pesca_Painel"), 98f, 22f);
        ArteMinijogo.Imagem("Placa", tela, ArteMinijogo.S("Pesca_Placa"), 178f, 11f);
        ArteMinijogo.Texto("Titulo", tela, "Puxe o peixe!", 186f, 13f, 108f, 19f, 42f, ArteMenu.OuroTexto, TextAlignmentOptions.Center, true, ArteMenu.ContornoTitulo);

        MontarTanque();
        MontarMedidor();
        MontarLateral();
        Desenhar(false, 0f);
    }

    private void MontarTanque()
    {
        int hora = TimeManager.Instance != null ? TimeManager.Instance.hour : 12;
        string luz = hora >= 19 || hora < 6 ? "_Noite" : "_Dia";

        tanque = ArteMinijogo.Janela("Tanque", tela, 116f, 50f, LarguraCanal, AlturaCanal);
        ArteMinijogo.Imagem("Fundo", tanque, ArteMinijogo.S("Pesca_Fundo" + luz), 0f, 0f);
        silhueta = ArteMinijogo.Solta("Peixe ao longe", tanque, ArteMinijogo.S("Pesca_Silhueta"), -20f, 110f);
        raios = ArteMinijogo.Imagem("Raios", tanque, ArteMinijogo.S("Pesca_Raios" + luz), 0f, 0f);
        quadrosA = ArteMinijogo.Quadros("Pesca_Alga_A", 4);
        quadrosB = ArteMinijogo.Quadros("Pesca_Alga_B", 4);
        algaA = ArteMinijogo.Solta("Algas", tanque, quadrosA[0], 14f, 30f);
        algaB = ArteMinijogo.Solta("Algas", tanque, quadrosB[0], 106f, 30f);

        redeFundo = ArteMinijogo.Solta("Rede fundo", tanque, ArteMinijogo.S("Pesca_Rede_Fundo"), 61f, 80f);
        redeBrilho = ArteMinijogo.Solta("Rede brilho", tanque, ArteMinijogo.S("Pesca_Rede_Brilho"), 61f, 80f);
        cabo = ArteMinijogo.Solta("Cabo", tanque, ArteMinijogo.S("Pesca_Cabo"), 102f, 80f);
        linha = ArteMinijogo.Solta("Linha", tanque, null, 61f, 0f);
        linha.color = new Color(0.96f, 0.94f, 0.86f, 0.75f);

        nado = ArteMinijogo.Quadros("Peixe_" + (peixe != null ? peixe.name : "Carpa_Prateada"), 4);
        if (nado[0] == null && peixe != null) nado = new[] { peixe.icon };   // peixe novo ainda sem desenho de nado
        marcaPeixe = ArteMinijogo.Solta("Peixe", tanque, nado[0], xPeixe, 88f);
        redeFrente = ArteMinijogo.Solta("Rede frente", tanque, ArteMinijogo.S("Pesca_Rede_Frente"), 61f, 80f);

        var camada = ArteMenu.Grupo("Bolhas", tanque);
        bolhas = new ParticulasUI(camada);
        ondas = ArteMinijogo.Quadros("Pesca_Superficie" + luz, 4);
        superficie = ArteMinijogo.Imagem("Superficie", tanque, ondas[0], 0f, 0f);
        ArteMinijogo.Imagem("Lotus", tanque, ArteMinijogo.S("Pesca_Lotus"), 0f, 1f);
        ArteMinijogo.Imagem("Moldura", tela, ArteMinijogo.S("Pesca_Moldura"), 112f, 46f);
    }

    private void MontarMedidor()
    {
        Image cano = ArteMinijogo.Imagem("Captura", tela, ArteMinijogo.S("Pesca_Medidor"), 249f, 46f);
        cheioOuro = ArteMinijogo.S("Pesca_Cheio");
        cheioBaixo = ArteMinijogo.S("Pesca_Cheio_Baixo");
        cheio = ArteMinijogo.Imagem("Cheio", cano.transform, cheioOuro, 4f, 5f);
        cheio.type = Image.Type.Filled;
        cheio.fillMethod = Image.FillMethod.Vertical;
        cheio.fillOrigin = (int)Image.OriginVertical.Bottom;
        marcaCaptura = ArteMinijogo.Solta("Marca", cano.transform, peixe != null ? peixe.icon : null, 9f, 5f);
    }

    // Retrato do peixe, nome, raridade e os controles.
    private void MontarLateral()
    {
        const float x = 274f, larg = 98f;
        Image retrato = ArteMinijogo.Imagem("Retrato", tela, ArteMinijogo.S("Pesca_Retrato"), x, 46f);
        if (nado[0] != null)
        {
            Image p = ArteMinijogo.Solta("Peixe", retrato.transform, nado[0], 49f, 29f);
            p.preserveAspect = true;
        }
        ArteMinijogo.Texto("Nome", tela, peixe != null ? peixe.itemName : "", x, 106f, larg, 13f, 32f, ArteMenu.CremeTexto);
        ArteMinijogo.Texto("Raridade", tela, NomeRaridade(peixe), x, 118f, larg, 11f, 26f, Pescaria.CorDaRaridade(peixe));

        Image divisor = TemaUI.CriarImagem("Divisor", tela, TemaUI.Divisor, Color.white, Vector2.zero, false);
        divisor.raycastTarget = false;
        ArteMenu.Por(divisor.rectTransform, x + 1f, 131f, 96f, 7f);

        ArteMinijogo.Imagem("Mouse", tela, ArteMinijogo.S("Pesca_Mouse"), x + 20f, 141f);
        ArteMinijogo.Texto("Ou", tela, "ou", x + 34f, 143f, 12f, 13f, 24f, ArteMenu.Dica);
        ArteMinijogo.Imagem("Tecla", tela, ArteMinijogo.S("Tecla_Larga"), x + 47f, 144f);
        ArteMinijogo.Texto("Espaco", tela, "Espaço", x + 47f, 143.5f, 36f, 12f, 24f, ArteMenu.TextoTecla, TextAlignmentOptions.Center, false);
        ArteMinijogo.Texto("Dica 1", tela, "Segure: a rede sobe", x, 162f, larg, 12f, 25f, ArteMenu.CremeTexto);
        ArteMinijogo.Texto("Dica 2", tela, "Solte: a rede desce", x, 174f, larg, 12f, 25f, ArteMenu.CremeTexto);
        ArteMinijogo.Texto("Dica 3", tela, "Peixe na rede enche o bambu", x, 188f, larg, 11f, 22f, ArteMenu.Dica);
        Button soltar = ArteMenu.Botao("Soltar", tela, "Soltar a linha", x + 9f, 209f, 80, () => Terminar(false));
        soltar.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private static string NomeRaridade(ItemPeixe p)
    {
        if (p == null) return "";
        return p.peso <= 2 ? "Lendário" : p.peso <= 12 ? "Raro" : p.peso <= 40 ? "Incomum" : "Comum";
    }

    // ------------------------------------------------------------------
    // Jogo
    // ------------------------------------------------------------------

    private void Update()
    {
        if (terminou) return;
        ArteMinijogo.SoltarFoco();
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float dif = peixe != null ? peixe.dificuldade : 0.3f;

        // Rede: sobe segurando, cai soltando, para nas pontas.
        bool segurando = SegurarTeste ?? ((Mouse.current != null && Mouse.current.leftButton.isPressed) ||
                         (Keyboard.current != null && Keyboard.current.spaceKey.isPressed));
        velRede += (segurando ? Empuxo : -Gravidade) * dt;
        posRede += velRede * dt;
        if (posRede < 0f) { posRede = 0f; velRede = Mathf.Max(0f, velRede) * 0.3f; }
        if (posRede > 1f - TamanhoRede) { posRede = 1f - TamanhoRede; velRede = Mathf.Min(0f, velRede) * 0.3f; }

        // Peixe: escolhe um ponto novo de tempos em tempos e vai até ele.
        trocaAlvo -= dt;
        if (trocaAlvo <= 0f)
        {
            float alcance = 0.25f + dif * 0.6f;
            alvoPeixe = Mathf.Clamp(posPeixe + UnityEngine.Random.Range(-alcance, alcance), 0.05f, 0.95f);
            trocaAlvo = UnityEngine.Random.Range(0.5f, 1.6f) * (1.2f - dif * 0.8f);
            alvoX = LarguraCanal * 0.5f + UnityEngine.Random.Range(-16f, 16f);
            if (Mathf.Abs(alvoPeixe - posPeixe) > 0.2f) SoltarBolhas(3);   // arrancada levanta bolhas
        }
        posPeixe = Mathf.SmoothDamp(posPeixe, alvoPeixe, ref velPeixe, 0.55f - dif * 0.4f, 2f, dt);

        // Captura.
        bool dentro = posPeixe >= posRede && posPeixe <= posRede + TamanhoRede;
        carencia -= dt;
        if (dentro) captura += EnchePorSegundo * dt;
        else if (carencia <= 0f) captura -= (0.17f + dif * 0.13f) * dt;

        Desenhar(dentro, dt);

        if (captura >= 1f) Terminar(true);
        else if (captura <= 0f) Terminar(false);
    }

    private void Desenhar(bool dentro, float dt)
    {
        tempo += dt;
        Ambiente(dt);

        // Rede: o aro fica no topo da faixa que vale e os pesinhos embaixo dela.
        float yRede = AlturaCanal * (posRede + TamanhoRede * 0.5f) + 1.5f;
        redeFundo.rectTransform.anchoredPosition = redeFrente.rectTransform.anchoredPosition = redeBrilho.rectTransform.anchoredPosition = new Vector2(61f, yRede) * ArteMinijogo.E;
        cabo.rectTransform.anchoredPosition = new Vector2(102f, yRede + 19f + 95f) * ArteMinijogo.E;
        brilho = Mathf.MoveTowards(brilho, dentro ? 1f : 0f, dt * 6f);
        ArteMinijogo.Alfa(redeBrilho, brilho * (0.75f + 0.25f * Mathf.Sin(tempo * 7f)));
        Color tom = Color.Lerp(new Color(0.72f, 0.78f, 0.82f), Color.white, brilho);
        redeFundo.color = redeFrente.color = tom;

        // Peixe: passeia de lado, vira para onde vai, inclina subindo ou descendo e bate a cauda mais rápido na arrancada.
        xPeixe = Mathf.SmoothDamp(xPeixe, alvoX, ref velX, 0.5f, 60f, Mathf.Max(dt, 0.0001f));
        if (Mathf.Abs(velX) > 5f) lado = Mathf.Sign(velX);
        fase += dt * (5f + Mathf.Abs(velPeixe) * 14f + Mathf.Abs(velX) * 0.12f);
        PorPeixe(xPeixe, AlturaCanal * posPeixe, Mathf.Clamp(velPeixe * 38f, -28f, 28f));

        // Medidor.
        float c = Mathf.Clamp01(captura);
        cheio.fillAmount = c;
        cheio.sprite = captura < 0.25f ? cheioBaixo : cheioOuro;
        marcaCaptura.rectTransform.anchoredPosition = new Vector2(9f + (captura < 0.25f ? Mathf.Sin(tempo * 40f) * 0.6f : 0f), 5f + AlturaMedidor * c) * ArteMinijogo.E;
    }

    private void PorPeixe(float x, float y, float graus)
    {
        RectTransform rt = marcaPeixe.rectTransform;
        marcaPeixe.sprite = nado[(int)fase % nado.Length];
        rt.anchoredPosition = new Vector2(x, y) * ArteMinijogo.E;
        rt.localScale = new Vector3(lado, 1f, 1f);
        rt.localRotation = Quaternion.Euler(0f, 0f, graus * lado);

        // Linha da boca do peixe até a superfície.
        float bocaX = x + 17f * lado, bocaY = y + graus * 0.25f;
        linha.rectTransform.anchoredPosition = new Vector2(bocaX, (bocaY + AlturaCanal) * 0.5f) * ArteMinijogo.E;
        linha.rectTransform.sizeDelta = new Vector2(1f, Mathf.Max(0f, AlturaCanal - bocaY)) * ArteMinijogo.E;
    }

    // Ondas, algas, raios de luz, bolhas e um peixinho que passa ao longe.
    private void Ambiente(float dt)
    {
        superficie.sprite = ondas[(int)(tempo * 5f) % 4];
        algaA.sprite = quadrosA[(int)(tempo * 3f) % 4];
        algaB.sprite = quadrosB[(int)(tempo * 2.6f + 1f) % 4];
        ArteMinijogo.Alfa(raios, 0.75f + 0.25f * Mathf.Sin(tempo * 1.3f));

        xSilhueta += dt * 9f;
        if (xSilhueta > LarguraCanal + 60f) xSilhueta = -20f;
        silhueta.rectTransform.anchoredPosition = new Vector2(xSilhueta, 104f + Mathf.Sin(tempo * 0.8f) * 5f) * ArteMinijogo.E;

        proximaBolha -= dt;
        if (proximaBolha <= 0f)
        {
            proximaBolha = UnityEngine.Random.Range(0.35f, 0.9f);
            float x = UnityEngine.Random.value < 0.5f ? UnityEngine.Random.Range(6f, 26f) : UnityEngine.Random.Range(92f, 116f);
            Bolha(new Vector2(x, 18f));
        }
        bolhas.Atualizar(dt);
    }

    private void Bolha(Vector2 pos)
    {
        float sobra = Mathf.Max(6f, AlturaCanal - 8f - pos.y), vel = UnityEngine.Random.Range(34f, 58f);
        bolhas.Soltar(ArteMinijogo.S("Pesca_Bolha_" + UnityEngine.Random.Range(1, 4)), pos, new Vector2(0f, vel), sobra / vel, 0f, 0.9f, null, 1.5f);
    }

    private void SoltarBolhas(int n)
    {
        for (int i = 0; i < n; i++) Bolha(new Vector2(xPeixe + UnityEngine.Random.Range(-14f, 14f), AlturaCanal * posPeixe + UnityEngine.Random.Range(-5f, 5f)));
    }

    // ------------------------------------------------------------------
    // Fim: a rede sai da água com o peixe, ou a linha solta e ele foge
    // ------------------------------------------------------------------

    private void Terminar(bool pescou)
    {
        if (terminou) return;
        terminou = true;
        StartCoroutine(pescou ? FimPescou() : FimEscapou());
    }

    private IEnumerator FimPescou()
    {
        captura = 1f;
        float de = posPeixe, deRede = posRede;
        bool espirrou = false;
        for (float t = 0f; t < 0.5f;)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            t += dt;
            float u = Mathf.Clamp01(t / 0.5f);
            u *= u;
            posRede = Mathf.Lerp(deRede, 1.12f, u);
            posPeixe = Mathf.Lerp(de, 1.12f + TamanhoRede * 0.45f, u);
            velPeixe = 0.4f;
            Desenhar(true, dt);
            if (!espirrou && posPeixe > 0.92f) { espirrou = true; Espirrar(26); }
            yield return null;
        }

        // Peixe grande no meio do tanque, com raios dourados e estrelas.
        var palco = ArteMenu.Grupo("Pescou", tela);
        Vector2 meio = new Vector2(177f, 270f - 132f);
        Sprite[] ouro = ArteMinijogo.Quadros("Raios_Ouro", 2);
        Image halo = ArteMinijogo.Solta("Raios", palco, ouro[0], meio.x, meio.y);
        Image heroi = ArteMinijogo.Solta("Peixe", palco, nado[0], meio.x, meio.y);
        var estrelas = new ParticulasUI(ArteMenu.Grupo("Estrelas", palco));
        TextMeshProUGUI texto = ArteMinijogo.Texto("Pescou", palco, "Pescou!", 122f, 172f, 110f, 20f, 56f, ArteMenu.OuroTexto, TextAlignmentOptions.Center, true, ArteMenu.ContornoTitulo);
        ArteMinijogo.PeloMeio(texto.rectTransform);
        float proxima = 0f;
        for (float t = 0f; t < 1.15f;)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            t += dt;
            tempo += dt;
            Ambiente(dt);
            float s = ArteMinijogo.Salto(t / 0.3f);
            halo.sprite = ouro[(int)(t * 8f) % 2];
            halo.transform.localScale = Vector3.one * s;
            heroi.sprite = nado[(int)(t * 10f) % nado.Length];
            heroi.transform.localScale = Vector3.one * (s * 1.5f);
            heroi.rectTransform.anchoredPosition = (meio + new Vector2(0f, Mathf.Sin(t * 6f) * 2f)) * ArteMinijogo.E;
            texto.transform.localScale = Vector3.one * ArteMinijogo.Salto((t - 0.1f) / 0.25f);
            proxima -= dt;
            if (proxima <= 0f)
            {
                proxima = 0.09f;
                Vector2 v = UnityEngine.Random.insideUnitCircle.normalized;
                estrelas.Soltar(ArteMinijogo.S(UnityEngine.Random.value < 0.5f ? "Estrela" : "Faisca"), meio + v * 22f, v * 34f, 0.6f);
            }
            estrelas.Atualizar(dt);
            yield return null;
        }
        Fechar(true);
    }

    private IEnumerator FimEscapou()
    {
        linha.enabled = false;
        SoltarBolhas(7);
        TextMeshProUGUI texto = ArteMinijogo.Texto("Escapou", tela, "Escapou...", 122f, 120f, 110f, 20f, 50f, TemaUI.VermelhoAviso);
        ArteMinijogo.PeloMeio(texto.rectTransform);
        float y = AlturaCanal * Mathf.Clamp(posPeixe, 0.1f, 0.9f), x = xPeixe;
        lado = x >= LarguraCanal * 0.5f ? 1f : -1f;
        for (float t = 0f; t < 0.8f;)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            t += dt;
            tempo += dt;
            fase += dt * 22f;
            Ambiente(dt);
            x += lado * dt * Mathf.Lerp(60f, 260f, t / 0.5f);
            PorPeixe(x, y, 0f);
            brilho = 0f;
            ArteMinijogo.Alfa(redeBrilho, 0f);
            cheio.fillAmount = Mathf.MoveTowards(cheio.fillAmount, 0f, dt * 2f);
            texto.transform.localScale = Vector3.one * ArteMinijogo.Salto(t / 0.25f);
            yield return null;
        }
        Fechar(false);
    }

    private void Espirrar(int n)
    {
        for (int i = 0; i < n; i++)
            bolhas.Soltar(ArteMinijogo.S("Pesca_Gota"), new Vector2(xPeixe + UnityEngine.Random.Range(-30f, 30f), AlturaCanal - 12f),
                new Vector2(UnityEngine.Random.Range(-50f, 50f), UnityEngine.Random.Range(-10f, 45f)), 0.7f, 170f);
    }

    private void Fechar(bool pescou)
    {
        Time.timeScale = 1f;
        aberto = null;
        Destroy(gameObject);
        aoTerminar?.Invoke(pescou);
    }

    private void OnDestroy()
    {
        if (aberto == this) { aberto = null; Time.timeScale = 1f; }
    }
}
