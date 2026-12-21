using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Import rules for game art: sprites everywhere; portraits readable and uncompressed so the game can fade their edges.</summary>
    public class AetherweaveImporter : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/Aetherweave/Art";
        /// <summary>Reference sheets and other extra pictures for the art viewer, one folder per hero (loaded at run time, no update needed).</summary>
        public const string GalleryRoot = "Assets/Aetherweave/Resources/Gallery";

        /// <summary>Tileable textures for the 3D Lodge's city (tex_*.png), loaded at run time; they replace the code-made ones.</summary>
        public const string CityTexRoot = "Assets/Aetherweave/Resources/Textures/Lodge3D";

        /// <summary>Story art for named people who are not heroes (Itzel, Balam...), loaded as sprites while a scene plays.</summary>
        public const string CastRoot = "Assets/Aetherweave/Resources/Story/Cast";

        /// <summary>Costume art, loaded at run time by CharacterData: Portraits (menus, battle), Full (cut-out full body), Sheets (reference sheets).</summary>
        public const string CostumeRoot = "Assets/Aetherweave/Resources/Costumes";

        /// <summary>The generic townsfolk (Full and Portraits), loaded at run time by Data/Citizens.cs.</summary>
        public const string CitizenRoot = "Assets/Aetherweave/Resources/Citizens";

        /// <summary>The heroes' recorded voice lines (Voice/Lines/<hero>/<hero>_<kind>.mp3), loaded one at a time by Core/VoiceLines.cs.</summary>
        /// <summary>The heroes' side profiles (Resources/Sides/&lt;hero&gt;_{full,bust}_{l,r}.png; Tools/art/side_import.py).</summary>
        public const string SideRoot = "Assets/Aetherweave/Resources/Sides";
        public const string VoiceRoot = "Assets/Aetherweave/Resources/Voice";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(VoiceRoot)) return;
            // short spoken lines: mono Vorbis, unpacked when loaded so they start at once, and only loaded when played
            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = true;
            ai.loadInBackground = false;
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            s.preloadAudioData = false;
            ai.defaultSampleSettings = s;
        }

        // the stylized nature models (Quaternius MegaKit, owner's art pass 20 Dec): readable meshes, so the city's static
        // batching can combine them; no animation, cameras or lights
        const string NatureRoot = "Assets/Aetherweave/Resources/Models/Nature/";
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(NatureRoot)) return;
            var mi = (ModelImporter)assetImporter;
            mi.isReadable = true; mi.importAnimation = false; mi.importCameras = false; mi.importLights = false;
        }

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(NatureRoot)) { var nt = (TextureImporter)assetImporter; nt.maxTextureSize = 1024; if (assetPath.Contains("TextureMap")) { nt.filterMode = FilterMode.Point; nt.mipmapEnabled = false; } return; }   // the palms' colour palette stays crisp   // the pack's 4K barks, kept phone-sized
            if (assetPath.StartsWith(CityTexRoot))
            {
                // plain colour textures that repeat: sRGB, mipmaps, anisotropic for floors seen at a low angle
                var ct = (TextureImporter)assetImporter;
                ct.textureType = TextureImporterType.Default;
                ct.sRGBTexture = true;
                ct.mipmapEnabled = true;
                ct.wrapMode = assetPath.Contains("_medallion") || assetPath.Contains("_door_") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ct.filterMode = FilterMode.Bilinear;
                ct.anisoLevel = 4;
                ct.maxTextureSize = assetPath.Contains("_pano_") ? 4096 : 1024;   // the mountain panoramas wrap the whole horizon
                ct.textureCompression = TextureImporterCompression.Compressed;
                return;
            }
            if (!assetPath.StartsWith(ArtRoot) && !assetPath.StartsWith(GalleryRoot) && !assetPath.StartsWith(CastRoot) && !assetPath.StartsWith(CostumeRoot) && !assetPath.StartsWith(CitizenRoot) && !assetPath.StartsWith(SideRoot)) return;
            var ti = (TextureImporter)assetImporter;
            ApplySettings(ti, assetPath);
        }

        public static bool NeedsReadable(string path)
        {
            if (path.Contains("/Costumes/Full/") || path.Contains("/Costumes/Sheets/")) return false;   // big pictures stay compressed
            return path.Contains("/Portraits/") || path.Contains("/BattleArt/") || path.Contains("/Enemies/") || path.Contains("/Costumes/");
        }

        public static void ApplySettings(TextureImporter ti, string path)
        {
            if (path.Contains("/AppIcon/"))
            {
                // the launcher icon stays a plain texture at full quality
                ti.textureType = TextureImporterType.Default;
                ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.maxTextureSize = 1024;
                return;
            }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            if (NeedsReadable(path))
            {
                ti.isReadable = true;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.maxTextureSize = 1024;
            }
            else ti.maxTextureSize = path.StartsWith(GalleryRoot) ? 4096 : path.StartsWith(CitizenRoot) || path.StartsWith(SideRoot) ? 1024 : 2048;   // reference sheets keep their detail
        }

        /// <summary>Makes any sprite usable as a faded portrait (Read/Write on, uncompressed). Used by the Character Lab.</summary>
        public static void MakePortraitReady(Sprite s)
        {
            if (s == null) return;
            string path = AssetDatabase.GetAssetPath(s);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            if (ti.textureType == TextureImporterType.Sprite && ti.isReadable && ti.textureCompression == TextureImporterCompression.Uncompressed) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.isReadable = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }
}
