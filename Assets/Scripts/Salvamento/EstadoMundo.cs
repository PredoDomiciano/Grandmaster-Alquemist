using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class SlotSalvo
{
    public string item;      // nome do asset do ItemData ("" = vazio)
    public int quantidade;
}

[Serializable]
public class CelulaSalva
{
    public int x, y;
    public bool molhada;
    public bool qi;          // molhada com água de Qi (reino 1)
}

[Serializable]
public class NpcSalvo
{
    public string id;
    public int diasConversados;   // dias diferentes em que conversou (libera as falas secretas)
    public int ultimoDia;
}

[Serializable]
public class PlantaSalva
{
    public string planta;    // nome do asset do CropData
    public int x, y;
    public int diasRegados;
    public bool adubada, mutante;   // Essência de Sangue (reino 2)
}

[Serializable]
public class TroncoSalvo
{
    public string id;        // cena + nome do tronco antigo
    public int diaCortado;
}

[Serializable]
public class MovelSalvo
{
    public string item;      // nome do asset do ItemMovel
    public float x, y;
    public List<SlotSalvo> conteudo = new List<SlotSalvo>();   // só o baú usa (ver BauCasa)
    public int carga;        // dias de Qi do canalizador (ver CanalizadorQi)
}

[Serializable]
public class DadosJogo
{
    public int dia = 1, hora = 6, minuto = 0;
    public int vida, estamina, qi;
    public float toxicidade;
    public int nivelCultivo;         // 0 = humano comum (ver Cultivo)
    public float qiCultivo;
    public List<EntradaFundacao> fundacao = new List<EntradaFundacao>();   // rompimentos de reino (ver Fundacao)
    public List<string> receitasConhecidas = new List<string>();        // receitas de avanço aprendidas (ver ReceitasConhecidas)
    public int pedrasEspirituais;                     // dinheiro (ver Dinheiro)
    public List<NpcSalvo> npcs = new List<NpcSalvo>(); // conversas com os moradores (ver MemoriaNpcs)
    public List<SlotSalvo> inventario = new List<SlotSalvo>();
    public List<CelulaSalva> solo = new List<CelulaSalva>();
    public List<PlantaSalva> plantas = new List<PlantaSalva>();
    public bool fazendaRegistrada;   // já guardou a fazenda alguma vez (senão não mexe no solo)
    public List<MovelSalvo> moveis = new List<MovelSalvo>();   // casa da jogadora (ver DecoracaoCasa)
    public List<TroncoSalvo> troncosCortados = new List<TroncoSalvo>();   // troncos antigos (ver TroncoAntigo)

    // Tela de criação de personagem (ver TelaCriarPersonagem). Save antigo vem vazio:
    // sem skin, a jogadora fica com a arte de sempre.
    public string nome = "", nomeFazenda = "", favorito = "";
    public string skin = "";   // id da SkinJogador (Resources/Skins)

    // Escola de técnicas (ver Escolas): 0 = nenhuma; técnicas = um bit por tecla (Z = bit 0).
    public int escola, tecnicas;

    // Lições do tutorial já mostradas (ver Interface/Tutorial).
    public List<string> tutoriais = new List<string>();

    // Clima (ver Ambiente/Clima): semente do sorteio dos dias de chuva (0 = ainda não sorteada)
    // e o dia que o F10 forçou com chuva ou sol (0 = nenhum).
    public int sementeClima, diaClimaForcado;
    public bool climaForcadoChuva;
}

// Estado do mundo que precisa sobreviver às trocas de cena e ao fechar o jogo.
// Antes, o relógio voltava para 06:00 do dia 1 a cada cena, e a terra arada e
// as plantas sumiam ao sair da fazenda (tudo morava só na cena).
//
//  - Em memória (Atual): copiado da cena o tempo todo (relógio, vida) e, na
//    cena da fazenda, a cada meio segundo e antes de cada troca de cena (solo
//    e plantas). Ao carregar qualquer cena, é aplicado de volta.
//  - Em disco (jogo.json): gravado ao dormir; o "Continuar" do menu lê.
//  - O inventário já passava entre cenas (InventoryPersistente); aqui ele só
//    é convertido para texto no save e de volta ao carregar.
public static class EstadoMundo
{
    private const string NomeArquivo = "jogo.json";

    public static DadosJogo Atual { get; private set; }
    public static string Caminho => Path.Combine(Application.persistentDataPath, NomeArquivo);
    public static bool ExisteSave => File.Exists(Caminho);

    private static float proximaCapturaFazenda;
    private static bool aplicando;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Iniciar()
    {
        SceneManager.sceneLoaded += (cena, modo) =>
        {
            // O cultivo vem antes: define a vida máxima que o Aplicar restaura.
            Cultivo.PrepararCena();
            Aplicar();
        };
        var go = new GameObject("Estado do Mundo");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<Sincronizador>();
    }

