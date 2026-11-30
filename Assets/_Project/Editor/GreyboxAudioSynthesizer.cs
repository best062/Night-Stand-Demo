using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NightStand.Editor
{
    /// <summary>
    /// สร้างไฟล์เสียง .wav (16-bit 44.1kHz PCM) แบบ Procedural Royalty-Free สำหรับฉากทดสอบ Night Stand
    /// เพื่อให้ทุกระบบในเกมมีทั้ง BGM บรรยากาศกลางคืนและ Sound Effect ครบทุกจุดโดยไม่ต้องพึ่งไฟล์ภายนอก
    /// </summary>
    public static class GreyboxAudioSynthesizer
    {
        public const string AudioOutputFolder = "Assets/_Project/Audio/Generated";
        private const int SampleRate = 44100;

        public struct GeneratedAudioPack
        {
            public AudioClip nightAmbienceBgm;
            public AudioClip flashlightClick;
            public AudioClip keyUnlock;
            public AudioClip lockedRattle;
            public AudioClip terminalBeep;
            public AudioClip printerDispatch;
            public AudioClip radioChirp;
            public AudioClip questComplete;
            public AudioClip eliminatorFire;
            public AudioClip eliminatorPurge;
            public AudioClip jumpscareSting;
            public AudioClip policeSirenArrest;
            public AudioClip badEndingDread;
            public AudioClip goodEndingDawn;
            public AudioClip gateMotor;
            public AudioClip carEngineIdle;
            public AudioClip carHornImpatient;
        }

        public static GeneratedAudioPack GenerateAllAudioAssets(bool forceRegenerate = false)
        {
            EnsureFolderExists(AudioOutputFolder);

            bool createdAny = false;
            createdAny |= WriteIfMissing("BGM_NightAmbience.wav", forceRegenerate, BuildNightAmbienceLoop);
            createdAny |= WriteIfMissing("SFX_FlashlightClick.wav", forceRegenerate, BuildFlashlightClick);
            createdAny |= WriteIfMissing("SFX_KeyUnlock.wav", forceRegenerate, BuildKeyUnlock);
            createdAny |= WriteIfMissing("SFX_LockedRattle.wav", forceRegenerate, BuildLockedRattle);
            createdAny |= WriteIfMissing("SFX_TerminalBeep.wav", forceRegenerate, BuildTerminalBeep);
            createdAny |= WriteIfMissing("SFX_PrinterDispatch.wav", forceRegenerate, BuildPrinterDispatch);
            createdAny |= WriteIfMissing("SFX_RadioChirp.wav", forceRegenerate, BuildRadioChirp);
            createdAny |= WriteIfMissing("SFX_QuestComplete.wav", forceRegenerate, BuildQuestComplete);
            createdAny |= WriteIfMissing("SFX_EliminatorFire.wav", forceRegenerate, BuildEliminatorFire);
            createdAny |= WriteIfMissing("SFX_EliminatorPurge.wav", forceRegenerate, BuildEliminatorPurge);
            createdAny |= WriteIfMissing("SFX_JumpscareSting.wav", forceRegenerate, BuildJumpscareSting);
            createdAny |= WriteIfMissing("SFX_PoliceSirenArrest.wav", forceRegenerate, BuildPoliceSiren);
            createdAny |= WriteIfMissing("SFX_BadEndingDread.wav", forceRegenerate, BuildBadEndingDread);
            createdAny |= WriteIfMissing("SFX_GoodEndingDawn.wav", forceRegenerate, BuildGoodEndingDawn);
            createdAny |= WriteIfMissing("SFX_GateMotor.wav", forceRegenerate, BuildGateMotor);
            createdAny |= WriteIfMissing("SFX_CarEngineIdle.wav", forceRegenerate, BuildCarEngineIdleLoop);
            createdAny |= WriteIfMissing("SFX_CarHornImpatient.wav", forceRegenerate, BuildImpatientCarHorn);

            if (createdAny)
            {
                AssetDatabase.Refresh();
            }

            return new GeneratedAudioPack
            {
                nightAmbienceBgm = LoadClip("BGM_NightAmbience.wav"),
                flashlightClick = LoadClip("SFX_FlashlightClick.wav"),
                keyUnlock = LoadClip("SFX_KeyUnlock.wav"),
                lockedRattle = LoadClip("SFX_LockedRattle.wav"),
                terminalBeep = LoadClip("SFX_TerminalBeep.wav"),
                printerDispatch = LoadClip("SFX_PrinterDispatch.wav"),
                radioChirp = LoadClip("SFX_RadioChirp.wav"),
                questComplete = LoadClip("SFX_QuestComplete.wav"),
                eliminatorFire = LoadClip("SFX_EliminatorFire.wav"),
                eliminatorPurge = LoadClip("SFX_EliminatorPurge.wav"),
                jumpscareSting = LoadClip("SFX_JumpscareSting.wav"),
                policeSirenArrest = LoadClip("SFX_PoliceSirenArrest.wav"),
                badEndingDread = LoadClip("SFX_BadEndingDread.wav"),
                goodEndingDawn = LoadClip("SFX_GoodEndingDawn.wav"),
                gateMotor = LoadClip("SFX_GateMotor.wav"),
                carEngineIdle = LoadClip("SFX_CarEngineIdle.wav"),
                carHornImpatient = LoadClip("SFX_CarHornImpatient.wav")
            };
        }

        private static AudioClip LoadClip(string fileName)
        {
            string assetPath = $"{AudioOutputFolder}/{fileName}";
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            }
            return clip;
        }

        private static bool WriteIfMissing(string fileName, bool force, Func<float[]> generator)
        {
            string assetPath = $"{AudioOutputFolder}/{fileName}";
            string fullPath = Path.GetFullPath(assetPath);
            if (!force && File.Exists(fullPath))
            {
                return false;
            }

            float[] samples = generator();
            WriteWav16Mono(fullPath, samples, SampleRate);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return true;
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
        // Procedural Sound Generators
        // =====================================================================

        /// <summary>
        /// 12-second seamless dark atmospheric night drone + soft wind + distant crickets
        /// </summary>
        private static float[] BuildNightAmbienceLoop()
        {
            const float duration = 12.0f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[count];
            System.Random rng = new System.Random(26201);

            // Low-pass filtered wind state
            float lpWind = 0f;

            // Exact integer cycles over 12s for seamless phase looping
            float fRoot = Mathf.Round(55f * duration) / duration;      // ~55 Hz (A1)
            float fFifth = Mathf.Round(82.5f * duration) / duration;   // ~82.5 Hz (E2)
            float fMinor = Mathf.Round(130.8f * duration) / duration;  // ~130.8 Hz (C3 eerie minor)
            float fHigh = Mathf.Round(220f * duration) / duration;     // ~220 Hz ghostly harmonic

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float loopPhase = (i / (float)count) * Mathf.PI * 2f;

                // Dark ambient pad with slow breathing LFOs (integer cycles per 12s)
                float lfo1 = 0.65f + 0.35f * Mathf.Sin(loopPhase * 1f);
                float lfo2 = 0.50f + 0.50f * Mathf.Sin(loopPhase * 2f + 1.1f);

                float drone =
                    Mathf.Sin(2f * Mathf.PI * fRoot * t) * 0.16f * lfo1 +
                    Mathf.Sin(2f * Mathf.PI * fFifth * t) * 0.10f +
                    Mathf.Sin(2f * Mathf.PI * fMinor * t) * 0.055f * lfo2 +
                    Mathf.Sin(2f * Mathf.PI * fHigh * t) * 0.022f * (1f - lfo2);

                // Soft night wind (low-pass filtered white noise, faded at loop seam and cross-blended)
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutoff = 0.012f + 0.008f * Mathf.Sin(loopPhase * 3f);
                lpWind += cutoff * (white - lpWind);
                float seamSmooth = 0.85f + 0.15f * (1f - Mathf.Cos(loopPhase));

                // Distant subtle night crickets (around 4.2kHz pulsed chirps at specific moments away from loop edges)
                float cricket = 0f;
                cricket += CricketBurst(t, 2.2f, 4180f) * 0.032f;
                cricket += CricketBurst(t, 2.55f, 4180f) * 0.028f;
                cricket += CricketBurst(t, 6.8f, 3960f) * 0.025f;
                cricket += CricketBurst(t, 7.15f, 3960f) * 0.022f;
                cricket += CricketBurst(t, 10.1f, 4250f) * 0.026f;

                buf[i] = Mathf.Clamp(drone + lpWind * 0.18f * seamSmooth + cricket, -0.85f, 0.85f);
            }

            return buf;
        }

        private static float CricketBurst(float t, float startTime, float freq)
        {
            float dt = t - startTime;
            if (dt < 0f || dt > 0.24f) return 0f;
            // 4 tiny pulses inside 0.24s
            float pulseEnv = Mathf.Max(0f, Mathf.Sin(dt / 0.06f * Mathf.PI));
            float window = Mathf.Sin((dt / 0.24f) * Mathf.PI);
            return Mathf.Sin(2f * Mathf.PI * freq * dt) * pulseEnv * window;
        }

        private static float[] BuildFlashlightClick()
        {
            int count = Mathf.RoundToInt(SampleRate * 0.14f);
            float[] buf = new float[count];
            System.Random rng = new System.Random(101);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                // Press click at t=0, release snap at t=0.045s
                float env1 = Mathf.Exp(-t * 140f);
                float env2 = t >= 0.045f ? Mathf.Exp(-(t - 0.045f) * 170f) : 0f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float tone1 = Mathf.Sin(2f * Mathf.PI * 1650f * t) * env1;
                float tone2 = Mathf.Sin(2f * Mathf.PI * 2350f * t) * env2;
                buf[i] = Mathf.Clamp((tone1 + tone2) * 0.45f + noise * (env1 + env2) * 0.35f, -0.9f, 0.9f);
            }
            return buf;
        }

        private static float[] BuildKeyUnlock()
        {
            int count = Mathf.RoundToInt(SampleRate * 0.38f);
            float[] buf = new float[count];
            System.Random rng = new System.Random(202);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                // Key insert metallic clink + heavy latch slide at 0.14s
                float e1 = Mathf.Exp(-t * 55f);
                float e2 = t >= 0.14f ? Mathf.Exp(-(t - 0.14f) * 32f) : 0f;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);

                float metal1 = (Mathf.Sin(2f * Mathf.PI * 1920f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 3180f * t)) * e1 * 0.25f;
                float latch = (Mathf.Sin(2f * Mathf.PI * 620f * t) + 0.8f * Mathf.Sin(2f * Mathf.PI * 1280f * t) + n * 0.4f) * e2 * 0.42f;
                buf[i] = Mathf.Clamp(metal1 + latch, -0.9f, 0.9f);
            }
            return buf;
        }

        private static float[] BuildLockedRattle()
        {
            int count = Mathf.RoundToInt(SampleRate * 0.34f);
            float[] buf = new float[count];
            System.Random rng = new System.Random(303);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                // Two low buzzer/rattle thuds
                float e1 = t < 0.14f ? Mathf.Exp(-t * 28f) : 0f;
                float e2 = t >= 0.16f ? Mathf.Exp(-(t - 0.16f) * 28f) : 0f;
                float env = e1 + e2;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float buzz = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 145f * t)) * 0.25f + Mathf.Sin(2f * Mathf.PI * 290f * t) * 0.25f;
                buf[i] = Mathf.Clamp((buzz + n * 0.2f) * env, -0.85f, 0.85f);
            }
            return buf;
        }

        private static float[] BuildTerminalBeep()
        {
            int count = Mathf.RoundToInt(SampleRate * 0.24f);
            float[] buf = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float freq = t < 0.09f ? 880f : 1320f;
                float localT = t < 0.09f ? t : (t - 0.09f);
                float env = Mathf.Exp(-localT * 18f) * SmoothAttack(localT, 0.005f);
                buf[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.48f, -0.9f, 0.9f);
            }
            return buf;
        }

        private static float[] BuildPrinterDispatch()
        {
            int count = Mathf.RoundToInt(SampleRate * 0.68f);
            float[] buf = new float[count];
            System.Random rng = new System.Random(404);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float sample = 0f;
                if (t < 0.46f)
                {
                    // Stepper motor + paper feed ticks
                    float stepMod = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 28f * t);
                    float motor = Mathf.Sin(2f * Mathf.PI * 340f * t) * 0.22f + Mathf.Sin(2f * Mathf.PI * 680f * t) * 0.12f;
                    float paperNoise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.12f;
                    sample = (motor + paperNoise) * stepMod;
                }
                else
                {
                    // Dispatch ready chime
                    float dt = t - 0.46f;
                    float env = Mathf.Exp(-dt * 14f) * SmoothAttack(dt, 0.004f);
                    sample = (Mathf.Sin(2f * Mathf.PI * 1046.5f * dt) + 0.4f * Mathf.Sin(2f * Mathf.PI * 2093f * dt)) * env * 0.36f;
                }
                buf[i] = Mathf.Clamp(sample, -0.85f, 0.85f);
            }
            return buf;
        }

        private static float[] BuildRadioChirp()
        {
            int count = Mathf.RoundToInt(SampleRate * 0.36f);
            float[] buf = new float[count];
            System.Random rng = new System.Random(505);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float sample;
                if (t < 0.06f)
                {
                    // Short radio static squelch burst
                    sample = n * 0.26f;
                }
                else if (t < 0.16f)
                {
                    sample = Mathf.Sin(2f * Mathf.PI * 1560f * t) * 0.35f + n * 0.04f;
                }
                else if (t < 0.27f)
                {
                    sample = Mathf.Sin(2f * Mathf.PI * 1980f * t) * 0.35f + n * 0.04f;
                }
                else
                {
                    float tail = Mathf.Exp(-(t - 0.27f) * 35f);
                    sample = n * 0.22f * tail;
                }
                buf[i] = Mathf.Clamp(sample, -0.85f, 0.85f);
            }
            return buf;
        }

        private static float[] BuildQuestComplete()
        {
            int count = Mathf.RoundToInt(SampleRate * 0.78f);
            float[] buf = new float[count];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f }; // C5 - E5 - G5 - C6

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float start = n * 0.11f;
                    if (t >= start)
                    {
                        float dt = t - start;
                        float env = Mathf.Exp(-dt * 6.5f) * SmoothAttack(dt, 0.006f);
                        sum += (Mathf.Sin(2f * Mathf.PI * notes[n] * dt) + 0.25f * Mathf.Sin(4f * Mathf.PI * notes[n] * dt)) * env * 0.22f;
                    }
                }
                buf[i] = Mathf.Clamp(sum, -0.9f, 0.9f);
            }
            return buf;
        }

        private static float[] BuildEliminatorFire()
        {
            int count = Mathf.RoundToInt(SampleRate * 0.55f);
            float[] buf = new float[count];
            System.Random rng = new System.Random(606);
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                // Rapidly dropping high-energy plasma sweep + punchy transient
                float freq = 180f + 2200f * Mathf.Exp(-t * 16f);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = Mathf.Exp(-t * 7.5f);
                float crack = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 28f) * 0.45f;
                float zap = (Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 2.1f) * 0.25f) * env;
                buf[i] = Mathf.Clamp(zap + crack, -0.95f, 0.95f);
            }
            return buf;
        }

        private static float[] BuildEliminatorPurge()
        {
            int count = Mathf.RoundToInt(SampleRate * 0.9f);
            float[] buf = new float[count];
            System.Random rng = new System.Random(707);
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float subFreq = 45f + 95f * Mathf.Exp(-t * 6f);
                phase += (2f * Mathf.PI * subFreq) / SampleRate;
                float env = Mathf.Exp(-t * 3.6f) * SmoothAttack(t, 0.008f);
                float hiss = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 5.5f) * 0.22f;
                buf[i] = Mathf.Clamp(Mathf.Sin(phase) * 0.68f * env + hiss, -0.95f, 0.95f);
            }
            return buf;
        }

        private static float[] BuildJumpscareSting()
        {
            int count = Mathf.RoundToInt(SampleRate * 1.15f);
            float[] buf = new float[count];
            System.Random rng = new System.Random(808);

            // Dissonant horror cluster (sharp minor 2nds & tritones + sub impact)
            float[] cluster = { 110f, 233.08f, 311.13f, 329.63f, 466.16f, 622.25f, 932.33f };

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 2.8f) * SmoothAttack(t, 0.004f);
                float sum = 0f;
                float bend = 1f + 0.03f * Mathf.Sin(2f * Mathf.PI * 11f * t);
                for (int k = 0; k < cluster.Length; k++)
                {
                    float f = cluster[k] * bend;
                    // Saw-ish richness via fundamental + 2nd harmonic
                    sum += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.45f * Mathf.Sin(4f * Mathf.PI * f * t)) * 0.12f;
                }
                float impactNoise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 14f) * 0.4f;
                buf[i] = Mathf.Clamp((sum + impactNoise) * env, -0.95f, 0.95f);
            }
            return buf;
        }

        private static float[] BuildPoliceSiren()
        {
            int count = Mathf.RoundToInt(SampleRate * 2.2f);
            float[] buf = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float freq = 780f + 320f * Mathf.Sin(2f * Mathf.PI * 1.6f * t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float fadeOut = t > 1.8f ? (2.2f - t) / 0.4f : 1f;
                float fadeIn = SmoothAttack(t, 0.05f);
                float tone = (Mathf.Sin(phase) * 0.42f + Mathf.Sin(phase * 2f) * 0.12f) * fadeIn * fadeOut;
                buf[i] = Mathf.Clamp(tone, -0.85f, 0.85f);
            }
            return buf;
        }

        private static float[] BuildBadEndingDread()
        {
            int count = Mathf.RoundToInt(SampleRate * 2.1f);
            float[] buf = new float[count];
            float[] freqs = { 55f, 65.41f, 82.41f, 116.54f, 155.56f };

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = SmoothAttack(t, 0.08f) * Mathf.Exp(-t * 1.15f);
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    sum += (Mathf.Sin(2f * Mathf.PI * freqs[k] * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * freqs[k] * t)) * 0.18f;
                }
                buf[i] = Mathf.Clamp(sum * env, -0.9f, 0.9f);
            }
            return buf;
        }

        private static float[] BuildGoodEndingDawn()
        {
            int count = Mathf.RoundToInt(SampleRate * 2.0f);
            float[] buf = new float[count];
            // Warm major 9th dawn resolution chord (C4 - E4 - G4 - B4 - D5)
            float[] freqs = { 261.63f, 329.63f, 392.00f, 493.88f, 587.33f };

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = SmoothAttack(t, 0.1f) * Mathf.Exp(-t * 1.2f);
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[k] * t) * 0.17f;
                }
                buf[i] = Mathf.Clamp(sum * env, -0.9f, 0.9f);
            }
            return buf;
        }

        private static float[] BuildGateMotor()
        {
            int count = Mathf.RoundToInt(SampleRate * 2.25f);
            float[] buf = new float[count];
            System.Random rng = new System.Random(909);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float motorEnv = SmoothAttack(t, 0.06f) * (t > 2.05f ? Mathf.Max(0f, (2.15f - t) / 0.1f) : 1f);
                float hum = (Mathf.Sin(2f * Mathf.PI * 118f * t) * 0.22f +
                             Mathf.Sin(2f * Mathf.PI * 236f * t) * 0.14f +
                             Mathf.Sin(2f * Mathf.PI * 354f * t) * 0.06f) * motorEnv;

                // Mechanical lock clunk at end (t = 2.12s)
                float clunk = 0f;
                if (t >= 2.12f)
                {
                    float dt = t - 2.12f;
                    float cEnv = Mathf.Exp(-dt * 45f);
                    clunk = (Mathf.Sin(2f * Mathf.PI * 190f * dt) * 0.35f + (float)(rng.NextDouble() * 2.0 - 1.0) * 0.25f) * cEnv;
                }
                buf[i] = Mathf.Clamp(hum + clunk, -0.85f, 0.85f);
            }
            return buf;
        }

        /// <summary>
        /// 2.0-second seamless 4-cylinder car engine idle loop (~840 RPM = 28 Hz firing frequency)
        /// </summary>
        private static float[] BuildCarEngineIdleLoop()
        {
            const float duration = 2.0f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[count];

            // Exact integer frequencies over 2.0s for zero-click seamless loop
            const float fBase = 28f; // 56 cycles in 2.0s
            const float fSub = 14f;  // 28 cycles in 2.0s

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float chug = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 7f * t);
                float rumble =
                    Mathf.Sin(2f * Mathf.PI * fSub * t) * 0.18f +
                    Mathf.Sin(2f * Mathf.PI * fBase * t) * 0.28f +
                    Mathf.Sin(2f * Mathf.PI * (fBase * 2f) * t) * 0.18f +
                    Mathf.Sin(2f * Mathf.PI * (fBase * 3f) * t) * 0.09f +
                    Mathf.Sin(2f * Mathf.PI * (fBase * 4f) * t) * 0.04f;

                buf[i] = Mathf.Clamp(rumble * chug, -0.8f, 0.8f);
            }
            return buf;
        }

        /// <summary>
        /// 0.82-second dual-tone automotive horn ("BEEP-BEEEEP!") for impatient queued/waiting vehicles
        /// </summary>
        private static float[] BuildImpatientCarHorn()
        {
            const float duration = 0.82f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[count];

            const float fLow = 408f;  // Automotive dual-horn low reed (~G#4)
            const float fHigh = 510f; // Automotive dual-horn high reed (~C5 major third)

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = 0f;

                // Jab 1: 0.01s..0.16s ("BEEP")
                if (t >= 0.01f && t < 0.16f)
                {
                    float localT = t - 0.01f;
                    env = SmoothAttack(localT, 0.012f) * Mathf.Clamp01((0.16f - t) / 0.02f);
                }
                // Jab 2: 0.24s..0.68s ("BEEEEP!")
                else if (t >= 0.24f && t < 0.72f)
                {
                    float localT = t - 0.24f;
                    env = SmoothAttack(localT, 0.014f) * Mathf.Clamp01((0.72f - t) / 0.06f);
                }

                // Brassy dual-diaphragm waveform with upper harmonics & soft saturation
                float toneLow =
                    Mathf.Sin(2f * Mathf.PI * fLow * t) * 0.50f +
                    Mathf.Sin(2f * Mathf.PI * (fLow * 2f) * t) * 0.26f +
                    Mathf.Sin(2f * Mathf.PI * (fLow * 3f) * t) * 0.14f +
                    Mathf.Sin(2f * Mathf.PI * (fLow * 4f) * t) * 0.06f;

                float toneHigh =
                    Mathf.Sin(2f * Mathf.PI * fHigh * t) * 0.48f +
                    Mathf.Sin(2f * Mathf.PI * (fHigh * 2f) * t) * 0.24f +
                    Mathf.Sin(2f * Mathf.PI * (fHigh * 3f) * t) * 0.12f +
                    Mathf.Sin(2f * Mathf.PI * (fHigh * 4f) * t) * 0.05f;

                float brass = (float)Math.Tanh((toneLow + toneHigh) * 1.45f) * 0.74f;
                buf[i] = Mathf.Clamp(brass * env, -0.88f, 0.88f);
            }

            return buf;
        }

        private static float SmoothAttack(float t, float attackSeconds)
        {
            if (attackSeconds <= 0f) return 1f;
            return Mathf.Clamp01(t / attackSeconds);
        }

        // =====================================================================
        // Standard 16-bit PCM RIFF WAVE Writer
        // =====================================================================
        private static void WriteWav16Mono(string filePath, float[] samples, int sampleRate)
        {
            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            int dataByteCount = samples.Length * 2;
            using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                // RIFF header
                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataByteCount);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });

                // fmt subchunk
                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);                 // Subchunk1Size for PCM
                bw.Write((short)1);           // AudioFormat = 1 (PCM)
                bw.Write((short)1);           // NumChannels = 1 (Mono)
                bw.Write(sampleRate);         // SampleRate
                bw.Write(sampleRate * 2);     // ByteRate = SampleRate * NumChannels * BitsPerSample/8
                bw.Write((short)2);           // BlockAlign = NumChannels * BitsPerSample/8
                bw.Write((short)16);          // BitsPerSample = 16

                // data subchunk
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(dataByteCount);

                for (int i = 0; i < samples.Length; i++)
                {
                    float clamped = Mathf.Clamp(samples[i], -1f, 1f);
                    short pcm = (short)Mathf.RoundToInt(clamped * 32767f);
                    bw.Write(pcm);
                }
            }
        }
    }
}
