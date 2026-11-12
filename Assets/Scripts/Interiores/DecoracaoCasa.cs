using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Decoração da casa da jogadora. Dentro da casa:
//  - botão direito em um móvel: ele vai para a mochila;
//  - com um móvel na mão: aparece a prévia no mouse (verde pode, vermelha não
//    pode) e o clique esquerdo coloca;
//  - E perto de um baú ou caldeirão: usa (MovelUsavel). Baú com itens não pode
//    ser guardado.
// Na fazenda vale o mesmo só para os móveis marcados com foraDeCasa, ao alcance
// da jogadora.
// As posições ficam no EstadoMundo, com o resto do save.
public class DecoracaoCasa : MonoBehaviour
{
    private const string CenaFazenda = "MainFarm";
    private const string NomeInterior = "Interior_CasaJogadora";
    private const float Grade = 0.25f;
    private const float AlcanceUso = 2.2f;   // do centro da base do móvel até os pés da jogadora
    private const float AlcanceFora = 4f;    // até onde ela pega e coloca móveis na fazenda
    private static readonly Vector3 AtePes = new Vector3(0f, -0.9f, 0f);   // o pivô da jogadora fica no meio do corpo

    // Cômodo gerado em (300,300), de 14x9 (GeradorInteriores).
    private static readonly Rect Comodo = Rect.MinMaxRect(299f, 298f, 315f, 313f);
    private static readonly Rect Chao = Rect.MinMaxRect(300.2f, 300.1f, 313.8f, 308.5f);
    private static readonly Rect Passagem = Rect.MinMaxRect(305.8f, 299f, 308.2f, 302f);

    private static readonly Color CorPode = new Color(0.6f, 1f, 0.6f, 0.75f);
    private static readonly Color CorNaoPode = new Color(1f, 0.45f, 0.45f, 0.75f);

    private Transform jogadora;
    private InventoryManager mochila;
    private SpriteRenderer previa;
    private ItemMovel itemPrevia;
    private Vector2 posicaoPrevia;
    private bool podeColocar;
    private MovelUsavel usavelPerto;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Registrar()
    {
        SceneManager.sceneLoaded += (cena, modo) =>
        {
            if (cena.name == CenaFazenda) new GameObject("Decoracao da Casa").AddComponent<DecoracaoCasa>();
        };
    }

    // Monta a casa como estava salva (chamado pelo EstadoMundo).
    public static void Restaurar(System.Collections.Generic.List<MovelSalvo> moveis)
    {
        foreach (MovelCasa movel in MovelCasa.Todos.ToArray()) DestroyImmediate(movel.gameObject);
        foreach (MovelSalvo m in moveis)
        {
            if (!(RegistroItens.Item(m.item) is ItemMovel item)) continue;
            GameObject novo = Criar(item, new Vector2(m.x, m.y));
            BauCasa bau = novo.GetComponent<BauCasa>();
            if (bau != null) bau.Importar(m.conteudo);
            CanalizadorQi canal = novo.GetComponent<CanalizadorQi>();
            if (canal != null) canal.DefinirCarga(m.carga);
        }
    }

    private static GameObject Criar(ItemMovel item, Vector2 posicao)
    {
        GameObject raiz = GameObject.Find(NomeInterior);
        GameObject novo = Instantiate(item.prefab, posicao, Quaternion.identity, raiz != null ? raiz.transform : null);
        if (item.name == BauCasa.NomeItem) novo.AddComponent<BauCasa>();
        else if (item.name == CaldeiraoCasa.NomeItem) novo.AddComponent<CaldeiraoCasa>();
        else if (item.name == CanalizadorQi.NomeItem) novo.AddComponent<CanalizadorQi>();
        OrdenarPelaBase.Ajustar(novo);
        return novo;
    }