    // ------------------------------------------------------------------
    // Novo jogo / continuar / salvar
    // ------------------------------------------------------------------

    public static void NovoJogo()
    {
        Atual = null;
        Escolas.Resetar();
        Cultivo.Resetar();
        ReceitasConhecidas.Carregar(null);
        Dinheiro.Carregar(0);
        MemoriaNpcs.Importar(null);
        InventoryPersistente.slotsSalvos = null;
        PersistenciaMasmorra.Resetar();
        try { if (File.Exists(Caminho)) File.Delete(Caminho); } catch (Exception e) { Debug.LogWarning("[Save] " + e.Message); }
    }

    // Chamado pela tela de criação logo depois do NovoJogo.
    public static void DefinirPersonagem(string nome, string fazenda, string favorito, string skin)
    {
        if (Atual == null) Atual = new DadosJogo();
        Atual.nome = nome ?? "";
        Atual.nomeFazenda = fazenda ?? "";
        Atual.favorito = favorito ?? "";
        Atual.skin = skin ?? "";
    }

    public static bool CarregarDoDisco()
    {
        if (!ExisteSave) return false;
        try
        {
            Atual = JsonUtility.FromJson<DadosJogo>(File.ReadAllText(Caminho));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Não foi possível ler o save: " + e.Message);
            return false;
        }

        Fundacao.Carregar(Atual.fundacao);
        ReceitasConhecidas.Carregar(Atual.receitasConhecidas);
        Escolas.Carregar(Atual.escola, Atual.tecnicas);
        Cultivo.Carregar(Atual.nivelCultivo, Atual.qiCultivo);
        Dinheiro.Carregar(Atual.pedrasEspirituais);
        MemoriaNpcs.Importar(Atual.npcs);

        // Inventário: texto -> slots (o InventoryManager usa isso ao nascer).
        var slots = new List<InventorySlot>();
        foreach (SlotSalvo s in Atual.inventario)
        {
            ItemData item = RegistroItens.Item(s.item);
            slots.Add(new InventorySlot(item, item != null ? s.quantidade : 0));
        }
        InventoryPersistente.slotsSalvos = slots.Count > 0 ? slots : null;
        return true;
    }

    public static void SalvarNoDisco()
    {
        Capturar();
        if (Atual == null) return;

        Atual.inventario.Clear();
        InventoryManager inv = UnityEngine.Object.FindAnyObjectByType<InventoryManager>();
        List<InventorySlot> slots = inv != null ? inv.slots : InventoryPersistente.slotsSalvos;
        if (slots != null)
        {
            foreach (InventorySlot s in slots)
            {
                Atual.inventario.Add(new SlotSalvo { item = s != null && s.item != null ? s.item.name : "", quantidade = s != null ? s.amount : 0 });
            }
        }

        try
        {
            File.WriteAllText(Caminho, JsonUtility.ToJson(Atual, true));
            PersistenciaMasmorra.Salvar();
            Debug.Log("[Save] Jogo salvo em " + Caminho);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Não foi possível salvar: " + e.Message);
        }
    }

    // ------------------------------------------------------------------
    // Cena -> memória
    // ------------------------------------------------------------------

    // Chamado antes de trocar de cena (e periodicamente pelo Sincronizador).
    public static void Capturar()
    {
        if (aplicando) return;
        if (Atual == null) Atual = new DadosJogo();

        if (TimeManager.Instance != null)
        {
            Atual.dia = TimeManager.Instance.day;
            Atual.hora = TimeManager.Instance.hour;
            Atual.minuto = TimeManager.Instance.minute;
        }

        Atual.nivelCultivo = Cultivo.Nivel;
        Atual.qiCultivo = Cultivo.Qi;
        Atual.fundacao = Fundacao.Exportar();
        Atual.receitasConhecidas = ReceitasConhecidas.Exportar();
        Atual.escola = (int)Escolas.Atual;
        Atual.tecnicas = Escolas.Mascara;
        Atual.pedrasEspirituais = Dinheiro.Pedras;
        Atual.npcs = MemoriaNpcs.Exportar();

        PlayerHealth vida = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
        if (vida != null && !vida.IsDead)
        {
            Atual.vida = vida.CurrentHealth;
            Atual.estamina = vida.CurrentStamina;
            Atual.qi = vida.CurrentQi;
            Atual.toxicidade = vida.Toxicity;
        }
        else if (vida != null)
        {
            // Morreu: zera, e o RestaurarVitais ignora zeros -> renasce cheia.
            Atual.vida = Atual.estamina = Atual.qi = 0;
        }

        CapturarFazenda();
    }

    // ------------------------------------------------------------------
    // Troncos antigos (reino 3): cortado fica fora por alguns dias.
    // ------------------------------------------------------------------

