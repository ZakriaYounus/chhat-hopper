using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Editor-only asset setup used by ChhatHopperSetup: sprite import settings for the atlas pieces,
/// the TextMeshPro font, the AudioMixer (Music + SFX groups with exposed volumes) and shared materials.
/// </summary>
public static class ChhatHopperAssets
{
    public const string Root = "Assets/ChhatHopper";
    public const string UISpriteDir = Root + "/UI/Sprites";
    public const string PropDir = Root + "/Art/Props";
    public const string FontDir = Root + "/UI/Fonts";
    public const string AudioDir = Root + "/Audio";
    public const string MatDir = Root + "/Materials";

    // ---------------------------------------------------------------- TextMeshPro
    public static bool EnsureTmpEssentials()
    {
        if (AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null) return true;
        TMP_PackageResourceImporter.ImportResources(true, false, false);
        AssetDatabase.Refresh();
        return AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null;
    }

    /// <summary>Roboto Black (Apache 2.0) as a TMP SDF font, plus an outlined material preset.</summary>
    public static TMP_FontAsset Font(out Material outlineMaterial)
    {
        Directory.CreateDirectory(FontDir);
        string ttfPath = FontDir + "/Roboto-Black.ttf";
        if (!File.Exists(ttfPath))
        {
            string src = Directory.GetDirectories("Library/PackageCache", "com.unity.searcher*")
                .Select(d => Path.Combine(d, "Editor/Resources/FlatSkin/Font/Roboto-Black.ttf")).FirstOrDefault(File.Exists);
            if (src != null) File.Copy(src, ttfPath);
            AssetDatabase.ImportAsset(ttfPath);
        }
        string assetPath = FontDir + "/Roboto-Black SDF.asset";
        var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (fontAsset == null)
        {
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            fontAsset = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fontAsset.name = "Roboto-Black SDF";
            AssetDatabase.CreateAsset(fontAsset, assetPath);
            fontAsset.material.name = "Roboto-Black SDF Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            fontAsset.atlasTextures[0].name = "Roboto-Black SDF Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
            // Pre-fill the common characters so the build does not need the font file at runtime.
            fontAsset.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·×→");
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
        }

        string matPath = FontDir + "/Roboto-Black SDF Outline.mat";
        outlineMaterial = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (outlineMaterial == null)
        {
            outlineMaterial = new Material(fontAsset.material);
            outlineMaterial.EnableKeyword("OUTLINE_ON");
            outlineMaterial.SetFloat("_OutlineWidth", 0.22f);
            outlineMaterial.SetColor("_OutlineColor", new Color(0.16f, 0.07f, 0.22f));
            outlineMaterial.EnableKeyword("UNDERLAY_ON");
            outlineMaterial.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.55f));
            outlineMaterial.SetFloat("_UnderlayOffsetY", -0.6f);
            outlineMaterial.SetFloat("_UnderlayDilate", 0.3f);
            AssetDatabase.CreateAsset(outlineMaterial, matPath);
        }

        // Make it the project default so every new TMP text uses it.
        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
        if (settings != null)
        {
            var so = new SerializedObject(settings);
            var p = so.FindProperty("m_defaultFontAsset");
            if (p != null) { p.objectReferenceValue = fontAsset; so.ApplyModifiedPropertiesWithoutUndo(); }
        }
        return fontAsset;
    }

    // ---------------------------------------------------------------- sprites
    /// <summary>Pivots of the athlete's cut-out parts (hip, elbow, waist), normalised on the 216 x 468 canvas.</summary>
    public static readonly System.Collections.Generic.Dictionary<string, Vector2> PartPivots = new System.Collections.Generic.Dictionary<string, Vector2>
    {
        { "player_torso", new Vector2(0.5f, 0.385f) },
        { "player_leg_l", new Vector2(75f / 216f, 1f - 288f / 468f) },
        { "player_leg_r", new Vector2(150f / 216f, 1f - 288f / 468f) },
        { "player_arm_l", new Vector2(34f / 216f, 1f - 212f / 468f) },
        { "player_arm_r", new Vector2(186f / 216f, 1f - 212f / 468f) },
    };

    /// <summary>Import every PNG in the folder as a sprite (UI: no mipmaps, world props: mipmaps).</summary>
    public static void ImportSprites(string dir, bool world)
    {
        foreach (var file in Directory.GetFiles(dir, "*.png"))
        {
            string path = file.Replace('\\', '/');
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            bool rounded = Path.GetFileName(path).StartsWith("ui_round");
            var border = rounded ? new Vector4(40, 40, 40, 40) : Vector4.zero;
            bool isPart = PartPivots.TryGetValue(Path.GetFileNameWithoutExtension(path), out var pivot);
            bool pivotOk = !isPart || imp.spritePivot == pivot;
            if (imp.textureType == TextureImporterType.Sprite && imp.mipmapEnabled == world && imp.spriteBorder == border && pivotOk) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = world;
            imp.spritePixelsPerUnit = 100;
            imp.spriteBorder = border;
            if (isPart)
            {
                var st = new TextureImporterSettings();
                imp.ReadTextureSettings(st);
                st.spriteAlignment = (int)SpriteAlignment.Custom;
                st.spritePivot = pivot;
                imp.SetTextureSettings(st);
            }
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.maxTextureSize = path.Contains("/Backgrounds/") ? 4096 : 2048;
            imp.SaveAndReimport();
        }
    }

    public static Sprite UISprite(string name) => LoadSprite(UISpriteDir + "/" + name + ".png");
    public static Sprite Prop(string name) => LoadSprite(PropDir + "/" + name + ".png");

    static Sprite LoadSprite(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning("Chhat Hopper: missing sprite " + path);
        return s;
    }

    // ---------------------------------------------------------------- materials
    public static Material SpriteMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        return m != null ? m : AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
    }

    public static Material LineMaterial()
    {
        string path = MatDir + "/M_KiteString.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(1f, 0.95f, 0.85f) };
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ---------------------------------------------------------------- audio mixer
    /// <summary>
    /// Creates ChhatHopperMixer with Music and SFX groups and exposed "MusicVolume" / "SfxVolume".
    /// Unity has no public API to build a mixer from code, so this uses the editor's internal
    /// AudioMixerController through reflection (editor-only, never in the build).
    /// </summary>
    public static AudioMixer Mixer(out AudioMixerGroup music, out AudioMixerGroup sfx)
    {
        Directory.CreateDirectory(AudioDir);
        string path = AudioDir + "/ChhatHopperMixer.mixer";
        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
        if (mixer == null)
        {
            try { mixer = CreateMixerByReflection(path); }
            catch (Exception e) { Debug.LogWarning("Chhat Hopper: could not create the AudioMixer automatically (" + e.Message + "). Create it by hand: Assets > Create > Audio Mixer."); }
        }
        music = sfx = null;
        if (mixer == null) return null;
        var groups = mixer.FindMatchingGroups("Master");
        music = groups.FirstOrDefault(g => g.name == "Music");
        sfx = groups.FirstOrDefault(g => g.name == "SFX");
        return mixer;
    }

    static AudioMixer CreateMixerByReflection(string path)
    {
        var editorAsm = typeof(Editor).Assembly;
        var controllerType = editorAsm.GetType("UnityEditor.Audio.AudioMixerController");
        var groupType = editorAsm.GetType("UnityEditor.Audio.AudioMixerGroupController");
        var pathType = editorAsm.GetType("UnityEditor.Audio.AudioGroupParameterPath");
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        var controller = controllerType.GetMethod("CreateMixerControllerAtPath", all).Invoke(null, new object[] { path });
        var master = controllerType.GetProperty("masterGroup", all).GetValue(controller);
        var createGroup = controllerType.GetMethod("CreateNewGroup", all, null, new[] { typeof(string), typeof(bool) }, null);
        var addChild = controllerType.GetMethod("AddChildToParent", all);
        var addExposed = controllerType.GetMethod("AddExposedParameter", all);
        var exposedProp = controllerType.GetProperty("exposedParameters", all);
        var getVolumeGuid = groupType.GetMethod("GetGUIDForVolume", all);

        foreach (var (groupName, paramName) in new[] { ("Music", "MusicVolume"), ("SFX", "SfxVolume") })
        {
            var group = createGroup.Invoke(controller, new object[] { groupName, false });
            addChild.Invoke(controller, new[] { group, master });
            var guid = getVolumeGuid.Invoke(group, null);
            var paramPath = Activator.CreateInstance(pathType, all, null, new[] { group, guid }, null);
            addExposed.Invoke(controller, new[] { paramPath });

            // Rename the newly exposed parameter (it is created as "MyExposedParam").
            var arr = (Array)exposedProp.GetValue(controller);
            for (int i = 0; i < arr.Length; i++)
            {
                object item = arr.GetValue(i);
                var nameField = item.GetType().GetField("name", all);
                var guidField = item.GetType().GetField("guid", all);
                if (guidField.GetValue(item).Equals(guid))
                {
                    nameField.SetValue(item, paramName);
                    arr.SetValue(item, i);
                }
            }
            exposedProp.SetValue(controller, arr);
        }
        EditorUtility.SetDirty((UnityEngine.Object)controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
    }
}
