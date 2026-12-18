using UnityEditor;
using UnityEngine;

// Importação dos sons de Resources/Sons (18/12): músicas e ambiente tocam lendo aos poucos do disco
// (Streaming, não ocupam memória inteira); efeitos curtos ficam em mono e descomprimidos na memória
// (tocam na hora, sem atraso).
public class ImportarSons : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        string p = assetPath.Replace('\\', '/');
        if (!p.Contains("/Resources/Sons/")) return;
        AudioImporter imp = (AudioImporter)assetImporter;
        AudioImporterSampleSettings s = imp.defaultSampleSettings;
        if (p.Contains("/Sons/Musica/"))
        {
            imp.forceToMono = false;
            imp.loadInBackground = true;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
        }
        else
        {
            imp.forceToMono = true;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.ADPCM;
        }
        imp.defaultSampleSettings = s;
    }
}
