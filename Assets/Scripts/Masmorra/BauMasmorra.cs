using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

// Caixa de suprimentos deixada pelos antigos mineiros: com a jogadora perto,
// a tecla E abre, entrega um item sorteado e troca o desenho pela caixa vazia.
[RequireComponent(typeof(SpriteRenderer))]
public class BauMasmorra : MonoBehaviour
{
    public int Id;
    public ItemData[] Recompensas;
    public float Raio = 1.5f;

    private bool aberto;
    private Sprite spriteAberto;
    private Transform jogadora;
    private AvisoTecla aviso;

    public void Configurar(int id, ItemData[] recompensas, bool jaAberto, Sprite desenhoAberto)
    {
        Id = id;
        Recompensas = recompensas;
        spriteAberto = desenhoAberto;
        if (jaAberto)
        {
            MarcarAberto();
        }
    }

    private void Start()
    {
        Player p = FindAnyObjectByType<Player>();
        jogadora = p != null ? p.transform : null;

        float topo = GetComponent<SpriteRenderer>().bounds.max.y - transform.position.y;
        aviso = AvisoTecla.Criar(transform, topo + 0.15f);
    }

    private void Update()
    {
        bool perto = !aberto && jogadora != null && Time.timeScale != 0f &&
            Vector2.Distance(jogadora.position, transform.position) <= Raio;
        aviso.Mostrar(perto);

        if (!perto || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
        {
            return;
        }

        InventoryManager inventario = jogadora.GetComponentInParent<InventoryManager>();
        if (inventario == null)
        {
            inventario = jogadora.GetComponentInChildren<InventoryManager>();
        }

        if (inventario != null && Recompensas != null && Recompensas.Length > 0)
        {
            ItemData item = Recompensas[Random.Range(0, Recompensas.Length)];
            int quantidade = Random.Range(1, 4);
            if (item != null)
            {
                if (!inventario.AddItem(item, quantidade))
                {
                    Debug.Log("Inventário cheio: libere espaço para abrir a caixa.");
                    return;
                }
                Debug.Log($"Caixa aberta: {quantidade}x {item.itemName}.");
            }
        }

        MarcarAberto();
        GerenciadorMasmorra.Instancia?.RegistrarBauAberto(Id);
    }

    private void MarcarAberto()
    {
        aberto = true;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (spriteAberto != null)
        {
            sr.sprite = spriteAberto;
        }
        else
        {
            sr.color = new Color(0.55f, 0.55f, 0.6f);
        }

        Light2D luz = GetComponentInChildren<Light2D>();
        if (luz != null)
        {
            luz.enabled = false;
        }
    }
}
