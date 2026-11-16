#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Salva em Prints/previa_moradores.png uma folha com todos os moradores
// (de frente, de costas, de lado e um passo), ao lado da jogadora, ampliada.
// Serve para comparar o estilo sem precisar abrir a vila.
public static class PreviaMoradores
{
    private const int Zoom = 6, L = 20, A = 36;

    [MenuItem("Ferramentas/Vila/Previa dos Moradores")]
    public static void Gerar()
    {
        var npcs = new List<DadosNpc>(BancoNpcs.Todos) { BancoNpcs.MestreEspada };
        var jogadora = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/MCFem/Walking/MCF walking Down.png");

        int colunas = 4, linhas = npcs.Count + 1;
        int lw = (L * Zoom + 8) * colunas + 8, la = (A * Zoom + 8) * linhas + 8;
        var folha = new Texture2D(lw, la, TextureFormat.RGBA32, false);
        var fundo = new Color32(112, 140, 86, 255);
        var px = new Color32[lw * la];
        for (int i = 0; i < px.Length; i++) px[i] = fundo;

        void Colar(Color32[] origem, int ow, int ox, int oy, int col, int lin)
        {
            int baseX = 8 + col * (L * Zoom + 8), baseY = la - (lin + 1) * (A * Zoom + 8);
            for (int x = 0; x < L; x++)
                for (int y = 0; y < A; y++)
                {
                    Color32 c = origem[(oy + y) * ow + ox + x];
                    if (c.a == 0) continue;
                    Color32 f = px[(baseY + y * Zoom) * lw + baseX + x * Zoom];
                    Color32 m = Color32.Lerp(f, new Color32(c.r, c.g, c.b, 255), c.a / 255f);
                    for (int zx = 0; zx < Zoom; zx++)
                        for (int zy = 0; zy < Zoom; zy++)
                            px[(baseY + y * Zoom + zy) * lw + baseX + x * Zoom + zx] = m;
                }
        }

        // Linha 0: a jogadora (4 quadros andando de frente), como referência.
        if (jogadora != null)
        {
            string caminho = AssetDatabase.GetAssetPath(jogadora);
            var bruto = new Texture2D(2, 2);
            bruto.LoadImage(File.ReadAllBytes(caminho));
            Color32[] p = bruto.GetPixels32();
            for (int f = 0; f < 4; f++) Colar(p, bruto.width, f * L, 0, f, 0);
        }

        for (int n = 0; n < npcs.Count; n++)
        {
            Sprite[][] q = ArteNpc.Quadros(npcs[n]);
            Sprite[] escolha = { q[0][0], q[1][0], q[2][0], q[2][1] };
            for (int c = 0; c < 4; c++)
            {
                // só o recorte do quadro (as folhas do gerador têm 4 quadros lado a lado); os pés ficam alinhados embaixo
                Rect r = escolha[c].textureRect;
                Color32[] tudo = escolha[c].texture.GetPixels32(), recorte = new Color32[L * A];
                int w = (int)r.width, h = Mathf.Min((int)r.height, A), dx = (L - w) / 2, sobra = (int)r.height - h;
                for (int y = 0; y < h; y++) for (int x = 0; x < w && x + dx < L; x++)
                    recorte[y * L + x + dx] = tudo[((int)r.y + y) * escolha[c].texture.width + (int)r.x + x];
                Colar(recorte, L, 0, 0, c, n + 1);
            }
        }

        folha.SetPixels32(px);
        folha.Apply();
        Directory.CreateDirectory("Prints");
        File.WriteAllBytes("Prints/previa_moradores.png", folha.EncodeToPNG());
        Debug.Log("[Moradores] Prévia salva em Prints/previa_moradores.png");
    }
}
#endif
