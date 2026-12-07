using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NightStand.Editor
{
    /// <summary>
    /// เครื่องมือเตรียมโปรเจกต์ Unity 6 URP สำหรับ Build ลง WebGL และอัปโหลดขึ้น itch.io ในคลิกเดียว
    /// เมนู: NightStand / Configure WebGL Build for itch.io
    /// </summary>
    public static class WebGLItchBuildConfigurator
    {
        private const string TemplateRelativeFolder = "Assets/WebGLTemplates/ItchResponsive";
        private const string ScenePath = "Assets/_Project/Scenes/GreyboxTestScene.unity";

        [MenuItem("NightStand/Configure WebGL Build for itch.io")]
        public static void ConfigureWebGLForItchIo()
        {
            WriteResponsiveItchTemplate();
            ConfigureWebGLPlayerSettings();
            ConfigureUrpAssetsForWebGL();
            EnsureSceneInBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                "[WebGLItchBuildConfigurator] WebGL + itch.io configuration complete!\n" +
                "- Template: PROJECT:ItchResponsive (Responsive iframe, zero-scroll keys, auto-focus)\n" +
                "- Compression: Gzip + Decompression Fallback ON (works on itch.io immediately)\n" +
                "- Threads: OFF (no SharedArrayBuffer COOP/COEP error on itch.io)\n" +
                "- Memory: Initial 64 MB, Geometric Growth up to 2048 MB, Data Caching ON\n" +
                "- URP Assets: Additional Lights = 8, Render Scale = 1.0\n" +
                "Next: File > Build Profiles > Web > Build, zip the output folder (with index.html at zip root), and upload to itch.io (Viewport >= 1280x720 + Fullscreen button)."
            );
        }

        private static void WriteResponsiveItchTemplate()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string templateDir = Path.Combine(projectRoot, TemplateRelativeFolder);
            Directory.CreateDirectory(templateDir);

            string indexPath = Path.Combine(templateDir, "index.html");
            File.WriteAllText(indexPath, BuildTemplateHtml());
        }

        private static void ConfigureWebGLPlayerSettings()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.initialMemorySize = 64;
            PlayerSettings.WebGL.maximumMemorySize = 2048;
            PlayerSettings.WebGL.template = "PROJECT:ItchResponsive";

            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = false;
        }

        private static void ConfigureUrpAssetsForWebGL()
        {
            string[] guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                UniversalRenderPipelineAsset urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (urp == null)
                {
                    continue;
                }

                bool isMobileOrWebGL = path.IndexOf("Mobile", System.StringComparison.OrdinalIgnoreCase) >= 0;
                int desiredLights = isMobileOrWebGL ? 4 : 8;
                bool dirty = false;
                if (urp.maxAdditionalLightsCount != desiredLights)
                {
                    urp.maxAdditionalLightsCount = desiredLights;
                    dirty = true;
                }

                if (isMobileOrWebGL && urp.supportsHDR)
                {
                    urp.supportsHDR = false;
                    dirty = true;
                }

                if (urp.renderScale < 0.99f)
                {
                    urp.renderScale = 1f;
                    dirty = true;
                }

                if (dirty)
                {
                    EditorUtility.SetDirty(urp);
                }
            }
        }

        private static void EnsureSceneInBuildSettings()
        {
            if (!File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), ScenePath)))
            {
                return;
            }

            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == ScenePath)
                {
                    scenes[i].enabled = true;
                    found = true;
                }
            }

            if (!found)
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        public static string BuildTemplateHtml()
        {
            return @"<!DOCTYPE html>
<html lang=""en-us"">
  <head>
    <meta charset=""utf-8"">
    <meta http-equiv=""Content-Type"" content=""text/html; charset=utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0, user-scalable=no"">
    <title>{{{ PRODUCT_NAME }}}</title>
    <style>
      * {
        box-sizing: border-box;
      }
      html, body {
        margin: 0;
        padding: 0;
        width: 100%;
        height: 100%;
        overflow: hidden;
        background: #070b12;
        color: #e6eef8;
        font-family: -apple-system, BlinkMacSystemFont, ""Segoe UI"", Roboto, Arial, sans-serif;
      }
      #unity-container {
        position: fixed;
        inset: 0;
        width: 100%;
        height: 100%;
        background: #070b12;
      }
      #unity-canvas {
        display: block;
        width: 100%;
        height: 100%;
        background: #070b12;
        outline: none;
      }
      #loading-overlay {
        position: fixed;
        inset: 0;
        display: flex;
        flex-direction: column;
        align-items: center;
        justify-content: center;
        background: radial-gradient(circle at 50% 42%, #111b2a 0%, #070b12 72%);
        z-index: 20;
        transition: opacity 0.25s ease;
      }
      .game-title {
        font-size: clamp(24px, 4vw, 42px);
        font-weight: 800;
        letter-spacing: 0.16em;
        color: #fff3da;
        margin-bottom: 6px;
      }
      .game-sub {
        font-size: 13px;
        letter-spacing: 0.22em;
        color: #ffcc48;
        margin-bottom: 26px;
        text-transform: uppercase;
      }
      .progress-track {
        width: min(420px, 78vw);
        height: 10px;
        background: rgba(255, 255, 255, 0.10);
        border: 1px solid rgba(114, 180, 232, 0.35);
        border-radius: 999px;
        overflow: hidden;
      }
      .progress-fill {
        width: 0%;
        height: 100%;
        background: linear-gradient(90deg, #3ba5e8, #ffcc48);
        transition: width 0.08s linear;
      }
      #loading-percent {
        margin-top: 12px;
        font-size: 13px;
        color: #9cb2c9;
      }
      #error-banner {
        display: none;
        margin-top: 16px;
        max-width: min(560px, 86vw);
        padding: 12px 16px;
        background: rgba(160, 32, 32, 0.88);
        border: 1px solid rgba(255, 130, 130, 0.6);
        border-radius: 6px;
        font-size: 13px;
        text-align: center;
      }
    </style>
  </head>
  <body>
    <div id=""unity-container"">
      <canvas id=""unity-canvas"" tabindex=""0""></canvas>
    </div>

    <div id=""loading-overlay"">
      <div class=""game-title"">NIGHT STAND</div>
      <div class=""game-sub"">Anomaly Checkpoint Simulation</div>
      <div class=""progress-track"">
        <div id=""progress-fill"" class=""progress-fill""></div>
      </div>
      <div id=""loading-percent"">Loading checkpoint assets... 0%</div>
      <div id=""error-banner""></div>
    </div>

    <script>
      (function () {
        var canvas = document.getElementById(""unity-canvas"");
        var overlay = document.getElementById(""loading-overlay"");
        var progressFill = document.getElementById(""progress-fill"");
        var percentText = document.getElementById(""loading-percent"");
        var errorBanner = document.getElementById(""error-banner"");

        // Keep keyboard focus inside the itch.io iframe and prevent page scrolling on Space/Arrow/Tab
        function focusCanvas() {
          if (canvas && typeof canvas.focus === ""function"") {
            canvas.focus();
          }
        }
        canvas.addEventListener(""pointerdown"", focusCanvas);
        window.addEventListener(""keydown"", function (e) {
          if ([""Space"", ""ArrowUp"", ""ArrowDown"", ""ArrowLeft"", ""ArrowRight"", ""Tab""].indexOf(e.code) !== -1) {
            e.preventDefault();
          }
        }, { passive: false });

        var buildUrl = ""Build"";
        var loaderUrl = buildUrl + ""/{{{ LOADER_FILENAME }}}"";
        var config = {
          arguments: [],
          dataUrl: buildUrl + ""/{{{ DATA_FILENAME }}}"",
          frameworkUrl: buildUrl + ""/{{{ FRAMEWORK_FILENAME }}}"",
          codeUrl: buildUrl + ""/{{{ CODE_FILENAME }}}"",
#if MEMORY_FILENAME
          memoryUrl: buildUrl + ""/{{{ MEMORY_FILENAME }}}"",
#endif
#if SYMBOLS_FILENAME
          symbolsUrl: buildUrl + ""/{{{ SYMBOLS_FILENAME }}}"",
#endif
          streamingAssetsUrl: ""StreamingAssets"",
          companyName: {{{ JSON.stringify(COMPANY_NAME) }}},
          productName: {{{ JSON.stringify(PRODUCT_NAME) }}},
          productVersion: {{{ JSON.stringify(PRODUCT_VERSION) }}},
          matchWebGLToCanvasSize: true,
          // 0.75 scale slashes fullscreen fill-rate by 44% while keeping matchWebGLToCanvasSize: true for exact UI/mouse raycasts
          devicePixelRatio: 0.75
        };

        var script = document.createElement(""script"");
        script.src = loaderUrl;
        script.onload = function () {
          createUnityInstance(canvas, config, function (progress) {
            var pct = Math.round(progress * 100);
            progressFill.style.width = pct + ""%"";
            percentText.textContent = ""Loading checkpoint assets... "" + pct + ""%"";
          }).then(function () {
            overlay.style.opacity = ""0"";
            setTimeout(function () {
              overlay.style.display = ""none"";
            }, 260);
            focusCanvas();
          }).catch(function (message) {
            errorBanner.style.display = ""block"";
            errorBanner.textContent = ""WebGL startup failed: "" + message;
          });
        };
        script.onerror = function () {
          errorBanner.style.display = ""block"";
          errorBanner.textContent = ""Failed to load Unity WebGL loader script."";
        };
        document.body.appendChild(script);
      })();
    </script>
  </body>
</html>
";
        }
    }
}
