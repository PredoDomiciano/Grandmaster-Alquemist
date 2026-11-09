using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class DadosAndar
{
    public int andar;
    public int seed;
    public bool concluido;
    public List<int> mineriosRemovidos = new List<int>();
    public List<int> inimigosDerrotados = new List<int>();
    public List<int> bausAbertos = new List<int>();
    public bool desafioVencido;        // andares de desafio (10, 20, ...): todos os inimigos derrotados
}

[Serializable]
public class DadosMasmorra
{
    public int seedMundo;
    public int andarAtual = 1;
    public int andarMaisFundo;
    public List<DadosAndar> andares = new List<DadosAndar>();
    // Andares 16-19 visitados sem a receita suprema cair, por reino de destino
    // (índice = reino). Ver PremiosRompimento.
    public List<int> tentativasReceitaSuprema = new List<int>();
}

// Persistência dos andares em JSON. Guarda só a seed de cada andar e o que o
// jogador mudou nele (minérios quebrados, inimigos derrotados, baús abertos):
// o resto é regerado igual a partir da seed, sem salvar a grade inteira.
public static class PersistenciaMasmorra
{
    private const string NomeArquivo = "masmorra.json";

    private static DadosMasmorra dados;

    public static string Caminho => Path.Combine(Application.persistentDataPath, NomeArquivo);

    public static DadosMasmorra Dados
    {
        get
        {
            if (dados == null)
            {
                Carregar();
            }
            return dados;
        }
    }

    public static int TentativasReceitaSuprema(int reino)
    {
        List<int> t = Dados.tentativasReceitaSuprema;
        return t != null && reino >= 0 && reino < t.Count ? t[reino] : 0;
    }

    public static void DefinirTentativasReceitaSuprema(int reino, int valor)
    {
        if (reino < 0) return;
        if (Dados.tentativasReceitaSuprema == null) Dados.tentativasReceitaSuprema = new List<int>();
        while (Dados.tentativasReceitaSuprema.Count <= reino) Dados.tentativasReceitaSuprema.Add(0);
        Dados.tentativasReceitaSuprema[reino] = valor;
        Salvar();
    }

    public static DadosAndar ObterAndar(int andar)
    {
        foreach (DadosAndar a in Dados.andares)
        {
            if (a.andar == andar)
            {
                return a;
            }
        }

        var novo = new DadosAndar
        {
            andar = andar,
            seed = ConstrutorAndar.SeedDoAndar(Dados.seedMundo, andar),
        };
        Dados.andares.Add(novo);
        return novo;
    }

    // Checkpoints: a cada 5 andares alcançados, aquele andar vira ponto de
    // partida. Ex.: chegou ao 7 -> checkpoint 5 (pode escolher do 1 ao 5).
    public const int IntervaloCheckpoint = 5;
    public const int IntervaloDesafio = 10;

    public static int UltimoCheckpoint =>
        (Mathf.Min(Dados.andarMaisFundo, ParametrosAndar.AndarMaximo) / IntervaloCheckpoint) * IntervaloCheckpoint;

    public static bool EhCheckpoint(int andar) => andar % IntervaloCheckpoint == 0;
    public static bool EhDesafio(int andar) => andar % IntervaloDesafio == 0;

    // Usado pelo Cultivo (requisito para romper de reino).
    public static bool DesafioVencido(int andar) =>
        Dados.andares.Exists(a => a.andar == andar && a.desafioVencido);

    public static void Salvar()
    {
        try
        {
            File.WriteAllText(Caminho, JsonUtility.ToJson(Dados, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Masmorra] Não foi possível salvar: {e.Message}");
        }
    }

    public static void Resetar()
    {
        dados = NovoJogo();
        Salvar();
    }

    private static void Carregar()
    {
        try
        {
            if (File.Exists(Caminho))
            {
                dados = JsonUtility.FromJson<DadosMasmorra>(File.ReadAllText(Caminho));
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Masmorra] Save corrompido, começando de novo: {e.Message}");
            dados = null;
        }

        if (dados == null)
        {
            dados = NovoJogo();
        }
    }

    private static DadosMasmorra NovoJogo()
    {
        // Seed do mundo sorteada uma vez por save: cada jogo tem sua própria masmorra.
        return new DadosMasmorra { seedMundo = Environment.TickCount ^ Guid.NewGuid().GetHashCode() };
    }
}
