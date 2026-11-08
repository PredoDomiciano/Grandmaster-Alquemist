using UnityEngine;

// Lobo da Névoa (Fera Espiritual de 2º Grau, andares 11-19). Anda em matilha.
//  - Ao ver o jogador, uiva e acorda os lobos por perto.
//  - Rodeia o jogador a ~3 unidades (cada lobo gira para um lado), esperando
//    a hora do bote.
//  - Bote: agacha (aviso curto), salta em linha reta e recua depois.
//  - Passo da Névoa: às vezes, ao apanhar, vira névoa (não leva dano) e
//    escorrega para o lado. Dá para ver: o desenho fica transparente.
public class InimigoLobo : InimigoBase
{
    private enum Estado { Passeando, Uivando, Rondando, Agachando, Bote, Recuando, Nevoa }

    [Header("Movimento")]
    public float velocidadePasseio = 1.3f;
    public float velocidadeRonda = 3f;
    public float velocidadeBote = 10f;
    public float distanciaRonda = 2.8f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] agachando;
    public Sprite[] bote;
    public Sprite[] uivando;

    private Estado estado = Estado.Passeando;
    private float timer;
    private Vector2 direcao = Vector2.right;
    private float sentidoRonda = 1f;
    private float recargaBote = 1.5f;
    private float recargaNevoa;
    private Color corAntesDaNevoa;

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaBote -= Time.deltaTime;
        recargaNevoa -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Passeando:
                if (timer <= 0f)
                {
                    direcao = Random.insideUnitCircle.normalized;
                    timer = Random.Range(1.5f, 3f);
                }
                VelocidadeDesejada = direcao * velocidadePasseio;
                Olhar(direcao);
                Tocar(andando, 6f);
                if (JogadorVivo && DistanciaJogador < raioDeteccao)
                {
                    estado = Estado.Uivando;
                    timer = 0.8f;
                    AlertarMatilha();
                }
                break;

            case Estado.Uivando:
                VelocidadeDesejada = Vector2.zero;
                Olhar(DirecaoJogador);
                Tocar(uivando, 4f);
                if (timer <= 0f) ComecarRonda();
                break;

            case Estado.Rondando:
                if (!JogadorVivo || DistanciaJogador > raioDeteccao * 1.8f)
                {
                    estado = Estado.Passeando;
                    break;
                }
                // Gira em volta do jogador e corrige a distância aos poucos.
                Vector2 paraJogador = DirecaoJogador;
                Vector2 tangente = new Vector2(-paraJogador.y, paraJogador.x) * sentidoRonda;
                float erro = Mathf.Clamp(DistanciaJogador - distanciaRonda, -1f, 1f);
                VelocidadeDesejada = (tangente * 0.8f + paraJogador * erro).normalized * velocidadeRonda;
                Olhar(paraJogador);
                Tocar(andando, 10f);
                if (timer <= 0f)
                {
                    sentidoRonda = -sentidoRonda;   // troca de lado de vez em quando
                    timer = Random.Range(1.5f, 3f);
                }
                if (recargaBote <= 0f && DistanciaJogador < 4.5f)
                {
                    estado = Estado.Agachando;
                    timer = 0.45f;
                }
                break;

            case Estado.Agachando:
                VelocidadeDesejada = Vector2.zero;
                direcao = DirecaoJogador;   // mira até o último instante
                Olhar(direcao);
                Tocar(agachando, 8f);
                if (timer <= 0f)
                {
                    estado = Estado.Bote;
                    timer = 0.35f;
                }
                break;

            case Estado.Bote:
                VelocidadeDesejada = direcao * velocidadeBote;
                Tocar(bote, 10f);
                if (AcertarJogador((Vector2)transform.position + direcao * 0.5f, 0.8f, dano) || timer <= 0f)
                {
                    estado = Estado.Recuando;
                    timer = 0.5f;
                    recargaBote = Random.Range(2f, 3.5f);
                }
                break;

            case Estado.Recuando:
                VelocidadeDesejada = -DirecaoJogador * 2.5f;
                Olhar(DirecaoJogador);
                Tocar(andando, 8f);
                if (timer <= 0f) ComecarRonda();
                break;

            case Estado.Nevoa:
                VelocidadeDesejada = direcao * 7f;
                Tocar(andando, 14f);
                if (timer <= 0f)
                {
                    vida.Invulneravel = false;
                    corBase = corAntesDaNevoa;
                    ComecarRonda();
                }
                break;
        }
    }

    private void ComecarRonda()
    {
        estado = Estado.Rondando;
        timer = Random.Range(1.5f, 3f);
        sentidoRonda = Random.value < 0.5f ? 1f : -1f;
    }

    // O uivo acorda os lobos que ainda estão passeando por perto.
    private void AlertarMatilha()
    {
        EfeitoMasmorra.Anel(transform.position, new Color(0.8f, 0.9f, 1f, 0.6f), 3f, 0.6f);
        foreach (InimigoLobo outro in FindObjectsByType<InimigoLobo>(FindObjectsSortMode.None))
        {
            if (outro == this || outro.estado != Estado.Passeando) continue;
            if (Vector2.Distance(outro.transform.position, transform.position) > 7f) continue;
            outro.ComecarRonda();
        }
    }

    protected override void AoSerFerido(int quanto)
    {
        base.AoSerFerido(quanto);
        if (estado == Estado.Passeando)
        {
            ComecarRonda();
            AlertarMatilha();
        }
        // Passo da Névoa: 40% de chance, no máximo a cada 4 s.
        if (vida.CurrentHealth > 0 && recargaNevoa <= 0f && Random.value < 0.4f)
        {
            recargaNevoa = 4f;
            Vector2 lado = new Vector2(-DirecaoJogador.y, DirecaoJogador.x) * (Random.value < 0.5f ? 1f : -1f);
            direcao = (lado - DirecaoJogador * 0.5f).normalized;
            estado = Estado.Nevoa;
            timer = 0.35f;
            vida.Invulneravel = true;
            corAntesDaNevoa = corBase;
            corBase = new Color(corBase.r, corBase.g, corBase.b, 0.3f);
            EfeitoMasmorra.Anel(transform.position, new Color(0.85f, 0.92f, 1f, 0.7f), 1.2f, 0.35f);
        }
    }
}
