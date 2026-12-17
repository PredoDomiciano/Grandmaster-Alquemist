using UnityEditor;
using UnityEngine;

// Importação da arte dos dojos (Assets/Tiles/Art/Dojos, gravada pelos geradores
// node Docs/Escolas/gerador/dojos.js --assets e interiores_dojos.js --assets):
// 16 px por unidade, filtro Point, sem compressão e sem mipmap. Prédios e móveis
// com o pivô no meio da base; pisos e paredes (pasta Pisos) com o pivô no meio,
// como todo tile.
public class ImportarDojos : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        string caminho = assetPath.Replace('\\', '/');
        if (!caminho.Contains("/Tiles/Art/Dojos/")) return;

        var imp = (TextureImporter)assetImporter;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 16f;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.npotScale = TextureImporterNPOTScale.None;

        var config = new TextureImporterSettings();
        imp.ReadTextureSettings(config);
        config.spriteAlignment = (int)(caminho.Contains("/Pisos/") ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
        imp.SetTextureSettings(config);
    }
}
