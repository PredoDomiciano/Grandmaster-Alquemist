using UnityEngine;
using UnityEngine.Tilemaps;

public class PlayerHoe : MonoBehaviour
{
    private Player player; 
    private Animator myAnimator;
    private PlayerControls playerControls;

    [Header("Configurações do Tilemap")]
    [SerializeField] private Tilemap groundTilemap;
    
    // Os colchetes [] transformam a variável numa Lista (Array) que aceita vários arquivos
    [SerializeField] private TileBase[] grassTiles; 
    [SerializeField] private TileBase[] dirtTiles;  

    private void Awake()
    {
        player = GetComponent<Player>();
        myAnimator = GetComponent<Animator>();
        playerControls = new PlayerControls();
    }

    private void OnEnable()
    {
        playerControls.Enable();
        playerControls.Player.Hoe.started += HoeInput; 
    }

    private void OnDisable()
    {
        playerControls.Player.Hoe.started -= HoeInput;
        playerControls.Disable();
    }

    private void HoeInput(UnityEngine.InputSystem.InputAction.CallbackContext context)
    {
        if (player.isDead || player.isAttacking) return; 

        player.isAttacking = true; 
        myAnimator.SetTrigger("UseHoe"); 
    }

    // Função chamada pelo Animation Event
   public void UseHoeHit()
    {
        if (groundTilemap == null) return;

        Vector3Int cellPosition = groundTilemap.WorldToCell(player.attackPoint.position);
        
        // A LINHA MÁGICA: Garante que a alteração seja feita na mesma camada da tela!
        cellPosition.z = 0; 

        TileBase clickedTile = groundTilemap.GetTile(cellPosition);

        if (clickedTile != null && IsGrassTile(clickedTile))
        {
            int randomIndex = Random.Range(0, dirtTiles.Length);
            TileBase chosenDirt = dirtTiles[randomIndex];
            
            groundTilemap.SetTile(cellPosition, chosenDirt);
        }
    }

    // Função auxiliar que checa se o tile tocado faz parte da sua lista de gramas
    private bool IsGrassTile(TileBase tileToCheck)
    {
        foreach (TileBase grass in grassTiles)
        {
            if (tileToCheck == grass)
            {
                return true; // Achou! É uma grama.
            }
        }
        return false; // Não está na lista de gramas.
    }
}