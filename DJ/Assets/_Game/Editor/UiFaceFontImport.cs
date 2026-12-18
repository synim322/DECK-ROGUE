using System.Text;
using UnityEditor;
using UnityEngine;

namespace DeckRogue.EditorTools
{
    /// <summary>
    /// Fader pixel face baked with Latin and Cyrillic glyphs.
    /// This is the face ShellUi.ResolveFont draws. The pixel atlas is not on the live path.
    /// </summary>
    public sealed class UiFaceFontPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessAsset()
        {
            if (assetPath != UiFaceFontImport.AssetPath)
                return;

            var importer = assetImporter as TrueTypeFontImporter;
            if (importer == null)
                return;

            UiFaceFontImport.Apply(importer);
        }
    }

    [InitializeOnLoad]
    public static class UiFaceFontImport
    {
        public const string AssetPath = "Assets/_Game/Client/Fonts/Resources/Fader.ttf";

        /// <summary>Largest menu title is 86. Bake near that so headlines stay sharp and small type scales down.</summary>
        public const int FaceSize = 80;

        static UiFaceFontImport()
        {
            EditorApplication.delayCall += Ensure;
        }

        public static void VerifyBatch()
        {
            Ensure();
            Font font = AssetDatabase.LoadAssetAtPath<Font>(AssetPath);
            var importer = AssetImporter.GetAtPath(AssetPath) as TrueTypeFontImporter;
            if (font == null || importer == null)
                throw new System.InvalidOperationException("UiFace font asset missing at " + AssetPath);

            Texture tex = font.material != null ? font.material.mainTexture : null;
            string texSize = tex != null ? tex.width + "x" + tex.height : "none";
            string missing = Missing(font, Probe);
            Debug.Log(
                "UiFace dynamic=" + font.dynamic
                + " fontSize=" + font.fontSize
                + " case=" + importer.fontTextureCase
                + " tex=" + texSize
                + " glyphs=" + (font.characterInfo != null ? font.characterInfo.Length : 0)
                + " missing=[" + missing + "]");

            if (font.dynamic || importer.fontTextureCase != FontTextureCase.CustomSet)
                throw new System.InvalidOperationException("UiFace is still dynamic.");
            if (!font.HasCharacter('A') || !font.HasCharacter('\u042F') || !font.HasCharacter('\u0451'))
                throw new System.InvalidOperationException("UiFace is missing Latin or Cyrillic.");
            if (missing.Length > 0)
                throw new System.InvalidOperationException("UiFace is missing UI glyphs: " + missing);
        }

        private static void Ensure()
        {
            var importer = AssetImporter.GetAtPath(AssetPath) as TrueTypeFontImporter;
            if (importer == null)
                return;
            if (Matches(importer))
                return;

            Apply(importer);
            importer.SaveAndReimport();
        }

        internal static void Apply(TrueTypeFontImporter importer)
        {
            string characters = Characters();
            importer.fontTextureCase = FontTextureCase.CustomSet;
            importer.customCharacters = characters;
            importer.fontSize = FaceSize;
            importer.characterPadding = 3;
            importer.characterSpacing = 1;
            importer.includeFontData = true;
            importer.fontRenderingMode = FontRenderingMode.Smooth;
        }

        private static bool Matches(TrueTypeFontImporter importer)
        {
            string chars = importer.customCharacters ?? "";
            return importer.fontTextureCase == FontTextureCase.CustomSet
                && importer.fontSize == FaceSize
                && importer.characterPadding == 3
                && importer.characterSpacing == 1
                && importer.includeFontData
                && importer.fontRenderingMode == FontRenderingMode.Smooth
                && chars.IndexOf('A') >= 0
                && chars.IndexOf('\u042F') >= 0
                && chars.IndexOf('\u00B7') >= 0;
        }

        /// <summary>ASCII, Russian, and the punctuation the booth actually draws.</summary>
        private static string Characters()
        {
            var seen = new bool[0x3000];
            var sb = new StringBuilder(420);
            AddRange(sb, seen, 32, 126);
            AddRange(sb, seen, 0x0400, 0x045F);
            int[] extra =
            {
                0x00A7, // §
                0x00AB, 0x00BB, // « »
                0x00B7, // ·
                0x00D7, // ×
                0x00E9, // é
                0x0394, // Δ
                0x03C0, // π
                0x2013, 0x2014, // – —
                0x00A0, 0x2011, 0x2018, 0x2019, 0x201C, 0x201D, 0x2022, 0x2116,
                0x2026, // …
                0x2190, 0x2191, 0x2192, 0x2193, 0x2194, // → ↔
                0x2212, // −
                0x2248, // ≈
                0x2264, 0x2265 // ≤ ≥
            };
            for (int i = 0; i < extra.Length; i++)
                Add(sb, seen, extra[i]);
            return sb.ToString();
        }

        private const string Probe = "AZaz09\u0410\u042F\u0430\u044F\u0401\u0451\u00B7\u00D7\u2014\u2026";

        private static string Missing(Font font, string probe)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < probe.Length; i++)
            {
                char glyph = probe[i];
                if (font.HasCharacter(glyph))
                    continue;
                if (sb.Length > 0)
                    sb.Append(' ');
                sb.Append("U+");
                sb.Append(((int)glyph).ToString("X4"));
            }

            return sb.ToString();
        }

        private static void AddRange(StringBuilder sb, bool[] seen, int from, int to)
        {
            for (int c = from; c <= to; c++)
                Add(sb, seen, c);
        }

        private static void Add(StringBuilder sb, bool[] seen, int code)
        {
            if (code < 0 || code >= seen.Length || seen[code])
                return;
            seen[code] = true;
            sb.Append((char)code);
        }
    }
}