    private void Start()
    {
        GameObject go = GameObject.FindGameObjectWithTag("Player");
        if (go == null) return;
        jogadora = go.transform;
        mochila = go.GetComponent<InventoryManager>();

        previa = new GameObject("Previa do Movel").AddComponent<SpriteRenderer>();
        previa.transform.SetParent(transform, false);
        previa.sortingOrder = 30;
        previa.enabled = false;

        // Área 5x5 que o canalizador de Qi vai regar (aparece ao posicioná-lo).
        areaPrevia = new GameObject("Area do Canalizador").AddComponent<SpriteRenderer>();
        areaPrevia.transform.SetParent(previa.transform, false);
        areaPrevia.sprite = CanalizadorQi.SpriteArea();
        areaPrevia.sortingOrder = 29;
        areaPrevia.enabled = false;
    }

    private SpriteRenderer areaPrevia;

    // Centro da célula do chão sob a base do canalizador (a rega usa essa célula).
    private static Vector3 CentroDaCelula(Vector2 posicao)
    {
        FarmManager fazenda = FindAnyObjectByType<FarmManager>();
        if (fazenda == null || fazenda.GroundTilemap == null) return posicao;
        return fazenda.GroundTilemap.GetCellCenterWorld(PlayerActionArea.CelulaDesenhadaEm(fazenda.GroundTilemap, posicao));
    }

    private void Update()
    {
        if (mochila == null || Time.timeScale == 0f || DialogoMasmorra.Aberto)
        {
            previa.enabled = false;
            MarcarUsavel(null);
            return;
        }

        MarcarUsavel(MaisPerto());
        if (usavelPerto != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) usavelPerto.Usar();

        bool dentro = Comodo.Contains(jogadora.position);
        ItemMovel naMao = mochila.SelectedItem as ItemMovel;
        if (naMao != null && !dentro && !naMao.foraDeCasa) naMao = null;
        AtualizarPrevia(naMao, dentro);

        Mouse mouse = Mouse.current;
        if (mouse == null || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())) return;

