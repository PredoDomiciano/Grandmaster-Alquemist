using UnityEngine;

// Slime de Sangue (Fera Espiritual de 2º Grau, andares 11-19).
//  - Anda aos pulinhos (encosta = dano).
//  - Salto de Sangue: marca o chão onde o jogador está, pula alto e cai em
//    cima da marca (dano em área). Dá tempo de sair da marca.
//  - Ao morrer, o grande se divide em dois filhotes (menores, sem salto).
//  - Derruba Essência de Sangue (fertilizante do reino Condensação de Sangue).
public class InimigoSlime : InimigoBase
{
    private enum Estado { Pulando, Mirando, Saltando, Pousando }

    private const float DuracaoPulo = 0.7f;
    private const float DuracaoSalto = 1f;
    private const float RaioQueda = 1.3f;

    [Header("Movimento")]
    public float velocidadePulo = 2.4f;
    [Tooltip("Filhote: nasce da divisão, é menor, não salta alto e não se divide.")]
    public bool filhote;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] pulando;    // amassa, estica, no ar, pousa
    public Sprite[] mirando;
    public Sprite[] noAr;
    public Sprite[] pousando;
    public Transform sombra;

    private Estado estado = Estado.Pulando;
    private float timer;
    private float fasePulo;
    private Vector2 direcao = Vector2.right;
    private Vector2 origem, alvo;
    private float recargaSalto = 2f;
    private float altura;
    private Vector3 escalaSombra = Vector3.one;

    protected override void Awake()
    {
        base.Awake();
        if (sombra != null) escalaSombra = sombra.localScale;
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaSalto -= Time.deltaTime;
        bool vendo = JogadorVivo && DistanciaJogador < raioDeteccao;

        switch (estado)
        {
            case Estado.Pulando:
                // Ciclo do pulinho: amassa parado, depois sai do chão andando.
                fasePulo += Time.deltaTime / DuracaoPulo;
                if (fasePulo >= 1f)
                {
                    fasePulo = 0f;
                    direcao = vendo ? DirecaoJogador : Random.insideUnitCircle.normalized;
                    Olhar(direcao);
                }
                bool noChao = fasePulo < 0.25f;
                VelocidadeDesejada = noChao ? Vector2.zero : direcao * velocidadePulo * (vendo ? 1f : 0.5f);
                altura = noChao ? 0f : Mathf.Sin((fasePulo - 0.25f) / 0.75f * Mathf.PI) * 0.3f;
                Tocar(pulando, 4f / DuracaoPulo);
                AcertarJogador(transform.position, 0.6f, dano);

                if (!filhote && vendo && recargaSalto <= 0f && DistanciaJogador < 6f && fasePulo < 0.05f)
                {
                    estado = Estado.Mirando;
                    timer = 0.6f;
                    alvo = PosicaoJogador;
                    EfeitoMasmorra.Marca(alvo, new Color(0.95f, 0.2f, 0.25f), RaioQueda, 0.6f + DuracaoSalto);
                }
                break;

            case Estado.Mirando:
                VelocidadeDesejada = Vector2.zero;
                altura = 0f;
                Olhar(alvo - (Vector2)transform.position);
                Tocar(mirando, 6f);
                if (timer <= 0f)
                {
                    estado = Estado.Saltando;
                    timer = DuracaoSalto;
                    origem = transform.position;
                }
                break;

            case Estado.Saltando:
                VelocidadeDesejada = (alvo - origem) / DuracaoSalto;
                altura = Mathf.Sin((1f - Mathf.Max(0f, timer) / DuracaoSalto) * Mathf.PI) * 2.5f;
                Tocar(noAr, 1f);
                if (timer <= 0f)
                {
                    estado = Estado.Pousando;
                    timer = 0.6f;
                    altura = 0f;
                    EfeitoMasmorra.Anel(transform.position, new Color(0.9f, 0.15f, 0.2f, 0.85f), RaioQueda, 0.4f);
                    AcertarJogador(transform.position, RaioQueda, Mathf.RoundToInt(dano * 1.4f));
                }
                break;

            case Estado.Pousando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(pousando, 4f, false);
                if (timer <= 0f)
                {
                    estado = Estado.Pulando;
                    fasePulo = 0f;
                    recargaSalto = Random.Range(3f, 5f);
                }
                break;
        }

        visual.transform.localPosition = new Vector3(0f, altura, 0f);
        if (sombra != null) sombra.localScale = escalaSombra * Mathf.Lerp(1f, 0.55f, altura / 2.5f);
    }

    protected override void AoMorrer()
    {
        base.AoMorrer();
        if (filhote) return;
        GameObject prefab = Resources.Load<GameObject>("Inimigos/Slime");
        if (prefab == null) return;
        for (int i = 0; i < 2; i++)
        {
            Vector3 lado = new Vector3(i == 0 ? -0.5f : 0.5f, 0f, 0f);
            GameObject go = Instantiate(prefab, transform.position + lado, Quaternion.identity, transform.parent);
            go.name = name + " (filhote)";
            OrdenarPelaBase.Ajustar(go);
            go.transform.localScale = transform.localScale * 0.6f;
            var filho = go.GetComponent<InimigoSlime>();
            filho.filhote = true;
            filho.dano = Mathf.Max(1, dano / 2);
            filho.corBase = corBase;
            filho.chanceNucleo = 0f;
            filho.chanceCristal = 0f;
            filho.chanceExtra = 0f;
            var vidaFilho = go.GetComponent<EnemyHealth>();
            vidaFilho.MultiplicarVida(vida.MaxHealth * 0.35f / vidaFilho.MaxHealth);
            filho.recuo = new Vector2(lado.x * 8f, 0f);   // espirram para os lados
        }
    }
}
