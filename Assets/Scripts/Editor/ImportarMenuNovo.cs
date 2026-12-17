using UnityEditor;
using UnityEngine;

// Importação das peças do menu novo (Assets/Resources/MenuNovo, gravadas pelo
// "node Docs/Menu/gerador/menu_novo.js --assets"): sprite único, filtro Point,
// sem compressão e sem mipmap, para a pixel art não borrar nem mudar de cor.
// Vale sozinho para qualquer PNG que cair nessa pasta.
public class ImportarMenuNovo : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/MenuNovo/")) return;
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