        if (mouse.rightButton.wasPressedThisFrame) Pegar(dentro);
        if (mouse.leftButton.wasPressedThisFrame && naMao != null && podeColocar) Colocar(naMao);
    }

    private static Vector2 MouseNoMundo()
    {
        return Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
    }

    // Acende a tecla E só no móvel que o E usaria.
    private void MarcarUsavel(MovelUsavel usavel)
    {
        if (usavel == usavelPerto) return;
        if (usavelPerto != null) usavelPerto.Aviso.Mostrar(false);
        usavelPerto = usavel;
        if (usavelPerto != null) usavelPerto.Aviso.Mostrar(true);
    }

    private MovelUsavel MaisPerto()
    {
        MovelUsavel escolhido = null;
        float melhor = AlcanceUso;
        foreach (MovelCasa movel in MovelCasa.Todos)
        {
            MovelUsavel usavel = movel.GetComponent<MovelUsavel>();
            if (usavel == null) continue;
            float distancia = Vector2.Distance(jogadora.position + AtePes, movel.transform.position);
            if (distancia < melhor)
            {
                melhor = distancia;
                escolhido = usavel;
            }
        }

        return escolhido;
    }

    private void Pegar(bool dentro)
    {
        Vector2 ponto = MouseNoMundo();
        if (!dentro && Vector2.Distance(jogadora.position, ponto) > AlcanceFora) return;

        MovelCasa escolhido = null;
        int melhor = int.MinValue;
        foreach (MovelCasa movel in MovelCasa.Todos)
        {
            if (!dentro && !movel.item.foraDeCasa) continue;

            SpriteRenderer sr = movel.GetComponent<SpriteRenderer>();
            if (sr == null || !sr.bounds.Contains(new Vector3(ponto.x, ponto.y, sr.bounds.center.z))) continue;
            if (sr.sortingOrder > melhor)
            {
                melhor = sr.sortingOrder;
                escolhido = movel;
            }
        }

        if (escolhido == null) return;

        BauCasa bau = escolhido.GetComponent<BauCasa>();
        if (bau != null && !bau.Vazio)
        {
            AvisoTela.Mostrar("Baú com itens", "Esvazie o baú antes de guardá-lo.", TemaUI.VermelhoAviso, 2f);
            return;
        }

        if (mochila.AddItem(escolhido.item, 1))
        {
            Destroy(escolhido.gameObject);
        }
        else
        {
            AvisoTela.Mostrar("Mochila cheia", "Abra espaço para guardar este móvel.", TemaUI.VermelhoAviso, 2f);
        }
    }

    private void Colocar(ItemMovel item)
    {
        Criar(item, posicaoPrevia);
        mochila.ConsumirSelecionado(1);
    }

    private void AtualizarPrevia(ItemMovel item, bool dentro)
    {
        if (item == null || item.prefab == null || Mouse.current == null)
        {
            previa.enabled = false;
            if (areaPrevia != null) areaPrevia.enabled = false;
            return;
        }

        if (itemPrevia != item)
        {
            itemPrevia = item;
            previa.sprite = item.prefab.GetComponent<SpriteRenderer>().sprite;
        }

        Vector2 ponto = MouseNoMundo();
        float x = Mathf.Round(ponto.x / Grade) * Grade, y = Mathf.Round(ponto.y / Grade) * Grade;
        Vector2 meio = previa.sprite.bounds.size * 0.5f;
        posicaoPrevia = !dentro ? new Vector2(x, y) : new Vector2(
            Mathf.Clamp(x, Chao.xMin + meio.x, Chao.xMax - meio.x),
            item.naParede ? item.alturaParede : Mathf.Clamp(y, Chao.yMin, Chao.yMax));

        podeColocar = item.naParede ? ParedeLivre(item) : ChaoLivre(item);
        if (!dentro && Vector2.Distance(jogadora.position, posicaoPrevia) > AlcanceFora) podeColocar = false;
        previa.transform.position = posicaoPrevia;
        previa.color = podeColocar ? CorPode : CorNaoPode;
        previa.enabled = true;

        bool canal = item.name == CanalizadorQi.NomeItem && !dentro;
        if (areaPrevia != null)
        {
            areaPrevia.enabled = canal;
            if (canal) areaPrevia.transform.position = CentroDaCelula(posicaoPrevia);
        }
    }

    private bool ParedeLivre(ItemMovel item)
    {
        float largura = previa.sprite.bounds.size.x;
        foreach (MovelCasa movel in MovelCasa.Todos)
        {
            if (!movel.item.naParede) continue;
            float distancia = Mathf.Abs(movel.transform.position.x - posicaoPrevia.x);
            float outra = movel.GetComponent<SpriteRenderer>().bounds.size.x;
            if (distancia < (largura + outra) * 0.5f) return false;
        }
        return true;
    }

    // Ocupa o lugar de quê? Usa o colisor sólido do móvel; a cama, que só tem
    // gatilho, usa a parte de baixo do desenho. Tapete e almofada não ocupam.
    private bool ChaoLivre(ItemMovel item)
    {
        Rect pegada;
        if (!Pegada(item, out pegada)) return true;
        if (pegada.Overlaps(Passagem)) return false;

        foreach (Collider2D c in Physics2D.OverlapBoxAll(pegada.center, pegada.size, 0f))
        {
            if (!c.isTrigger) return false;
        }
        return true;
    }

    private bool Pegada(ItemMovel item, out Rect pegada)
    {
        pegada = default;
        var caixa = item.prefab.GetComponent<BoxCollider2D>();
        if (caixa != null && !caixa.isTrigger)
        {
            Vector2 centro = posicaoPrevia + caixa.offset;
            pegada = new Rect(centro - caixa.size * 0.5f, caixa.size);
            return true;
        }
        if (item.prefab.GetComponent<CamaInterativa>() == null) return false;

        Vector2 tamanho = previa.sprite.bounds.size;
        pegada = new Rect(posicaoPrevia.x - tamanho.x * 0.5f, posicaoPrevia.y, tamanho.x, tamanho.y * 0.6f);
        return true;
    }
}
