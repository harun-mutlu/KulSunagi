using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>Resources/Ses altındaki sesleri ayarlar: müzik akışla ve sıkıştırılmış, efektler mono ve belleğe açılmış.</summary>
    public sealed class SesIceAktarici : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Ses/")) return;
            var imp = (AudioImporter)assetImporter;
            bool music = assetPath.Contains("/Ses/Muzik/");
            var s = imp.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.55f : 0.7f;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.preloadAudioData = !music; // ilk çalışta yükleme takılması olmasın
            imp.defaultSampleSettings = s;
            imp.forceToMono = !music;
            imp.loadInBackground = music;
        }
    }
}
