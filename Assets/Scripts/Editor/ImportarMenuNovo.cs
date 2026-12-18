using UnityEditor;
using UnityEngine;

// Importação das peças do menu novo (Assets/Resources/MenuNovo, gravadas pelo
// "node Docs/Menu/gerador/menu_novo.js --assets"): sprite único, filtro Point,
// sem compressão e sem mipmap, para a pixel art não borrar nem mudar de cor.
// Vale também para as peças dos minijogos (Assets/Resources/Minijogos, "node Docs/Minijogos/gerador/minijogos.js --assets").
// Vale sozinho para qualquer PNG que cair nessas pastas.
public class ImportarMenuNovo : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        string caminho = assetPath.Replace('\\', '/');
        if (!caminho.Contains("/Resources/MenuNovo/") && !caminho.Contains("/Resources/Minijogos/")) return;
        var imp = (TextureImporter)assetImporter;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100f;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.maxTextureSize = 2048;
    }
}
