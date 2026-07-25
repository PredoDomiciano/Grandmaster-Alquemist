using UnityEngine;
using UnityEngine.Tilemaps;

public class PlayerWateringCan : MonoBehaviour
{
    private Player player; 
    private Animator myAnimator;
    private PlayerControls playerControls;

    [Header("Configurações do Tilemap")]
    [SerializeField] private Tilemap groundTilemap;
    
    // Listas de arquivos: O que o regador procura (Terra Seca) e no que ele transforma (Terra Molhada)
    [SerializeField] private TileBase[] dirtTiles; 
    [SerializeField] private TileBase[] wateredDirtTiles;  

    private void Awake()
    {
        player = GetComponent<Player>();
        myAnimator = GetComponent<Animator>();
        playerControls = new PlayerControls();
    }

    private void OnEnable()
    {
        playerControls.Enable();
        
        // ATENÇÃO: Estou assumindo que você criou uma ação chamada "Water" no seu Input System!
        // Se o nome do botão for diferente (ex: WateringCan), mude a palavra "Water" abaixo.
        playerControls.Player.Water.started += WaterInput; 
    }

    private void OnDisable()
    {
        playerControls.Player.Water.started -= WaterInput;
        playerControls.Disable();
    }

    private void WaterInput(UnityEngine.InputSystem.InputAction.CallbackContext context)
    {
        // Trava de segurança do script principal
        if (player.isDead || player.isAttacking) return; 

        player.isAttacking = true; 
        
        // Chama a animação do regador lá no Animator
        myAnimator.SetTrigger("UseWateringCan"); 
    }

    // Função para ser chamada pelo Animation Event no frame em que a água cai no chão
    public void UseWateringCanHit()
    {
        if (groundTilemap == null) return;

        // Pega a posição exata do attackPoint e converte para o "quadradinho" do Tilemap
        Vector3Int cellPosition = groundTilemap.WorldToCell(player.attackPoint.position);
        cellPosition.z = 0; 

        TileBase clickedTile = groundTilemap.GetTile(cellPosition);

        // Se clicou em um tile E esse tile for uma terra seca...
        if (clickedTile != null && IsDirtTile(clickedTile))
        {
            // Escolhe uma textura de terra molhada aleatória da sua lista (caso você tenha mais de uma)
            int randomIndex = Random.Range(0, wateredDirtTiles.Length);
            TileBase chosenWateredDirt = wateredDirtTiles[randomIndex];
            
            // Troca a terra seca pela terra molhada no mapa!
            groundTilemap.SetTile(cellPosition, chosenWateredDirt);
        }
    }

    // Função auxiliar que checa se o tile tocado faz parte da sua lista de terras secas
    private bool IsDirtTile(TileBase tileToCheck)
    {
        foreach (TileBase dirt in dirtTiles)
        {
            if (tileToCheck == dirt)
            {
                return true; 
            }
        }
        return false; 
    }
}