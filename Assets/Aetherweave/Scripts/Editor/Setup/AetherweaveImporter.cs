using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Import rules for game art: sprites everywhere, compressed for the phone. (Portraits used to be readable and
    /// uncompressed so the game could fade their edges; since 22 Dec the fade copies them through the GPU instead, which took
    /// hundreds of MB off the APK.)</summary>
    public class AetherweaveImporter : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/Aetherweave/Art";
        /// <summary>Reference sheets and other extra pictures for the art viewer, one folder per hero (loaded at run time, no update needed).</summary>
        public const string GalleryRoot = "Assets/Aetherweave/Resources/Gallery";

        /// <summary>Tileable textures for the 3D Lodge's city (tex_*.png), loaded at run time; they replace the code-made ones.</summary>
        public const string CityTexRoot = "Assets/Aetherweave/Resources/Textures/Lodge3D";

        /// <summary>Story art for named people who are not heroes (Itzel, Huemac...), loaded as sprites while a scene plays.</summary>
        public const string CastRoot = "Assets/Aetherweave/Resources/Story/Cast";
        /// <summary>Full-screen story pictures (StoryLineKind.Picture), cg_&lt;nn&gt;_&lt;name&gt;.png: 2048 wide.</summary>
        public const string StoryPictureRoot = "Assets/Aetherweave/Resources/Story/Pictures";

        /// <summary>Costume art, loaded at run time by CharacterData: Portraits (menus, battle), Full (cut-out full body), Sheets (reference sheets).</summary>
        public const string CostumeRoot = "Assets/Aetherweave/Resources/Costumes";

        /// <summary>The generic townsfolk (Full and Portraits), loaded at run time by Data/Citizens.cs.</summary>
        public const string CitizenRoot = "Assets/Aetherweave/Resources/Citizens";

        /// <summary>Chinampa Fields art (crop_, dish_, seed_ icons and ui_farm, 256 px), loaded at run time by Farm.Art.</summary>
        public const string FarmRoot = "Assets/Aetherweave/Resources/Farm";
        /// <summary>Muse's battle-screen art for the HD-2D Battle Stage (hud_*.png): sprites, up to 1024.</summary>
        public const string HudRoot = "Assets/Aetherweave/Resources/BattleHud";
        /// <summary>Muse's side-rail art (Layout Beta menu, rail_*.png): sprites, up to 2048.</summary>
        public const string RailRoot = "Assets/Aetherweave/Resources/Rail";
        /// <summary>The home companion cut-outs (portraits with the background removed): sprites, up to 1024.</summary>
        public const string CutoutRoot = "Assets/Aetherweave/Resources/HomeCutouts";
        /// <summary>The home companions' pleased faces (Reactions/&lt;portrait&gt;_pleased), the private forms' on the PC, the
        /// summon banners' key art, the screens' backdrops and the title art (24 Dec: these came in as plain uncompressed
        /// pictures; now sprites, compressed, ASTC on Android). Faces use the cut-outs' 1024 cap, so they stay the same size.</summary>
        public const string ReactionRoot = "Assets/Aetherweave/Resources/Reactions";
        public const string PrivateReactionRoot = "Assets/Aetherweave/Private/Resources/Reactions";
        public const string BannerRoot = "Assets/Aetherweave/Resources/Banners";
        public const string BackdropRoot = "Assets/Aetherweave/Resources/Backdrops";
        public const string TitleRoot = "Assets/Aetherweave/Resources/Title";
        public const string LodgeMapRoot = "Assets/Aetherweave/Resources/LodgeMap";   // the 3D Lodge's baked city map (25 Dec)
        public const string TacticsRoot = "Assets/Aetherweave/Resources/Tactics";     // Tactics battle scene backgrounds (25 Dec)
        public const string LodgeWeatherRoot = "Assets/Aetherweave/Resources/LodgeWeather";   // 3D Lodge weather icons and effects (25 Dec)
        /// <summary>Pictures of a fighter who is only ever lent (Huemac: &lt;id&gt;_portrait.png, &lt;id&gt;_full.png), in the PC-only Private folder; GameDatabase.Lent finds them.</summary>
        public const string PrivateLentRoot = "Assets/Aetherweave/Private/Resources/Lent";
        /// <summary>The events' mini-game pictures (Resources/EventGame), loaded by name.</summary>
        public const string EventGameRoot = "Assets/Aetherweave/Resources/EventGame/";
        /// <summary>The mail's bark paper, painted signs and Mapach (Resources/Mail).</summary>
        public const string MailRoot = "Assets/Aetherweave/Resources/Mail/";
        static bool IsExtraRoot(string p) { return p.StartsWith(MailRoot) || p.StartsWith(PrivateLentRoot) || p.StartsWith(EventGameRoot) || p.StartsWith(TacticsRoot) || p.StartsWith(LodgeWeatherRoot) || p.StartsWith(LodgeMapRoot) || p.StartsWith(ReactionRoot) || p.StartsWith(PrivateReactionRoot) || p.StartsWith(BannerRoot) || p.StartsWith(BackdropRoot) || p.StartsWith(TitleRoot) || p.StartsWith(KeepsakeRoot); }

        /// <summary>The heroes' recorded voice lines (Voice/Lines/<hero>/<hero>_<kind>.mp3), loaded one at a time by Core/VoiceLines.cs.</summary>
        /// <summary>The heroes' side profiles (Resources/Sides/&lt;hero&gt;_{full,bust}_{l,r}.png; Tools/art/side_import.py).</summary>
        public const string SideRoot = "Assets/Aetherweave/Resources/Sides";
        /// <summary>Side profiles of forms not public yet (PC-only Private folder): imported the same way, so Resources.Load finds them as sprites.</summary>
        public const string PrivateSideRoot = "Assets/Aetherweave/Private/Resources/Sides";
        /// <summary>The 2D city's painted district maps (one big picture each): kept sharp up to 4096, mipmapped for phones.</summary>
        public const string Lodge2DRoot = "Assets/Aetherweave/Resources/Lodge2D";
        /// <summary>The Keepsakes page's pictures (one per hero, &lt;hero id&gt;.png): sprites.</summary>
        public const string KeepsakeRoot = "Assets/Aetherweave/Resources/Keepsakes/";
        /// <summary>The Hearth's painted places (bg_&lt;name&gt;.jpg, HearthPlaces): textures loaded by name when a scene opens.</summary>
        public const string HearthRoot = "Assets/Aetherweave/Resources/Hearth/";
        public const string VoiceRoot = "Assets/Aetherweave/Resources/Voice";
        /// <summary>Battle sprite sets (Battle Sprite Test lab): one folder per set.</summary>
        public const string SpriteRoot = "Assets/Aetherweave/Resources/BattleSprites";
        /// <summary>Sets for heroes not public yet live in the PC-only Private folder; Resources.Load finds them the same way.</summary>
        public const string PrivateSpriteRoot = "Assets/Aetherweave/Private/Resources/BattleSprites";

        void OnPreprocessAnimation()
        {
            bool loco = assetPath.StartsWith(LocoRoot);
            if (!assetPath.StartsWith(AnimRoot) && !loco) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            for (int i = 0; i < clips.Length; i++)
            {
                var c = clips[i];
                c.name = clips.Length == 1 ? name : name + " " + i;
                c.loopTime = loco ? !name.ToLowerInvariant().Contains("jump") : name.Contains("Idle");   // locomotion: all but the jump loop
                // stay on the spot: root rotation, height and travel are baked into the pose, as the original motion
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootHeightY = true; c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true;
                clips[i] = c;
            }
            mi.clipAnimations = clips;
        }

        const string WeatherAudioRoot = "Assets/Aetherweave/Resources/Audio/Weather/";

        void OnPreprocessAudio()
        {
            if (assetPath.StartsWith(WeatherAudioRoot))
            {
                // the 3D Lodge's weather (25 Dec): the 75 s loops stream (they'd take ~13 MB each unpacked); thunder and puddle steps unpack so they play at once
                var wi = (AudioImporter)assetImporter;
                var ws = wi.defaultSampleSettings;
                bool loop = System.IO.Path.GetFileName(assetPath).StartsWith("wx_rain") || System.IO.Path.GetFileName(assetPath).StartsWith("wx_mist");
                ws.loadType = loop ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                ws.compressionFormat = AudioCompressionFormat.Vorbis;
                ws.quality = 0.6f;
                ws.preloadAudioData = !loop;
                wi.defaultSampleSettings = ws;
                return;
            }
            if (assetPath.StartsWith("Assets/Aetherweave/Resources/Audio/Hearth/"))
            {
                // the Hearth's music and place sounds (1 Jan): loops of half a minute, streamed
                var hi = (AudioImporter)assetImporter;
                var hs = hi.defaultSampleSettings;
                hs.loadType = AudioClipLoadType.Streaming; hs.compressionFormat = AudioCompressionFormat.Vorbis; hs.quality = 0.7f; hs.preloadAudioData = false;
                hi.defaultSampleSettings = hs;
                return;
            }
            if (!assetPath.StartsWith(VoiceRoot)) return;
            // short spoken lines: mono Vorbis at 22 kHz, quality 0.4 (speech needs no more; owner, 23 Dec: halves the build size),
            // unpacked when loaded so they start at once, and only loaded when played
            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = true;
            ai.loadInBackground = false;
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.4f;
            s.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
            s.sampleRateOverride = 22050;
            s.preloadAudioData = false;
            ai.defaultSampleSettings = s;
        }

        // the stylized nature models (Quaternius MegaKit, owner's art pass 20 Dec): readable meshes, so the city's static
        // batching can combine them; no animation, cameras or lights
        const string NatureRoot = "Assets/Aetherweave/Resources/Models/Nature/";
        /// <summary>3D hero models (FBX with a Mixamo-named skeleton plus tail_/cape_ chains for SpringBones). Imported as Humanoid so animations can be shared.</summary>
        public const string HeroModelRoot = "Assets/Aetherweave/Models/Heroes";
        /// <summary>Shared Humanoid animation clips (Mixamo FBX "without skin", 30 fps). One clip per file, named after the file; "Idle" files loop.</summary>
        public const string AnimRoot = "Assets/Aetherweave/Models/Animations";
        /// <summary>Optional locomotion clips for 3D hero models (idle, walk, run, jump, fall; Mixamo FBX "In Place"), loaded at run time.</summary>
        public const string LocoRoot = "Assets/Aetherweave/Resources/Anims3D";
        void OnPreprocessModel()
        {
            if ((assetPath.StartsWith(AnimRoot) || assetPath.StartsWith(LocoRoot)) && assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                var am = (ModelImporter)assetImporter;
                am.animationType = ModelImporterAnimationType.Human;
                am.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                am.importAnimation = true; am.importCameras = false; am.importLights = false;
                am.materialImportMode = ModelImporterMaterialImportMode.None;
                return;
            }
            if (assetPath.StartsWith(HeroModelRoot) && assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                // 3D heroes: Humanoid avatar from the model's own T-pose; the extra tail and cape bones are left to SpringBones
                var hm = (ModelImporter)assetImporter;
                hm.animationType = ModelImporterAnimationType.Human;
                hm.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                hm.optimizeBones = false;   // keep the unskinned chain tips (tail_end, cape_*_end) that SpringBones aims at
                hm.importAnimation = false; hm.importCameras = false; hm.importLights = false;
                return;
            }
            if (!assetPath.StartsWith(NatureRoot)) return;
            var mi = (ModelImporter)assetImporter;
            mi.isReadable = true; mi.importAnimation = false; mi.importCameras = false; mi.importLights = false;
        }

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(HeroModelRoot))
            {
                // the textures that come out of a hero FBX (its .fbm folder): plain textures, normal maps marked as such
                var mt = (TextureImporter)assetImporter;
                bool normal = assetPath.ToLowerInvariant().Contains("_normal");
                mt.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                mt.sRGBTexture = !normal && !assetPath.ToLowerInvariant().Contains("_rm");
                mt.mipmapEnabled = true;
                mt.maxTextureSize = 1024;
                mt.textureCompression = TextureImporterCompression.Compressed;
                return;
            }
            if (assetPath.StartsWith(NatureRoot)) { var nt = (TextureImporter)assetImporter; nt.maxTextureSize = 1024; if (assetPath.Contains("TextureMap")) { nt.filterMode = FilterMode.Point; nt.mipmapEnabled = false; } return; }   // the palms' colour palette stays crisp   // the pack's 4K barks, kept phone-sized
            if (assetPath.StartsWith(CityTexRoot))
            {
                // plain colour textures that repeat: sRGB, mipmaps, anisotropic for floors seen at a low angle
                var ct = (TextureImporter)assetImporter;
                ct.textureType = TextureImporterType.Default;
                ct.sRGBTexture = true;
                ct.mipmapEnabled = true;
                ct.wrapMode = assetPath.Contains("_medallion") || assetPath.Contains("_door_") || assetPath.Contains("_ruins_head_") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ct.filterMode = FilterMode.Bilinear;
                ct.anisoLevel = 4;
                // the ruins' stone heads are cut-outs, not repeating stone: their own shape, no dark rim
                if (assetPath.Contains("_ruins_head_")) { ct.npotScale = TextureImporterNPOTScale.None; ct.alphaIsTransparency = true; }
                ct.maxTextureSize = assetPath.Contains("_pano_") ? 4096 : assetPath.Contains("tex_fx_") ? 2048 : 1024;   // the mountain panoramas wrap the whole horizon; the effect sheets hold many pictures
                ct.textureCompression = TextureImporterCompression.Compressed;
                AndroidAstc(ct, AndroidBlock(assetPath));
                return;
            }
            if (assetPath.StartsWith(SpriteRoot) || assetPath.StartsWith(PrivateSpriteRoot))
            {
                // battle sprites are drawn small on 3D meshes: mipmaps keep them clean when scaled down
                var st = (TextureImporter)assetImporter;
                st.textureType = TextureImporterType.Default;
                st.alphaIsTransparency = true;
                st.mipmapEnabled = true;
                st.wrapMode = TextureWrapMode.Clamp;
                st.filterMode = FilterMode.Trilinear;
                st.maxTextureSize = 1024;
                st.textureCompression = TextureImporterCompression.Compressed;
                AndroidAstc(st, AndroidBlock(assetPath));
                return;
            }
            if (!assetPath.StartsWith(ArtRoot) && !assetPath.StartsWith(GalleryRoot) && !assetPath.StartsWith(CastRoot) && !assetPath.StartsWith(StoryPictureRoot) && !assetPath.StartsWith(CostumeRoot) && !assetPath.StartsWith(CitizenRoot) && !(assetPath.StartsWith(SideRoot) || assetPath.StartsWith(PrivateSideRoot) || assetPath.StartsWith(Lodge2DRoot) || assetPath.StartsWith(HearthRoot)) && !assetPath.StartsWith(FarmRoot) && !assetPath.StartsWith(HudRoot) && !assetPath.StartsWith(RailRoot) && !assetPath.StartsWith(CutoutRoot) && !IsExtraRoot(assetPath)) return;
            var ti = (TextureImporter)assetImporter;
            ApplySettings(ti, assetPath);
        }

        /// <summary>No game art needs Read/Write any more (the portrait fade reads through the GPU). Kept for callers.</summary>
        public static bool NeedsReadable(string path) { return false; }

        /// <summary>Portraits, battle art, enemy and costume portraits: the menus show them at most this size.</summary>
        static bool IsPortraitArt(string path)
        {
            if (path.Contains("/Costumes/Full/") || path.Contains("/Costumes/Sheets/")) return false;
            return path.Contains("/Portraits/") || path.Contains("/BattleArt/") || path.Contains("/Enemies/") || path.Contains("/Costumes/");
        }

        /// <summary>Muse's farm pictures shown in the 3D farm view (not the menu icons): grow_*, egret, reed_clump, lily_pad, butterfly.</summary>
        static bool IsFarmWorldArt(string path)
        {
            if (!path.StartsWith(FarmRoot)) return false;
            string f = System.IO.Path.GetFileNameWithoutExtension(path);
            return f.StartsWith("grow_") || f == "egret" || f == "reed_clump" || f == "lily_pad" || f == "butterfly";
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
            if (path.StartsWith(Lodge2DRoot) || path.StartsWith(HearthRoot))
            {
                // a district map (and a Hearth place, Resources/Hearth) is one big painting drawn as a texture: sharp up to 4096, mipmapped so it stays smooth
                // when the phone shows it smaller
                ti.textureType = TextureImporterType.Default;
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.isReadable = false;
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.maxTextureSize = 4096;
                if (path.StartsWith(HearthRoot))
                {
                    // always about full screen, so no mipmaps; and keep 2560x1440 (Unity would squeeze it to a power of two)
                    ti.mipmapEnabled = false;
                    ti.npotScale = TextureImporterNPOTScale.None;
                }
                AndroidAstc(ti, AndroidBlock(path));
                return;
            }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.isReadable = false;
            ti.textureCompression = TextureImporterCompression.Compressed;
            if (IsPortraitArt(path)) ti.maxTextureSize = 1024;
            else ti.maxTextureSize = path.StartsWith(HudRoot) || path.StartsWith(CutoutRoot) || path.StartsWith(ReactionRoot) || path.StartsWith(PrivateReactionRoot) ? 1024 : path.StartsWith(FarmRoot) ? (path.EndsWith("farm_torch.png") ? 1024 : 256) : path.StartsWith(GalleryRoot) ? 2048 : path.StartsWith(CitizenRoot) || (path.StartsWith(SideRoot) || path.StartsWith(PrivateSideRoot)) ? 1024 : 2048;   // reference sheets 2048 (were 4096; APK size, 22 Dec)
            AndroidAstc(ti, AndroidBlock(path));
            if (path.Contains("/Art/Enemies/")) ti.mipmapEnabled = true;   // drawn small on the battle stage: without them their edges sparkle (owner's screenshot, 27 Dec)
            if (IsFarmWorldArt(path))
            {
                // the farm's plants, egret, reeds, lily pads and butterflies stand in the 3D farm view: mipmapped, 512
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 512;
            }
        }

        // ---------- Android ASTC block size per folder (owner-approved compression plan, 22 Dec; built 23 Dec) ----------
        // 6x6 (about 3.6 bits a pixel) is the default for art people look at closely: full bodies, expressions, portraits,
        // costumes, citizens, the Lodge's walls. 8x8 (2 bits a pixel, about half again) for art drawn small or soft:
        // battle chibis, menu backgrounds and the Lodge's mountain panoramas.

        /// <summary>The ASTC block a picture gets on Android.</summary>
        public static TextureImporterFormat AndroidBlock(string path)
        {
            if (path.StartsWith(SpriteRoot) || path.StartsWith(PrivateSpriteRoot)) return TextureImporterFormat.ASTC_8x8;
            if (path.StartsWith(ArtRoot + "/Backgrounds/") || path.StartsWith(HearthRoot)) return TextureImporterFormat.ASTC_8x8;
            if (path.StartsWith(CityTexRoot) && path.Contains("_pano_")) return TextureImporterFormat.ASTC_8x8;
            return TextureImporterFormat.ASTC_6x6;
        }

        static void AndroidAstc(TextureImporter ti, TextureImporterFormat block)
        {
            var a = ti.GetPlatformTextureSettings("Android");
            a.name = "Android";
            a.overridden = true;
            a.format = block;
            a.maxTextureSize = ti.maxTextureSize;
            ti.SetPlatformTextureSettings(a);
        }

        static bool AndroidStale(TextureImporter ti, string path)
        {
            var a = ti.GetPlatformTextureSettings("Android");
            return !a.overridden || a.format != AndroidBlock(path) || a.maxTextureSize != ti.maxTextureSize;
        }

        /// <summary>Makes any picture usable as a portrait: a sprite, compressed. Used by the Character and Monster Labs.</summary>
        public static void MakePortraitReady(Sprite s)
        {
            if (s == null) return;
            string path = AssetDatabase.GetAssetPath(s);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            if (ti.textureType == TextureImporterType.Sprite && !ti.isReadable && ti.textureCompression != TextureImporterCompression.Uncompressed) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.isReadable = false;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
        }

        /// <summary>Re-imports every game picture whose settings are out of date with these rules (APK size pass, 22 Dec:
        /// portraits were readable and uncompressed, reference sheets 4096). Safe to run again; only changed pictures re-import.</summary>
        [MenuItem("Aetherweave/Android/Reapply Art Import Settings")]
        public static void ReapplyArtSettings()
        {
            var roots = new[] { ArtRoot, GalleryRoot, CastRoot, StoryPictureRoot, CostumeRoot, CitizenRoot, SideRoot, PrivateSideRoot, Lodge2DRoot, FarmRoot, HudRoot, RailRoot, CutoutRoot, SpriteRoot, PrivateSpriteRoot, CityTexRoot, ReactionRoot, PrivateReactionRoot, PrivateLentRoot, BannerRoot, BackdropRoot, TitleRoot, LodgeMapRoot, TacticsRoot, LodgeWeatherRoot }.Where(AssetDatabase.IsValidFolder).ToArray();
            var guids = AssetDatabase.FindAssets("t:Texture2D", roots);
            var stale = new System.Collections.Generic.List<string>();
            foreach (var g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti == null || p.Contains("/AppIcon/")) continue;
                bool own = p.StartsWith(SpriteRoot) || p.StartsWith(PrivateSpriteRoot) || p.StartsWith(CityTexRoot);   // set up in OnPreprocessTexture, not ApplySettings
                int max = IsPortraitArt(p) ? 1024 : p.StartsWith(GalleryRoot) ? 2048 : ti.maxTextureSize;
                // a picture that came in before its folder's rule existed is a plain texture, not a sprite (home cut-outs, 23 Dec)
                bool notSprite = !own && ti.textureType != TextureImporterType.Sprite;
                if (notSprite || AndroidStale(ti, p) || (!own && (ti.isReadable || ti.textureCompression == TextureImporterCompression.Uncompressed || ti.maxTextureSize > max))) stale.Add(p);
            }
            if (stale.Count == 0) { EditorUtility.DisplayDialog("Art import settings", "All " + guids.Length + " pictures are up to date.", "OK"); return; }
            try
            {
                AssetDatabase.StartAssetEditing();
                for (int i = 0; i < stale.Count; i++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Art import settings", stale[i], i / (float)stale.Count)) break;
                    var ti = (TextureImporter)AssetImporter.GetAtPath(stale[i]);
                    bool own = stale[i].StartsWith(SpriteRoot) || stale[i].StartsWith(PrivateSpriteRoot) || stale[i].StartsWith(CityTexRoot);
                    if (own) AndroidAstc(ti, AndroidBlock(stale[i]));   // the rest is set again by OnPreprocessTexture on re-import
                    else ApplySettings(ti, stale[i]);
                    ti.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); EditorUtility.ClearProgressBar(); }
            Debug.Log("Aetherweave: re-imported " + stale.Count + " pictures with the phone settings (compressed, not readable).");
            EditorUtility.DisplayDialog("Art import settings", "Re-imported " + stale.Count + " pictures (compressed, not readable, ASTC on Android). Build the APK again to see the new size.", "OK");
        }
    }
}
