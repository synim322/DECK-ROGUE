using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DeckRogue.EditorTools
{
    /// <summary>
    /// Turns the rasterized pixel atlas into a non-dynamic Font.
    /// The glyph art lives in PixelFaceRaster.py; this only binds the atlas.
    /// </summary>
    public static class PixelFaceFontBuilder
    {
        public const string AtlasPath = "Assets/_Game/Client/Fonts/Resources/UiFacePixelAtlas.png";
        public const string LayoutPath = "Assets/_Game/Editor/UiFacePixel.layout.txt";
        public const string FontPath = "Assets/_Game/Client/Fonts/Resources/UiFacePixel.fontsettings";
        public const string MaterialPath = "Assets/_Game/Client/Fonts/Resources/UiFacePixel.mat";

        [MenuItem("Deck Rogue/Rebuild Pixel Face")]
        public static void BuildMenu()
        {
            Build();
        }

        public static void BuildBatch()
        {
            Build();
        }

        public static void Build()
        {
            if (!File.Exists(LayoutPath))
                throw new FileNotFoundException("Pixel face layout missing.", LayoutPath);
            if (!File.Exists(AtlasPath))
                throw new FileNotFoundException("Pixel face atlas missing.", AtlasPath);

            ConfigureAtlas();
            Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            if (atlas == null)
                throw new InvalidDataException("Pixel face atlas did not import.");
            if (atlas.filterMode != FilterMode.Point)
                throw new InvalidDataException("Pixel face atlas is not point filtered.");

            List<Glyph> glyphs = ReadLayout(out int em, out int ascent, out int line);
            Material material = EnsureMaterial(atlas);
            Font font = EnsureFont(material, glyphs, em, ascent, line);

            if (font.dynamic)
                throw new InvalidDataException("Pixel face imported as a dynamic font.");
            if (font.fontSize != em)
                throw new InvalidDataException("Pixel face fontSize is " + font.fontSize + ", expected " + em);
            if (!font.HasCharacter('A') || !font.HasCharacter('\u042F') || !font.HasCharacter('\u0424'))
                throw new InvalidDataException("Pixel face is missing Latin or Cyrillic.");

            Debug.Log(
                "UiFacePixel dynamic=" + font.dynamic
                + " fontSize=" + font.fontSize
                + " ascent=" + font.ascent
                + " line=" + font.lineHeight
                + " glyphs=" + font.characterInfo.Length
                + " filter=" + atlas.filterMode
                + " tex=" + atlas.width + "x" + atlas.height);
        }

        private static void ConfigureAtlas()
        {
            var importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            }

            if (importer == null)
                throw new InvalidDataException("Pixel face atlas has no texture importer.");

            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Point;
            importer.anisoLevel = 0;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();
        }

        private static Material EnsureMaterial(Texture2D atlas)
        {
            Shader shader = Shader.Find("UI/Default");
            if (shader == null)
                shader = Shader.Find("GUI/Text Shader");
            if (shader == null)
                throw new InvalidDataException("No UI text shader for the pixel face.");

            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "UiFacePixel" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            material.shader = shader;
            material.mainTexture = atlas;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Font EnsureFont(Material material, List<Glyph> glyphs, int em, int ascent, int line)
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null)
            {
                font = new Font("UiFacePixel");
                AssetDatabase.CreateAsset(font, FontPath);
            }

            font.name = "UiFacePixel";
            font.material = material;

            float width = 1f;
            float height = 1f;
            Texture tex = material.mainTexture;
            if (tex != null && tex.width > 0 && tex.height > 0)
            {
                width = tex.width;
                height = tex.height;
            }

            var infos = new CharacterInfo[glyphs.Count];
            for (int i = 0; i < glyphs.Count; i++)
            {
                Glyph glyph = glyphs[i];
                var info = new CharacterInfo();
                info.index = glyph.Code;
                info.minX = glyph.Bearing;
                info.maxX = glyph.Bearing + glyph.Width;
                info.maxY = glyph.MaxY;
                info.minY = glyph.MinY;
                info.advance = glyph.Advance;
                if (glyph.Width > 0 && glyph.Height > 0)
                {
                    float u0 = glyph.X / width;
                    float u1 = (glyph.X + glyph.Width) / width;
                    float vTop = 1f - glyph.Y / height;
                    float vBottom = 1f - (glyph.Y + glyph.Height) / height;
                    info.uvBottomLeft = new Vector2(u0, vBottom);
                    info.uvBottomRight = new Vector2(u1, vBottom);
                    info.uvTopLeft = new Vector2(u0, vTop);
                    info.uvTopRight = new Vector2(u1, vTop);
                }

                infos[i] = info;
            }

            font.characterInfo = infos;

            SerializedObject so = new SerializedObject(font);
            SetNumber(so.FindProperty("m_FontSize"), em);
            SetNumber(so.FindProperty("m_LineSpacing"), line);
            SetNumber(so.FindProperty("m_Ascent"), ascent);
            SetNumber(so.FindProperty("m_Tracking"), 0);
            SetNumber(so.FindProperty("m_CharacterPadding"), 0);
            // A new Font starts at 0.1. Glyph verts are already in pixels, so 0.1
            // draws a whole word as one speck. 1 keeps each letter its own cell.
            SetNumber(so.FindProperty("m_PixelScale"), 1);
            SerializedProperty texture = so.FindProperty("m_Texture");
            if (texture != null)
                texture.objectReferenceValue = material.mainTexture;
            SerializedProperty legacy = so.FindProperty("m_UseLegacyBoundsCalculation");
            if (legacy != null && legacy.propertyType == SerializedPropertyType.Boolean)
                legacy.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(FontPath, ImportAssetOptions.ForceUpdate);
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            return font;
        }

        private static void SetNumber(SerializedProperty property, int value)
        {
            if (property == null)
                return;
            if (property.propertyType == SerializedPropertyType.Float)
                property.floatValue = value;
            else if (property.propertyType == SerializedPropertyType.Integer)
                property.intValue = value;
        }

        private static List<Glyph> ReadLayout(out int em, out int ascent, out int line)
        {
            em = 16;
            ascent = 15;
            line = 18;
            var glyphs = new List<Glyph>();
            string[] rows = File.ReadAllLines(LayoutPath);
            for (int i = 0; i < rows.Length; i++)
            {
                string row = rows[i].Trim();
                if (row.Length == 0)
                    continue;
                string[] parts = row.Split(' ');
                if (parts[0] == "em" && parts.Length > 1)
                    em = int.Parse(parts[1], CultureInfo.InvariantCulture);
                else if (parts[0] == "ascent" && parts.Length > 1)
                    ascent = int.Parse(parts[1], CultureInfo.InvariantCulture);
                else if (parts[0] == "line" && parts.Length > 1)
                    line = int.Parse(parts[1], CultureInfo.InvariantCulture);
                else if (parts[0] == "char" && parts.Length >= 10)
                {
                    glyphs.Add(new Glyph
                    {
                        Code = int.Parse(parts[1], CultureInfo.InvariantCulture),
                        X = int.Parse(parts[2], CultureInfo.InvariantCulture),
                        Y = int.Parse(parts[3], CultureInfo.InvariantCulture),
                        Width = int.Parse(parts[4], CultureInfo.InvariantCulture),
                        Height = int.Parse(parts[5], CultureInfo.InvariantCulture),
                        Advance = int.Parse(parts[6], CultureInfo.InvariantCulture),
                        MaxY = int.Parse(parts[7], CultureInfo.InvariantCulture),
                        MinY = int.Parse(parts[8], CultureInfo.InvariantCulture),
                        Bearing = int.Parse(parts[9], CultureInfo.InvariantCulture)
                    });
                }
            }

            if (glyphs.Count < 100)
                throw new InvalidDataException("Pixel face layout has " + glyphs.Count + " glyphs.");
            return glyphs;
        }

        private struct Glyph
        {
            public int Code;
            public int X;
            public int Y;
            public int Width;
            public int Height;
            public int Advance;
            public int MaxY;
            public int MinY;
            public int Bearing;
        }
    }
}
