using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor
{
    /// <summary>
    /// better-fire: the textures of the fire of Anger, generated once with a fixed seed (no download, no licence):
    /// <list type="bullet">
    /// <item><see cref="Flipbook"/>: 512 x 512, 8 columns x 4 rows of 64 x 128 frames. Each row is one flame tongue that
    /// licks, sways and breaks up over its 8 frames (value noise scrolling upward over a teardrop outline). The colour is
    /// baked in (white-yellow core, orange, a red edge), alpha is the density.</item>
    /// <item><see cref="Smoke"/>: 128 x 128, a soft lumpy white puff (the particle colour makes it dark).</item>
    /// <item><see cref="Scorch"/>: 256 x 256, a dark irregular burn mark with a brown edge.</item>
    /// </list>
    /// An existing texture is kept: delete it to make it again.
    /// </summary>
    internal static class FireTextures
    {
        private const string Folder = "Assets/_Project/Materials/Emotions";
        internal const string FlipbookPath = Folder + "/FireFlipbook.png";
        internal const string SmokePath = Folder + "/SmokePuff.png";
        internal const string ScorchPath = Folder + "/Scorch.png";

        internal const int Columns = 8;
        internal const int Rows = 4;
        private const int FrameWidth = 64;
        private const int FrameHeight = 128;
        private const int Seed = 1210;

        internal static Texture2D Flipbook() => LoadOrMake(FlipbookPath, FrameWidth * Columns, FrameHeight * Rows, FlipbookPixel, true);

        internal static Texture2D Smoke() => LoadOrMake(SmokePath, 128, 128, SmokePixel, true);

        internal static Texture2D Scorch() => LoadOrMake(ScorchPath, 256, 256, ScorchPixel, true);

        private static Texture2D LoadOrMake(string path, int width, int height, Func<int, int, Color> pixel, bool mipmaps)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                Import(path, width, height, mipmaps);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            XRTestSceneBuilder.EnsureFolder(Folder);
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                pixels[y * width + x] = pixel(x, y);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            Import(path, width, height, mipmaps);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// The import settings (reimported only when one differs). High quality compression: the default one gave the
        /// additive flames coloured fringes (ASTC 4x4 on the Quest, BC7 on PC).
        /// </summary>
        private static void Import(string path, int width, int height, bool mipmaps)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var size = Mathf.NextPowerOfTwo(Mathf.Max(width, height));
            if (importer.textureType == TextureImporterType.Default && importer.alphaIsTransparency
                && importer.alphaSource == TextureImporterAlphaSource.FromInput && importer.mipmapEnabled == mipmaps
                && importer.wrapMode == TextureWrapMode.Clamp && importer.filterMode == FilterMode.Bilinear
                && importer.maxTextureSize == size && importer.textureCompression == TextureImporterCompression.CompressedHQ)
                return;
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.mipmapEnabled = mipmaps;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = size;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        // ---- The flame flipbook ---------------------------------------------------------------------------------

        private static Color FlipbookPixel(int px, int py)
        {
            var column = px / FrameWidth;
            var row = Rows - 1 - py / FrameHeight; // Unity's sheet animation counts rows from the top
            var x = px % FrameWidth;
            var y = py % FrameHeight;
            // A transparent border, so no frame bleeds into its neighbour in the smaller mip levels.
            if (x < 2 || x >= FrameWidth - 2 || y < 2 || y >= FrameHeight - 2)
                return Color.clear;
            var u = (x + 0.5f) / FrameWidth;
            var v = (y + 0.5f) / FrameHeight;
            return Flame(u, v, column / (float)Columns, Seed + 37 * row);
        }

        /// <summary>
        /// One flame tongue at time t (0: just born, near 1: breaking up): u across, v up, both 0..1.
        /// </summary>
        private static Color Flame(float u, float v, float t, int seed)
        {
            // Over its life the tongue rises a little, gets thinner and lower, and its top breaks up more.
            var rise = 0.1f * t;
            var length = 0.9f - 0.22f * t;
            var width = 1f - 0.4f * t;
            var erosion = 0.12f + 0.55f * t;

            var phase = seed * 0.37f;
            var n1 = Fbm(u * 2.6f + phase, v * 2.2f - t * 2.4f, seed, 4);
            var n2 = Fbm(u * 5.2f - phase, v * 4.6f - t * 3.8f, seed + 5, 4);

            var q = (v - 0.05f - rise) / length; // 0 at the base of the tongue, 1 at its tip
            if (q <= 0f || q >= 1f)
                return Color.clear;
            var sway = 0.08f * Mathf.Pow(q, 1.4f) * Mathf.Sin(2f * Mathf.PI * (q * 0.9f - t * 1.1f) + phase)
                       + (n1 - 0.5f) * 0.26f * q;
            var dx = Mathf.Abs(u - 0.5f - sway);
            // A teardrop: round at the bottom, pointed at the top.
            var halfWidth = 0.44f * width * Mathf.Sqrt(q) * (1f - q) / 0.385f;
            if (halfWidth <= 0.001f)
                return Color.clear;
            var density = Smooth(halfWidth, halfWidth * 0.3f, dx);
            density *= Smooth(erosion * 0.8f, erosion * 0.8f + 0.32f, n2 + (1f - q) * 0.55f);
            density *= Smooth(0f, 0.1f, q);
            if (density <= 0.002f)
                return Color.clear;
            var core = Smooth(halfWidth * 0.55f, 0f, dx) * Mathf.Pow(1f - q, 1.2f) * (1f - 0.7f * t);
            var heat = Mathf.Clamp01(density * (0.5f + 0.5f * (1f - q)) + core * 0.55f);
            var color = Ramp(heat);
            color.a = Mathf.Clamp01(density * 1.35f);
            return color;
        }

        private static Color Ramp(float heat)
        {
            var dark = new Color(0.55f, 0.08f, 0.02f);
            var red = new Color(0.95f, 0.3f, 0.05f);
            var orange = new Color(1f, 0.56f, 0.13f);
            var yellow = new Color(1f, 0.82f, 0.36f);
            var white = new Color(1f, 0.97f, 0.84f);
            if (heat < 0.25f) return Color.Lerp(dark, red, heat / 0.25f);
            if (heat < 0.55f) return Color.Lerp(red, orange, (heat - 0.25f) / 0.3f);
            if (heat < 0.8f) return Color.Lerp(orange, yellow, (heat - 0.55f) / 0.25f);
            return Color.Lerp(yellow, white, (heat - 0.8f) / 0.2f);
        }

        // ---- Smoke and scorch -----------------------------------------------------------------------------------

        private static Color SmokePixel(int x, int y)
        {
            var u = (x + 0.5f) / 128f;
            var v = (y + 0.5f) / 128f;
            var r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
            var lumps = Fbm(u * 4f, v * 4f, Seed + 101, 4);
            var alpha = Smooth(1f, 0.15f, r + (lumps - 0.5f) * 0.55f) * 0.9f;
            var shade = 0.72f + 0.28f * Fbm(u * 7f, v * 7f, Seed + 102, 3);
            return new Color(shade, shade, shade, alpha);
        }

        private static Color ScorchPixel(int x, int y)
        {
            var u = (x + 0.5f) / 256f;
            var v = (y + 0.5f) / 256f;
            var r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
            var edge = Fbm(u * 5f, v * 5f, Seed + 201, 4);
            var rr = r + (edge - 0.5f) * 0.4f;
            var alpha = Smooth(0.95f, 0.45f, rr) * (0.82f + 0.18f * Fbm(u * 22f, v * 22f, Seed + 202, 2));
            var soot = new Color(0.03f, 0.025f, 0.02f);
            var burnt = new Color(0.24f, 0.12f, 0.05f);
            var color = Color.Lerp(soot, burnt, Smooth(0.35f, 0.9f, rr));
            color.a = Mathf.Clamp01(alpha * 0.92f);
            return color;
        }

        // ---- Noise ----------------------------------------------------------------------------------------------

        /// <summary>Hermite step from edge0 to edge1 (also when edge0 is greater than edge1).</summary>
        private static float Smooth(float edge0, float edge1, float x)
        {
            var t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        private static float Noise(float x, float y, int seed)
        {
            var xi = Mathf.FloorToInt(x);
            var yi = Mathf.FloorToInt(y);
            var fx = x - xi;
            var fy = y - yi;
            var sx = fx * fx * (3f - 2f * fx);
            var sy = fy * fy * (3f - 2f * fy);
            var a = Mathf.Lerp(Hash(xi, yi, seed), Hash(xi + 1, yi, seed), sx);
            var b = Mathf.Lerp(Hash(xi, yi + 1, seed), Hash(xi + 1, yi + 1, seed), sx);
            return Mathf.Lerp(a, b, sy);
        }

        private static float Fbm(float x, float y, int seed, int octaves)
        {
            var sum = 0f;
            var amplitude = 0.5f;
            var total = 0f;
            for (var i = 0; i < octaves; i++)
            {
                sum += amplitude * Noise(x, y, seed + i * 17);
                total += amplitude;
                x *= 2f;
                y *= 2f;
                amplitude *= 0.5f;
            }
            return sum / total;
        }
    }
}
