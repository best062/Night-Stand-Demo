using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NightStand.Editor
{
    /// <summary>
    /// สังเคราะห์ไฟล์ภาพ PBR Texture (Albedo + Smoothness Alpha) และ Tangent-Space Normal Map (.png) ด้วยโค้ด
    /// เพื่อให้ถนนยางมะตอยเปียกสะท้อนแสงไฟ ผนังคอนกรีต ลายไม้โต๊ะ และโลหะมีมิติสมจริงใน Unity 6 URP
    /// </summary>
    public static class GreyboxTextureSynthesizer
    {
        public const string TextureOutputFolder = "Assets/_Project/Textures/Generated";

        public struct GeneratedTexturePack
        {
            public Texture2D asphaltAlbedoSmooth;
            public Texture2D asphaltNormal;

            public Texture2D concreteAlbedoSmooth;
            public Texture2D concreteNormal;

            public Texture2D woodAlbedoSmooth;
            public Texture2D woodNormal;

            public Texture2D metalAlbedoSmooth;
            public Texture2D metalNormal;

            public Texture2D grassAlbedoSmooth;
            public Texture2D grassNormal;

            public Texture2D softGlowParticle;
            public Texture2D volumetricBeam;
            public Texture2D fogCloudPuff;
        }

        public static GeneratedTexturePack GenerateAllTextures(bool forceRegenerate = false)
        {
            EnsureFolderExists(TextureOutputFolder);
            bool createdAny = false;

            // 1. Wet Asphalt (coarse aggregate + glossy rain puddles)
            createdAny |= WritePbrPairIfMissing(
                "T_WetAsphalt", 256, forceRegenerate,
                (u, v) =>
                {
                    float puddle = SmoothStep(0.46f, 0.68f, TileFbm(u, v, 3, 3, 11));
                    float grain = HashNoise(u * 256f, v * 256f, 97);
                    float fine = TileFbm(u, v, 16, 16, 23);

                    float baseVal = Mathf.Lerp(0.11f + grain * 0.06f + fine * 0.03f, 0.065f + grain * 0.015f, puddle);
                    float smoothness = Mathf.Lerp(0.28f + grain * 0.08f, 0.88f, puddle);
                    float height = Mathf.Lerp(grain * 0.65f + fine * 0.35f, 0.5f, puddle * 0.92f);
                    return (new Color(baseVal, baseVal, baseVal * 1.06f, smoothness), height);
                },
                normalStrength: 2.2f
            );

            // 2. Architectural Concrete / Stucco
            createdAny |= WritePbrPairIfMissing(
                "T_Concrete", 256, forceRegenerate,
                (u, v) =>
                {
                    float clouds = TileFbm(u, v, 5, 5, 31);
                    float pores = HashNoise(u * 192f, v * 192f, 47);
                    float vLine = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) < 0.025f ? -0.05f : 0f;

                    float lum = 0.72f + (clouds - 0.5f) * 0.16f + (pores - 0.5f) * 0.08f + vLine;
                    float smooth = Mathf.Clamp01(0.18f + clouds * 0.12f);
                    float height = clouds * 0.6f + pores * 0.4f + vLine * 2f;
                    return (new Color(lum * 0.96f, lum * 0.98f, lum, smooth), height);
                },
                normalStrength: 1.6f
            );

            // 3. Satin Walnut Desk Wood
            createdAny |= WritePbrPairIfMissing(
                "T_DeskWood", 256, forceRegenerate,
                (u, v) =>
                {
                    float warp = TileFbm(u, v, 4, 2, 61) * 0.18f;
                    float rings = Mathf.Sin((u * 14f + warp * 8f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float fiber = TileFbm(u, v, 24, 3, 73);

                    Color darkWood = new Color(0.28f, 0.16f, 0.09f);
                    Color lightWood = new Color(0.48f, 0.30f, 0.17f);
                    Color col = Color.Lerp(darkWood, lightWood, rings * 0.65f + fiber * 0.35f);
                    col.a = 0.52f + rings * 0.12f; // Satin polish smoothness
                    float height = rings * 0.45f + fiber * 0.55f;
                    return (col, height);
                },
                normalStrength: 1.1f
            );

            // 4. Brushed Dark Industrial Metal
            createdAny |= WritePbrPairIfMissing(
                "T_BrushedMetal", 256, forceRegenerate,
                (u, v) =>
                {
                    float streak = TileFbm(u, v, 4, 32, 89);
                    float scratch = HashNoise(Mathf.Floor(u * 64f), Mathf.Floor(v * 256f), 103) * 0.06f;
                    float lum = 0.62f + (streak - 0.5f) * 0.16f + scratch;
                    float smooth = 0.54f + streak * 0.18f;
                    return (new Color(lum * 0.95f, lum * 0.98f, lum * 1.03f, smooth), streak + scratch);
                },
                normalStrength: 1.0f
            );

            // 5. Damp Night Grass / Soil
            createdAny |= WritePbrPairIfMissing(
                "T_NightGrass", 256, forceRegenerate,
                (u, v) =>
                {
                    float patch = TileFbm(u, v, 6, 6, 131);
                    float blades = HashNoise(u * 220f, v * 220f, 149);
                    Color soil = new Color(0.07f, 0.08f, 0.06f);
                    Color moss = new Color(0.08f, 0.16f, 0.09f);
                    Color col = Color.Lerp(soil, moss, patch * 0.7f + blades * 0.3f);
                    col.a = 0.16f + patch * 0.14f;
                    return (col, blades * 0.7f + patch * 0.3f);
                },
                normalStrength: 2.0f
            );

            // 6. Soft Radial Glow Particle, 7. Volumetric Light Beam & 8. Billowing FBM Fog Cloud Puff
            createdAny |= WriteParticleSpriteIfMissing("T_SoftGlowParticle.png", 64, forceRegenerate);
            createdAny |= WriteVolumetricBeamIfMissing("T_VolumetricBeam.png", 128, forceRegenerate);
            createdAny |= WriteFogCloudPuffIfMissing("T_FogCloudPuff.png", 128, forceRegenerate);

            if (createdAny)
            {
                AssetDatabase.Refresh();
            }

            ConfigureImporter($"{TextureOutputFolder}/T_WetAsphalt_Albedo.png", isNormal: false, sRGB: true);
            ConfigureImporter($"{TextureOutputFolder}/T_WetAsphalt_Normal.png", isNormal: true, sRGB: false);
            ConfigureImporter($"{TextureOutputFolder}/T_Concrete_Albedo.png", isNormal: false, sRGB: true);
            ConfigureImporter($"{TextureOutputFolder}/T_Concrete_Normal.png", isNormal: true, sRGB: false);
            ConfigureImporter($"{TextureOutputFolder}/T_DeskWood_Albedo.png", isNormal: false, sRGB: true);
            ConfigureImporter($"{TextureOutputFolder}/T_DeskWood_Normal.png", isNormal: true, sRGB: false);
            ConfigureImporter($"{TextureOutputFolder}/T_BrushedMetal_Albedo.png", isNormal: false, sRGB: true);
            ConfigureImporter($"{TextureOutputFolder}/T_BrushedMetal_Normal.png", isNormal: true, sRGB: false);
            ConfigureImporter($"{TextureOutputFolder}/T_NightGrass_Albedo.png", isNormal: false, sRGB: true);
            ConfigureImporter($"{TextureOutputFolder}/T_NightGrass_Normal.png", isNormal: true, sRGB: false);
            ConfigureParticleImporter($"{TextureOutputFolder}/T_SoftGlowParticle.png");
            ConfigureParticleImporter($"{TextureOutputFolder}/T_VolumetricBeam.png");
            ConfigureParticleImporter($"{TextureOutputFolder}/T_FogCloudPuff.png");

            return new GeneratedTexturePack
            {
                asphaltAlbedoSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_WetAsphalt_Albedo.png"),
                asphaltNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_WetAsphalt_Normal.png"),
                concreteAlbedoSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_Concrete_Albedo.png"),
                concreteNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_Concrete_Normal.png"),
                woodAlbedoSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_DeskWood_Albedo.png"),
                woodNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_DeskWood_Normal.png"),
                metalAlbedoSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_BrushedMetal_Albedo.png"),
                metalNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_BrushedMetal_Normal.png"),
                grassAlbedoSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_NightGrass_Albedo.png"),
                grassNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_NightGrass_Normal.png"),
                softGlowParticle = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_SoftGlowParticle.png"),
                volumetricBeam = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_VolumetricBeam.png"),
                fogCloudPuff = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureOutputFolder}/T_FogCloudPuff.png")
            };
        }

        private static bool WritePbrPairIfMissing(
            string baseName,
            int size,
            bool force,
            Func<float, float, (Color albedoSmooth, float height)> sampler,
            float normalStrength)
        {
            string albedoAssetPath = $"{TextureOutputFolder}/{baseName}_Albedo.png";
            string normalAssetPath = $"{TextureOutputFolder}/{baseName}_Normal.png";
            string albedoFull = Path.GetFullPath(albedoAssetPath);
            string normalFull = Path.GetFullPath(normalAssetPath);

            if (!force && File.Exists(albedoFull) && File.Exists(normalFull))
            {
                return false;
            }

            Color[] albedoPixels = new Color[size * size];
            float[,] heights = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    var res = sampler(u, v);
                    albedoPixels[y * size + x] = res.albedoSmooth;
                    heights[x, y] = res.height;
                }
            }

            Color[] normalPixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                int yUp = (y + 1) % size;
                int yDown = (y - 1 + size) % size;
                for (int x = 0; x < size; x++)
                {
                    int xRight = (x + 1) % size;
                    int xLeft = (x - 1 + size) % size;

                    float dX = (heights[xRight, y] - heights[xLeft, y]) * normalStrength;
                    float dY = (heights[x, yUp] - heights[x, yDown]) * normalStrength;

                    Vector3 n = new Vector3(-dX, -dY, 1f).normalized;
                    normalPixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            SaveTexturePng(albedoFull, size, albedoPixels, linear: false);
            SaveTexturePng(normalFull, size, normalPixels, linear: true);

            AssetDatabase.ImportAsset(albedoAssetPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(normalAssetPath, ImportAssetOptions.ForceUpdate);
            return true;
        }

        private static bool WriteParticleSpriteIfMissing(string fileName, int size, bool force)
        {
            string assetPath = $"{TextureOutputFolder}/{fileName}";
            string fullPath = Path.GetFullPath(assetPath);
            if (!force && File.Exists(fullPath))
            {
                return false;
            }

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 2.4f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            SaveTexturePng(fullPath, size, pixels, linear: false);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return true;
        }

        /// <summary>
        /// สังเคราะห์กลุ่มควันหมอก FBM ขอบฟุ้งนุ่ม (T_FogCloudPuff.png) สำหรับสร้างมวลหมอกลอยผ่านถนนและแนวป่าสน
        /// </summary>
        private static bool WriteFogCloudPuffIfMissing(string fileName, int size, bool force)
        {
            string assetPath = $"{TextureOutputFolder}/{fileName}";
            string fullPath = Path.GetFullPath(assetPath);
            if (!force && File.Exists(fullPath))
            {
                return false;
            }

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Radial Gaussian mask so outer borders always reach 0.0 alpha cleanly
                    float radialMask = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.85f);

                    // Multi-octave billowing cloud noise
                    float n1 = TileFbm(u, v, 3, 3, 211);
                    float n2 = TileFbm(u + 0.37f, v + 0.19f, 7, 7, 277);
                    float cloudBody = Mathf.Clamp01(0.42f + n1 * 0.45f + n2 * 0.25f);

                    float alpha = Mathf.Clamp01(radialMask * cloudBody);
                    pixels[y * size + x] = new Color(0.88f, 0.94f, 1.0f, alpha);
                }
            }

            SaveTexturePng(fullPath, size, pixels, linear: false);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return true;
        }

        /// <summary>
        /// สังเคราะห์กราเดียนต์ลำแสงพุ่งผ่านหมอก (v = 0 โคนไฟนุ่ม -> พุ่งเข้มช่วงต้น -> จางหายเป็นหมอกที่ปลาย v = 1 พร้อมคลื่นฝุ่นจางๆ)
        /// </summary>
        private static bool WriteVolumetricBeamIfMissing(string fileName, int size, bool force)
        {
            string assetPath = $"{TextureOutputFolder}/{fileName}";
            string fullPath = Path.GetFullPath(assetPath);
            if (!force && File.Exists(fullPath))
            {
                return false;
            }

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1); // 0 = near lens, 1 = far beam tip
                float nearFade = SmoothStep(0.0f, 0.09f, v);
                float farFade = Mathf.Pow(Mathf.Clamp01(1f - v), 2.35f);
                float lengthAlpha = nearFade * farFade;

                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    // Subtle vertical dust streak modulation so the beam looks misty in air
                    float streak = 0.86f + 0.14f * Mathf.Sin(u * Mathf.PI * 6f) * Mathf.Cos(v * Mathf.PI * 3f);
                    float alpha = Mathf.Clamp01(lengthAlpha * streak);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            SaveTexturePng(fullPath, size, pixels, linear: false);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return true;
        }

        private static void SaveTexturePng(string fullPath, int size, Color[] pixels, bool linear)
        {
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: true, linear: linear);
            tex.SetPixels(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(fullPath, png);
        }

        private static void ConfigureImporter(string assetPath, bool isNormal, bool sRGB)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool changed = false;
            TextureImporterType desiredType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != desiredType) { importer.textureType = desiredType; changed = true; }
            if (!isNormal && importer.sRGBTexture != sRGB) { importer.sRGBTexture = sRGB; changed = true; }
            if (!isNormal && importer.alphaSource != TextureImporterAlphaSource.FromInput)
            {
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                changed = true;
            }
            if (!isNormal && importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = false;
                changed = true;
            }
            if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; changed = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; changed = true; }
            if (importer.anisoLevel != 8) { importer.anisoLevel = 8; changed = true; }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureParticleImporter(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static void EnsureFolderExists(string assetFolder)
        {
            string[] parts = assetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        // =====================================================================
        // Seamless Periodic Tileable Noise Helpers
        // =====================================================================
        private static float TileFbm(float u, float v, int freqX, int freqY, int seed)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            int fx = freqX;
            int fy = freqY;

            for (int oct = 0; oct < 3; oct++)
            {
                sum += PeriodicValueNoise(u * fx, v * fy, fx, fy, seed + oct * 17) * amp;
                norm += amp;
                amp *= 0.5f;
                fx *= 2;
                fy *= 2;
            }
            return sum / norm;
        }

        private static float PeriodicValueNoise(float x, float y, int periodX, int periodY, int seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;

            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);

            int x0 = ((ix % periodX) + periodX) % periodX;
            int x1 = (x0 + 1) % periodX;
            int y0 = ((iy % periodY) + periodY) % periodY;
            int y1 = (y0 + 1) % periodY;

            float n00 = HashInt(x0, y0, seed);
            float n10 = HashInt(x1, y0, seed);
            float n01 = HashInt(x0, y1, seed);
            float n11 = HashInt(x1, y1, seed);

            return Mathf.Lerp(Mathf.Lerp(n00, n10, sx), Mathf.Lerp(n01, n11, sx), sy);
        }

        private static float HashNoise(float x, float y, int seed)
        {
            return HashInt(Mathf.FloorToInt(x), Mathf.FloorToInt(y), seed);
        }

        private static float HashInt(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