    public static int DiaAtual => TimeManager.Instance != null ? TimeManager.Instance.day : (Atual != null ? Atual.dia : 1);

    public static void MarcarTroncoCortado(string id)
    {
        if (Atual == null) Atual = new DadosJogo();
        Atual.troncosCortados.RemoveAll(t => t.id == id);
        Atual.troncosCortados.Add(new TroncoSalvo { id = id, diaCortado = DiaAtual });
    }

    // Ainda está cortado? Depois de "dias" dias ele volta (e sai da lista).
    public static bool TroncoCortado(string id, int dias)
    {
        if (Atual == null) return false;
        TroncoSalvo t = Atual.troncosCortados.Find(x => x.id == id);
        if (t == null) return false;
        if (DiaAtual - t.diaCortado < dias) return true;
        Atual.troncosCortados.Remove(t);
        return false;
    }

    private static void CapturarFazenda()
    {
        FarmManager fazenda = UnityEngine.Object.FindAnyObjectByType<FarmManager>();
        if (fazenda == null || fazenda.GroundTilemap == null || !EhCenaDaFazenda(fazenda)) return;

        Atual.solo.Clear();
        foreach (var (celula, molhada, qi) in fazenda.ListarSolo())
        {
            Atual.solo.Add(new CelulaSalva { x = celula.x, y = celula.y, molhada = molhada, qi = qi });
        }
        Atual.plantas.Clear();
        foreach (Crop planta in fazenda.ListarPlantas())
        {
            if (planta == null || planta.Data == null) continue;
            Atual.plantas.Add(new PlantaSalva { planta = planta.Data.name, x = planta.CellPosition.x, y = planta.CellPosition.y, diasRegados = planta.WateredGrowthDays, adubada = planta.Adubada, mutante = planta.Mutante });
        }
        Atual.moveis.Clear();
        foreach (MovelCasa movel in MovelCasa.Todos)
        {
            Vector3 p = movel.transform.position;
            var salvo = new MovelSalvo { item = movel.item.name, x = p.x, y = p.y };
            BauCasa bau = movel.GetComponent<BauCasa>();
            if (bau != null) salvo.conteudo = bau.Exportar();
            CanalizadorQi canal = movel.GetComponent<CanalizadorQi>();
            if (canal != null) salvo.carga = canal.Carga;
            Atual.moveis.Add(salvo);
        }
        Atual.fazendaRegistrada = true;
    }

    // A fazenda de verdade é a cena MainFarm (outras cenas também têm o
    // FarmSystem, mas sem plantação para guardar).
    private static bool EhCenaDaFazenda(FarmManager fazenda) => fazenda.gameObject.scene.name == "MainFarm";

    // ------------------------------------------------------------------
    // Memória -> cena
    // ------------------------------------------------------------------

    private static void Aplicar()
    {
        if (Atual == null) return;
        aplicando = true;
        try
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.day = Atual.dia;
                TimeManager.Instance.hour = Atual.hora;
                TimeManager.Instance.minute = Atual.minuto;
            }

            PlayerHealth vida = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
            if (vida != null) vida.RestaurarVitais(Atual.vida, Atual.estamina, Atual.qi, Atual.toxicidade);

            FarmManager fazenda = UnityEngine.Object.FindAnyObjectByType<FarmManager>();
            if (fazenda != null && fazenda.GroundTilemap != null && EhCenaDaFazenda(fazenda) && Atual.fazendaRegistrada)
            {
                // Solo: a terra arada que estiver na cena e não estiver no save
                // volta a ser grama? Não: a cena já vem só com grama; basta pintar.
                foreach (CelulaSalva c in Atual.solo) fazenda.RestaurarCelula(new Vector3Int(c.x, c.y, 0), c.molhada, c.qi);
                foreach (PlantaSalva p in Atual.plantas)
                {
                    fazenda.RestaurarPlanta(RegistroItens.Planta(p.planta), new Vector3Int(p.x, p.y, 0), p.diasRegados, p.adubada, p.mutante);
                }
                if (Atual.moveis.Count > 0) DecoracaoCasa.Restaurar(Atual.moveis);
            }
        }
        finally
        {
            aplicando = false;
        }
        proximaCapturaFazenda = Time.unscaledTime + 1f;
    }

    // Copia o estado da cena para a memória de tempos em tempos, para que
    // uma troca de cena feita por qualquer caminho (porta, morte, menu) não
    // perca o que aconteceu desde a última captura.
    private class Sincronizador : MonoBehaviour
    {
        private void LateUpdate()
        {
            if (Time.unscaledTime < proximaCapturaFazenda) return;
            proximaCapturaFazenda = Time.unscaledTime + 0.5f;
            if (SceneManager.GetActiveScene().name == "MainMenu") return;
            Capturar();
        }
    }
}
