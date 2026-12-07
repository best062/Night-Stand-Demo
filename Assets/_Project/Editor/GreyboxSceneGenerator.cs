using System.Collections.Generic;
using System.IO;
using NightStand.Core;
using NightStand.Data;
using NightStand.Dialogue;
using NightStand.Equipment;
using NightStand.Items;
using NightStand.Player;
using NightStand.UI;
using NightStand.Vehicle;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightStand.Editor
{
    /// <summary>
    /// ตัวสร้างฉากทดสอบ Greybox (Unity 6 URP) สำหรับ Night Stand
    /// เมนู: NightStand / Generate Greybox Test Scene
    /// </summary>
    public static class GreyboxSceneGenerator
    {
        private const string PrefabsFolder = "Assets/_Project/Prefabs";
        private const string MaterialsFolder = "Assets/_Project/Materials/Greybox";
        private const string ScriptableObjectsFolder = "Assets/_Project/ScriptableObjects/Greybox";
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const float StreetLampBrightnessMultiplier = 5.2f;

        private static Material matAsphalt;
        private static Material matGround;
        private static Material matRoadLine;
        private static Material matBoothWall;
        private static Material matGlass;
        private static Material matDesk;
        private static Material matMetal;
        private static Material matGreen;
        private static Material matRed;
        private static Material matWhite;
        private static Material matBlack;
        private static Material matNPC;
        private static Material matWaypoint;
        private static Material matPaper;
        private static Material matCurb;
        private static Material matTreeTrunk;
        private static Material matTreeFoliage;
        private static Material matConeOrange;
        private static Material matWarmLampGlow;
        private static Material matCoolSignGlow;
        private static Material matHeadlightGlow;
        private static Material matRedGlow;
        private static Material matChrome;
        private static Material matHouseWall;
        private static Material matHouseRoof;
        private static Material matFabricChair;
        private static Material matParticleSoftGlow;
        private static Material matRollingFogCloud;
        private static Material matVolumetricCool;
        private static Material matVolumetricWarm;
        private static Material matVolumetricRed;
        private static Mesh meshVolumetricCone;

        [MenuItem("NightStand/Generate Greybox Test Scene")]
        public static void GenerateGreyboxTestScene()
        {
            EnsureFolders();
            GreyboxTextureSynthesizer.GeneratedTexturePack texPack = GreyboxTextureSynthesizer.GenerateAllTextures();
            CreateGreyboxMaterials(texPack);
            GreyboxAudioSynthesizer.GeneratedAudioPack audioPack = GreyboxAudioSynthesizer.GenerateAllAudioAssets();

            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureUrpAdditionalLightLimit();
            ConfigureNightLighting();
            CreatePostProcessingVolume();

            // 1. Environment & Road
            Transform envRoot = new GameObject("--- ENVIRONMENT ---").transform;
            CreateEnvironment(
                envRoot,
                out Transform spawnPoint,
                out Transform queueWaitPoint,
                out Transform gateStopPoint,
                out Transform exitPoint,
                out Transform returnPoint,
                out Transform reverseStopPoint,
                out Transform[] turnaroundLoopPoints
            );

            // 2. Data Assets (ScriptableObjects)
            CreateSampleDataAssets(
                audioPack,
                out DocumentDataSO residentListDoc,
                out QuestDataSO mainQuest,
                out List<QuestDataSO> sideQuests,
                out List<VehicleDataSO> sampleVehicles,
                out ItemDataSO flashlightItemData,
                out ItemDataSO keyItemData,
                out ItemDataSO eliminatorItemData
            );

            // 3. Greybox Vehicle Prefab & Desk Item Prefabs
            GameObject vehiclePrefab = CreateGreyboxVehiclePrefab(audioPack);
            GameObject docPrefab = CreateDocumentPrefab("GreyboxDocument", residentListDoc, false);
            GameObject passPrefab = CreateDocumentPrefab("GreyboxVehiclePass", null, true);
            GameObject sideQuestDocPrefab = CreateDocumentPrefab("GreyboxSideQuestDoc", null, false);
            GameObject eliminatorPickupPrefab = CreateEliminatorPickupPrefab();

            // 4. Managers
            Transform managersRoot = new GameObject("--- MANAGERS ---").transform;
            CreateManagers(
                managersRoot,
                audioPack,
                vehiclePrefab,
                spawnPoint,
                queueWaitPoint,
                gateStopPoint,
                sampleVehicles,
                out GameManager gameManager,
                out TimeWaveManager timeWaveManager,
                out VehicleSpawner vehicleSpawner,
                out AIPartnerManager aiPartnerManager,
                out JumpscareManager jumpscareManager,
                out EndingManager endingManager,
                out ResidentDatabase residentDatabase,
                out GameSettingsManager settingsManager
            );

            // 5. Security Booth, Desk, Terminal Box, Trash Bin, Locker, Gate & Buttons
            Transform boothRoot = new GameObject("--- SECURITY BOOTH & GATE ---").transform;
            CreateSecurityBoothAndGate(
                boothRoot,
                audioPack,
                vehicleSpawner,
                timeWaveManager,
                aiPartnerManager,
                exitPoint,
                returnPoint,
                reverseStopPoint,
                turnaroundLoopPoints,
                residentListDoc,
                docPrefab,
                passPrefab,
                sideQuestDocPrefab,
                eliminatorPickupPrefab,
                sideQuests[0],
                out DeskItemSpawner deskSpawner
            );

            // 6. Player & Right-Hand Equipment & Dual Inspector (G / F)
            CreatePlayer(
                audioPack,
                flashlightItemData,
                keyItemData,
                eliminatorItemData,
                out FirstPersonController playerController,
                out EquipmentManager equipmentManager,
                out ItemInspectorController itemInspector
            );

            // 7. Wire Remaining Manager References
            WireManagerReferences(
                timeWaveManager,
                aiPartnerManager,
                deskSpawner,
                equipmentManager,
                vehicleSpawner,
                residentDatabase,
                settingsManager,
                playerController,
                residentListDoc,
                mainQuest,
                sideQuests
            );

            // 8. UI Canvas (HUD, DocumentViewer, DialogueUI, SettingsMenu, AdminPanel, ScreenFader, EndingUI)
            CreateUICanvas(
                audioPack,
                settingsManager,
                playerController,
                equipmentManager,
                itemInspector,
                timeWaveManager,
                aiPartnerManager,
                gameManager,
                endingManager,
                jumpscareManager,
                vehicleSpawner
            );

            string scenePath = $"{ScenesFolder}/GreyboxTestScene.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[GreyboxSceneGenerator] Generated Greybox Test Scene at {scenePath}. Press Play to test!");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                PrefabsFolder,
                MaterialsFolder,
                ScriptableObjectsFolder,
                ScenesFolder,
                GreyboxAudioSynthesizer.AudioOutputFolder,
                GreyboxTextureSynthesizer.TextureOutputFolder
            };
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    string[] parts = folder.Split('/');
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
            }
        }

        private static void CreateGreyboxMaterials(GreyboxTextureSynthesizer.GeneratedTexturePack texPack)
        {
            matAsphalt = GetOrCreatePbrMaterial(
                "M_Asphalt",
                new Color(0.72f, 0.74f, 0.78f),
                texPack.asphaltAlbedoSmooth,
                texPack.asphaltNormal,
                new Vector2(2.2f, 2.4f),
                metallic: 0.0f,
                smoothness: 0.5f,
                bumpScale: 0.8f
            );
            matGround = GetOrCreatePbrMaterial(
                "M_NightGround",
                new Color(0.75f, 0.82f, 0.75f),
                texPack.grassAlbedoSmooth,
                texPack.grassNormal,
                new Vector2(5.5f, 5.5f),
                metallic: 0.0f,
                smoothness: 0.25f,
                bumpScale: 1.1f
            );
            matRoadLine = GetOrCreateLitMaterial("M_RoadLine", new Color(0.92f, 0.78f, 0.22f));
            matBoothWall = GetOrCreatePbrMaterial(
                "M_BoothWall",
                new Color(0.46f, 0.49f, 0.54f),
                texPack.concreteAlbedoSmooth,
                texPack.concreteNormal,
                new Vector2(2f, 2f),
                metallic: 0.04f,
                smoothness: 0.3f,
                bumpScale: 0.75f
            );
            matGlass = GetOrCreateTransparentMaterial("M_URPGlass", new Color(0.58f, 0.82f, 0.95f, 0.28f));
            matDesk = GetOrCreatePbrMaterial(
                "M_DeskWood",
                new Color(0.92f, 0.88f, 0.84f),
                texPack.woodAlbedoSmooth,
                texPack.woodNormal,
                new Vector2(2f, 2f),
                metallic: 0.02f,
                smoothness: 0.62f,
                bumpScale: 0.65f
            );
            matMetal = GetOrCreatePbrMaterial(
                "M_DarkMetal",
                new Color(0.36f, 0.39f, 0.44f),
                texPack.metalAlbedoSmooth,
                texPack.metalNormal,
                new Vector2(2f, 2f),
                metallic: 0.72f,
                smoothness: 0.65f,
                bumpScale: 0.55f
            );
            matChrome = GetOrCreatePbrMaterial(
                "M_BrushedChrome",
                new Color(0.82f, 0.85f, 0.90f),
                texPack.metalAlbedoSmooth,
                texPack.metalNormal,
                new Vector2(1f, 1f),
                metallic: 0.88f,
                smoothness: 0.82f,
                bumpScale: 0.3f
            );
            matGreen = GetOrCreateEmissiveMaterial("M_ButtonGreen", new Color(0.15f, 0.85f, 0.32f), 1.4f);
            matRed = GetOrCreateLitMaterial("M_ButtonRed", new Color(0.85f, 0.15f, 0.15f));
            matWhite = GetOrCreateLitMaterial("M_White", new Color(0.92f, 0.92f, 0.94f));
            matBlack = GetOrCreateLitMaterial("M_Black", new Color(0.07f, 0.07f, 0.085f));
            matNPC = GetOrCreateLitMaterial("M_NPC", new Color(0.76f, 0.64f, 0.54f));
            matWaypoint = GetOrCreateEmissiveMaterial("M_WaypointMarker", new Color(1f, 0.85f, 0.12f), 2.9f);
            matPaper = GetOrCreatePbrMaterial("M_Paper", new Color(0.80f, 0.77f, 0.70f), null, null, Vector2.one, metallic: 0f, smoothness: 0.08f, bumpScale: 0f);
            matCurb = GetOrCreatePbrMaterial(
                "M_ConcreteCurb",
                new Color(0.58f, 0.60f, 0.64f),
                texPack.concreteAlbedoSmooth,
                texPack.concreteNormal,
                new Vector2(1f, 12f),
                metallic: 0.02f,
                smoothness: 0.32f,
                bumpScale: 0.85f
            );
            matTreeTrunk = GetOrCreatePbrMaterial(
                "M_TreeTrunk",
                new Color(0.32f, 0.22f, 0.15f),
                texPack.woodAlbedoSmooth,
                texPack.woodNormal,
                new Vector2(1f, 3f),
                metallic: 0f,
                smoothness: 0.15f,
                bumpScale: 1.2f
            );
            matTreeFoliage = GetOrCreateLitMaterial("M_NightFoliage", new Color(0.05f, 0.15f, 0.09f));
            matConeOrange = GetOrCreateLitMaterial("M_TrafficCone", new Color(0.95f, 0.38f, 0.06f));
            matHouseWall = GetOrCreatePbrMaterial(
                "M_VillageHouseWall",
                new Color(0.28f, 0.30f, 0.35f),
                texPack.concreteAlbedoSmooth,
                texPack.concreteNormal,
                new Vector2(2f, 2f),
                metallic: 0f,
                smoothness: 0.22f,
                bumpScale: 0.6f
            );
            matHouseRoof = GetOrCreateLitMaterial("M_VillageHouseRoof", new Color(0.14f, 0.11f, 0.12f));
            matFabricChair = GetOrCreateLitMaterial("M_FabricChair", new Color(0.14f, 0.16f, 0.20f));
            matWarmLampGlow = GetOrCreateEmissiveMaterial("M_WarmLampGlow", new Color(1f, 0.85f, 0.60f), 2.4f);
            matCoolSignGlow = GetOrCreateEmissiveMaterial("M_CoolSignGlow", new Color(0.45f, 0.88f, 1f), 2.2f);
            matHeadlightGlow = GetOrCreateEmissiveMaterial("M_HeadlightGlow", new Color(0.95f, 0.96f, 1f), 2.8f);
            matRedGlow = GetOrCreateEmissiveMaterial("M_RedGlow", new Color(1f, 0.14f, 0.12f), 2.8f);
            matParticleSoftGlow = GetOrCreateParticleMaterial("M_SoftParticleGlow", texPack.softGlowParticle);
            matRollingFogCloud = GetOrCreateAlphaFogMaterial("M_RollingFogCloud", texPack.fogCloudPuff, new Color(0.72f, 0.83f, 0.94f, 0.72f));

            matVolumetricCool = GetOrCreateVolumetricBeamMaterial("M_VolumetricBeam_Cool", texPack.volumetricBeam, new Color(0.82f, 0.92f, 1.0f, 0.13f));
            matVolumetricWarm = GetOrCreateVolumetricBeamMaterial("M_VolumetricBeam_Warm", texPack.volumetricBeam, new Color(0.96f, 0.88f, 0.72f, 0.085f));
            matVolumetricRed = GetOrCreateVolumetricBeamMaterial("M_VolumetricBeam_Red", texPack.volumetricBeam, new Color(1.0f, 0.16f, 0.12f, 0.18f));
            meshVolumetricCone = GetOrCreateVolumetricConeMeshAsset();
        }

        private static Material GetOrCreatePbrMaterial(
            string name,
            Color tint,
            Texture2D albedoSmooth,
            Texture2D normalMap,
            Vector2 tiling,
            float metallic,
            float smoothness,
            float bumpScale)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (albedoSmooth != null)
            {
                mat.mainTexture = albedoSmooth;
                mat.mainTextureScale = tiling;
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", albedoSmooth);
                    mat.SetTextureScale("_BaseMap", tiling);
                }
            }

            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_SmoothnessTextureChannel")) mat.SetFloat("_SmoothnessTextureChannel", 1f); // Albedo Alpha

            if (normalMap != null && mat.HasProperty("_BumpMap"))
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetTextureScale("_BumpMap", tiling);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
            }

            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateParticleMaterial(string name, Texture2D particleTex)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            Color col = new Color(1f, 0.92f, 0.78f, 0.55f);
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (particleTex != null)
            {
                mat.mainTexture = particleTex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", particleTex);
            }

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);     // Additive
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateAlphaFogMaterial(string name, Texture2D fogTex, Color tint)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (fogTex != null)
            {
                mat.mainTexture = fogTex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", fogTex);
            }

            // Alpha-Blended (SrcAlpha / OneMinusSrcAlpha) เพื่อให้กลุ่มควันหมอกเห็นตัวตนทึบนวลแม้ทับพื้นดำมืด
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);     // Alpha
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);       // Two-sided
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", (int)CullMode.Off);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent + 2;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateVolumetricBeamMaterial(string name, Texture2D beamTex, Color tint)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (beamTex != null)
            {
                mat.mainTexture = beamTex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", beamTex);
            }

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);     // Additive
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);       // Two-sided soft haze
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", (int)CullMode.Off);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent + 5;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// สร้าง Mesh กรวยลำแสงซ้อน 3 ชั้น (Inner Hotspot + Mid Haze + Outer Spill = 96 สามเหลี่ยม)
        /// ให้ขอบแสงด้านข้างนุ่มเนียนจากทุกมุมมอง 360° แบบไม่ต้องพึ่ง Volumetric Shader กินสเปก
        /// </summary>
        private static Mesh GetOrCreateVolumetricConeMeshAsset()
        {
            string meshPath = $"{PrefabsFolder}/Mesh_VolumetricCone.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
            {
                return existing;
            }

            const int segs = 16;
            float[] shellRadii = { 0.36f, 0.68f, 1.00f };
            float[] shellAlphas = { 0.48f, 0.25f, 0.10f };

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<Color> cols = new List<Color>();
            List<int> tris = new List<int>();

            for (int s = 0; s < shellRadii.Length; s++)
            {
                float rNear = 0.045f * shellRadii[s];
                float rFar = 0.50f * shellRadii[s];
                Color cNear = new Color(1f, 1f, 1f, shellAlphas[s]);
                Color cFar = new Color(1f, 1f, 1f, shellAlphas[s] * 0.65f);

                int baseIdx = verts.Count;
                for (int i = 0; i <= segs; i++)
                {
                    float u = i / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    float cos = Mathf.Cos(ang);
                    float sin = Mathf.Sin(ang);

                    verts.Add(new Vector3(cos * rNear, sin * rNear, 0f));
                    uvs.Add(new Vector2(u, 0f));
                    cols.Add(cNear);

                    verts.Add(new Vector3(cos * rFar, sin * rFar, 1f));
                    uvs.Add(new Vector2(u, 1f));
                    cols.Add(cFar);
                }

                for (int i = 0; i < segs; i++)
                {
                    int i0 = baseIdx + i * 2;
                    int i1 = i0 + 1;
                    int i2 = i0 + 2;
                    int i3 = i0 + 3;

                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i2); tris.Add(i1); tris.Add(i3);
                }
            }

            Mesh mesh = new Mesh { name = "Mesh_VolumetricCone" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        private static GameObject CreateVolumetricBeamChild(
            string name,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 coneScale,
            Material beamMat)
        {
            GameObject beam = new GameObject(name);
            beam.transform.SetParent(parent, false);
            beam.transform.localPosition = localPos;
            beam.transform.localRotation = localRot;
            beam.transform.localScale = coneScale;

            MeshFilter mf = beam.AddComponent<MeshFilter>();
            mf.sharedMesh = meshVolumetricCone;

            MeshRenderer mr = beam.AddComponent<MeshRenderer>();
            mr.sharedMaterial = beamMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return beam;
        }

        private static void ConfigureUrpAdditionalLightLimit()
        {
            // ตั้งจำนวนไฟเสริมต่อวัตถุ: PC = 8 ดวง, Mobile/WebGL = 4 ดวง (ลดภาระ Fragment Shader บน WebGL)
            string[] urpGuids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            for (int i = 0; i < urpGuids.Length; i++)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(urpGuids[i]);
                UniversalRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
                if (asset == null)
                {
                    continue;
                }

                bool isMobileOrWebGL = assetPath.IndexOf("Mobile", System.StringComparison.OrdinalIgnoreCase) >= 0;
                int desiredLights = isMobileOrWebGL ? 4 : 8;
                if (asset.maxAdditionalLightsCount != desiredLights)
                {
                    asset.maxAdditionalLightsCount = desiredLights;
                    EditorUtility.SetDirty(asset);
                }
            }
        }

        private static void CreatePostProcessingVolume()
        {
            string profilePath = $"{ScriptableObjectsFolder}/NightStand_PostProcessProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.active = true;
            bloom.threshold.Override(1.02f);
            bloom.intensity.Override(0.95f);
            bloom.scatter.Override(0.66f);
            bloom.downscale.Override(BloomDownscaleMode.Quarter);

            if (!profile.TryGet(out Tonemapping tonemapping))
            {
                tonemapping = profile.Add<Tonemapping>(true);
            }
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet(out ColorAdjustments colorAdj))
            {
                colorAdj = profile.Add<ColorAdjustments>(true);
            }
            colorAdj.active = true;
            colorAdj.contrast.Override(18f);
            colorAdj.saturation.Override(-12f);
            colorAdj.colorFilter.Override(new Color(0.92f, 0.96f, 1f));

            // Cinematic Detective Split-Toning (Cold Slate-Teal Shadows + Pale Warm-Ivory Highlights)
            if (!profile.TryGet(out SplitToning splitToning))
            {
                splitToning = profile.Add<SplitToning>(true);
            }
            splitToning.active = true;
            splitToning.shadows.Override(new Color(0.32f, 0.47f, 0.56f));
            splitToning.highlights.Override(new Color(0.55f, 0.51f, 0.44f));
            splitToning.balance.Override(-18f);

            if (!profile.TryGet(out Vignette vignette))
            {
                vignette = profile.Add<Vignette>(true);
            }
            vignette.active = true;
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.46f);

            // ปิด FilmGrain และ ChromaticAberration เริ่มต้นเพื่อประหยัด Pixel Shader Bandwidth ตอนหันกล้องเร็วๆ บนจอ Fullscreen
            if (profile.TryGet(out FilmGrain grain))
            {
                grain.active = false;
            }
            if (profile.TryGet(out ChromaticAberration chroma))
            {
                chroma.active = false;
            }

            EditorUtility.SetDirty(profile);

            GameObject volObj = new GameObject("PostProcess_GlobalVolume");
            Volume volume = volObj.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        private static Material GetOrCreateLitMaterial(string name, Color color)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                if (!mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                }
                return mat;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            mat.enableInstancing = true;

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material GetOrCreateEmissiveMaterial(string name, Color color, float emissionIntensity)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * emissionIntensity);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateTransparentMaterial(string name, Color color)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                if (!mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                }
                return mat;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            mat.color = color;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.enableInstancing = true;

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Light ConfigureNightLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.095f, 0.130f, 0.170f);
            RenderSettings.ambientEquatorColor = new Color(0.105f, 0.145f, 0.188f);
            RenderSettings.ambientGroundColor = new Color(0.025f, 0.035f, 0.046f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.115f, 0.160f, 0.208f);
            RenderSettings.fogDensity = 0.028f;

            Shader procShader = Shader.Find("Skybox/Procedural");
            if (procShader != null)
            {
                string skyPath = $"{MaterialsFolder}/M_NightProceduralSkybox.mat";
                Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (skyMat == null)
                {
                    skyMat = new Material(procShader);
                    AssetDatabase.CreateAsset(skyMat, skyPath);
                }
                skyMat.SetColor("_SkyTint", new Color(0.14f, 0.195f, 0.255f));
                skyMat.SetColor("_GroundColor", new Color(0.110f, 0.154f, 0.200f));
                skyMat.SetFloat("_Exposure", 0.34f);
                skyMat.SetFloat("_AtmosphereThickness", 1.12f);
                skyMat.SetFloat("_SunSize", 0.0f);
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }

            GameObject moonObj = new GameObject("Moonlight_Directional");
            Light moon = moonObj.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.58f, 0.74f, 0.88f);
            moon.intensity = 0.16f;
            moon.shadows = LightShadows.None;
            moonObj.transform.rotation = Quaternion.Euler(28f, -35f, 0f);
            RenderSettings.sun = moon;
            return moon;
        }

        private static void CreateEnvironment(
            Transform parent,
            out Transform spawnPoint,
            out Transform queueWaitPoint,
            out Transform gateStopPoint,
            out Transform exitPoint,
            out Transform returnPoint,
            out Transform reverseStopPoint,
            out Transform[] turnaroundLoopPoints)
        {
            // Ground (expanded to Z = -80..+60 in 20m tiles for URP per-object lighting & distant village houses)
            for (int gx = -1; gx <= 2; gx++)
            {
                for (int gz = -3; gz <= 3; gz++)
                {
                    GameObject groundTile = GameObject.CreatePrimitive(PrimitiveType.Plane);
                    groundTile.name = $"NightGround_{gx}_{gz}";
                    groundTile.transform.SetParent(parent);
                    groundTile.transform.position = new Vector3(gx * 20f - 10f, -0.02f, gz * 20f - 10f);
                    groundTile.transform.localScale = new Vector3(2f, 1f, 2f);
                    groundTile.GetComponent<Renderer>().sharedMaterial = matGround;
                    GameObjectUtility.SetStaticEditorFlags(groundTile, StaticEditorFlags.BatchingStatic);
                }
            }

            // Extended Main Asphalt Road (15 segments x 7m = 105m total, Z = -70 to +35 for long reverse & approach)
            Transform roadRoot = new GameObject("MainRoad_Asphalt").transform;
            roadRoot.SetParent(parent);
            for (int i = 0; i < 15; i++)
            {
                float segZ = -66.5f + i * 7f;
                CreateBox($"RoadSegment_{i:00}", roadRoot, new Vector3(0f, -0.05f, segZ), new Vector3(6.5f, 0.1f, 7f), matAsphalt);
            }

            // Road Center Dashed Lines & Gate White Stop Line
            for (int z = -64; z <= 28; z += 4)
            {
                CreateBox($"RoadLine_{z}", roadRoot, new Vector3(0f, 0.006f, z), new Vector3(0.2f, 0.02f, 1.75f), matRoadLine, withCollider: false);
            }
            CreateBox("Road_StopLine", parent, new Vector3(0f, 0.008f, 1.05f), new Vector3(5.8f, 0.02f, 0.28f), matWhite, withCollider: false);

            // Concrete Road Curbs / Sidewalks (extended southward; right curb split cleanly around U-Turn Bay Z = -32.5 to -10.5)
            Transform curbsRoot = new GameObject("RoadCurbs_And_Props").transform;
            curbsRoot.SetParent(parent);
            CreateBox("Curb_Left_Main", curbsRoot, new Vector3(-3.48f, 0.06f, -17f), new Vector3(0.45f, 0.14f, 102f), matCurb, withCollider: false);
            CreateBox("Curb_Right_South", curbsRoot, new Vector3(3.48f, 0.06f, -50.25f), new Vector3(0.45f, 0.14f, 35.5f), matCurb, withCollider: false);
            CreateBox("Curb_Right_North", curbsRoot, new Vector3(3.48f, 0.06f, 11.75f), new Vector3(0.45f, 0.14f, 44.5f), matCurb, withCollider: false);
            CreateBox("Booth_ConcretePad", curbsRoot, new Vector3(-4.8f, 0.01f, -0.2f), new Vector3(4.6f, 0.05f, 6.2f), matCurb, withCollider: false);

            // Spacious 22m U-Turn Turnaround Bay (Right side +X, Z = -32.5 to -10.5, split into 3 lit segments)
            CreateBox("TurnaroundLane_North", parent, new Vector3(7.0f, -0.04f, -14.17f), new Vector3(7.8f, 0.1f, 7.34f), matAsphalt);
            CreateBox("TurnaroundLane_Mid", parent, new Vector3(7.0f, -0.04f, -21.5f), new Vector3(7.8f, 0.1f, 7.34f), matAsphalt);
            CreateBox("TurnaroundLane_South", parent, new Vector3(7.0f, -0.04f, -28.83f), new Vector3(7.8f, 0.1f, 7.34f), matAsphalt);
            CreateBox("Turnaround_CenterIslandMark", curbsRoot, new Vector3(5.3f, 0.012f, -21.0f), new Vector3(1.1f, 0.02f, 6.8f), matRoadLine, withCollider: false);
            CreateBox("Turnaround_OuterCurb", curbsRoot, new Vector3(11.05f, 0.06f, -21.5f), new Vector3(0.42f, 0.14f, 22.4f), matCurb, withCollider: false);
            CreateBox("Turnaround_NorthCurb", curbsRoot, new Vector3(7.15f, 0.06f, -10.45f), new Vector3(7.9f, 0.14f, 0.38f), matCurb, withCollider: false);
            CreateBox("Turnaround_SouthCurb", curbsRoot, new Vector3(7.15f, 0.06f, -32.55f), new Vector3(7.9f, 0.14f, 0.38f), matCurb, withCollider: false);

            // Waypoint Transforms for VehicleSpawner & GateController (Long 12m Reverse + Wide U-Turn Loop + 64m Highway Exit)
            spawnPoint = CreateMarkerTransform("Vehicle_SpawnPoint", parent, new Vector3(0f, 0f, -58f));
            queueWaitPoint = CreateMarkerTransform("Vehicle_QueueWaitPoint", parent, new Vector3(0f, 0f, -24.0f));
            gateStopPoint = CreateMarkerTransform("Vehicle_GateStopPoint", parent, new Vector3(0f, 0f, -1.5f));
            exitPoint = CreateMarkerTransform("Vehicle_VillageExitPoint", parent, new Vector3(0f, 0f, 26f));

            Transform turnaroundPathGroup = new GameObject("Vehicle_TurnaroundPath").transform;
            turnaroundPathGroup.SetParent(parent);
            reverseStopPoint = CreateMarkerTransform("Turnaround_0_ReverseStop", turnaroundPathGroup, new Vector3(0f, 0f, -13.5f));
            Transform loop1 = CreateMarkerTransform("Turnaround_1_EnterBay", turnaroundPathGroup, new Vector3(3.6f, 0f, -11.8f));
            Transform loop2 = CreateMarkerTransform("Turnaround_2_OuterNorth", turnaroundPathGroup, new Vector3(7.8f, 0f, -14.0f));
            Transform loop3 = CreateMarkerTransform("Turnaround_3_OuterMid", turnaroundPathGroup, new Vector3(9.1f, 0f, -20.5f));
            Transform loop4 = CreateMarkerTransform("Turnaround_4_OuterSouth", turnaroundPathGroup, new Vector3(7.2f, 0f, -27.2f));
            Transform loop5 = CreateMarkerTransform("Turnaround_5_MergeRoad", turnaroundPathGroup, new Vector3(1.7f, 0f, -33.8f));
            returnPoint = CreateMarkerTransform("Vehicle_TurnaroundReturnPoint", turnaroundPathGroup, new Vector3(1.7f, 0f, -64.0f));
            turnaroundLoopPoints = new[] { loop1, loop2, loop3, loop4, loop5, returnPoint };

            // Grand Village Entrance Arch, Lanterns & Perimeter Iron Fence (Z = 18)
            Transform villageArch = new GameObject("VillageEntrance_ArchAndFence").transform;
            villageArch.SetParent(parent);

            CreateBox("VillageGate_PlinthL", villageArch, new Vector3(-4f, 0.35f, 18f), new Vector3(1.55f, 0.7f, 1.55f), matCurb);
            CreateBox("VillageGate_PlinthR", villageArch, new Vector3(4f, 0.35f, 18f), new Vector3(1.55f, 0.7f, 1.55f), matCurb);
            CreateBox("VillageGate_PillarL", villageArch, new Vector3(-4f, 2.75f, 18f), new Vector3(1.2f, 4.8f, 1.2f), matBoothWall);
            CreateBox("VillageGate_PillarR", villageArch, new Vector3(4f, 2.75f, 18f), new Vector3(1.2f, 4.8f, 1.2f), matBoothWall);
            CreateBox("VillageGate_CapL", villageArch, new Vector3(-4f, 5.25f, 18f), new Vector3(1.45f, 0.25f, 1.45f), matCurb);
            CreateBox("VillageGate_CapR", villageArch, new Vector3(4f, 5.25f, 18f), new Vector3(1.45f, 0.25f, 1.45f), matCurb);
            CreateBox("VillageGate_SignBeam", villageArch, new Vector3(0f, 4.85f, 18f), new Vector3(9.6f, 0.95f, 0.85f), matMetal);
            CreateBox("VillageGate_SignTrim", villageArch, new Vector3(0f, 5.38f, 18f), new Vector3(10.0f, 0.14f, 1.0f), matCurb);

            // Glowing 3D Village Arch Sign Text (facing -Z toward booth & incoming road)
            CreateWorldSignText(
                "VillageArch_TitleText",
                villageArch,
                "NIGHT STAND VILLAGE",
                new Vector3(0f, 4.85f, 17.54f),
                Quaternion.identity,
                4.2f,
                new Color(1f, 0.9f, 0.62f),
                new Vector2(8.6f, 0.85f)
            );

            // Warm Gate Pillar Lanterns
            CreateWallLantern("GateLantern_Left", villageArch, new Vector3(-4f, 3.1f, 17.32f), 5.6f, 10.5f);
            CreateWallLantern("GateLantern_Right", villageArch, new Vector3(4f, 3.1f, 17.32f), 5.6f, 10.5f);

            // Perimeter Low Concrete Walls & Iron Fence Bars extending Left and Right
            CreatePerimeterFenceSection("PerimeterFence_Left", villageArch, -16.5f, 18f, 23.5f);
            CreatePerimeterFenceSection("PerimeterFence_Right", villageArch, 16.5f, 18f, 23.5f);

            // Detailed Street Lamps Along the Road & Inspection Zone
            Transform lampsRoot = new GameObject("StreetLamps_Group").transform;
            lampsRoot.SetParent(parent);

            // Left side lamps (overhanging +X toward extended road)
            CreateDetailedStreetLamp("StreetLamp_Highway_L2", lampsRoot, new Vector3(-3.95f, 0f, -54.0f), overhangDirX: 1f, spotIntensity: 9.0f, spotRange: 14.0f, castShadows: false, enableHorrorFlicker: true, flickerSeed: 63.2f);
            CreateDetailedStreetLamp("StreetLamp_Highway_L1", lampsRoot, new Vector3(-3.95f, 0f, -36.0f), overhangDirX: 1f, spotIntensity: 9.5f, spotRange: 14.0f, castShadows: false, enableHorrorFlicker: false, flickerSeed: 0f);
            CreateDetailedStreetLamp("StreetLamp_Approach_L", lampsRoot, new Vector3(-3.95f, 0f, -21.0f), overhangDirX: 1f, spotIntensity: 10.0f, spotRange: 14.0f, castShadows: false, enableHorrorFlicker: true, flickerSeed: 11.3f);
            CreateDetailedStreetLamp("StreetLamp_Queue_L", lampsRoot, new Vector3(-3.95f, 0f, -9.5f), overhangDirX: 1f, spotIntensity: 11.0f, spotRange: 14.0f, castShadows: false, enableHorrorFlicker: false, flickerSeed: 0f);
            CreateDetailedStreetLamp("StreetLamp_VillageRoad_L", lampsRoot, new Vector3(-3.95f, 0f, 8.5f), overhangDirX: 1f, spotIntensity: 10.0f, spotRange: 14.0f, castShadows: false, enableHorrorFlicker: false, flickerSeed: 0f);
            CreateDetailedStreetLamp("StreetLamp_InsideVillage_L", lampsRoot, new Vector3(-3.95f, 0f, 25.0f), overhangDirX: 1f, spotIntensity: 8.5f, spotRange: 13.5f, castShadows: false, enableHorrorFlicker: true, flickerSeed: 47.1f);

            // Right side lamps (overhanging -X toward road & shifted U-turn bay)
            CreateDetailedStreetLamp("StreetLamp_Highway_R1", lampsRoot, new Vector3(3.95f, 0f, -45.0f), overhangDirX: -1f, spotIntensity: 9.5f, spotRange: 14.0f, castShadows: false, enableHorrorFlicker: false, flickerSeed: 0f);
            CreateDetailedStreetLamp("StreetLamp_Turnaround_R", lampsRoot, new Vector3(11.55f, 0f, -21.5f), overhangDirX: -1f, spotIntensity: 10.5f, spotRange: 15.0f, castShadows: false, enableHorrorFlicker: true, flickerSeed: 29.4f);
            CreateDetailedStreetLamp("StreetLamp_Inspection_R", lampsRoot, new Vector3(3.95f, 0f, 0.4f), overhangDirX: -1f, spotIntensity: 14.0f, spotRange: 15.0f, castShadows: true, enableHorrorFlicker: false, flickerSeed: 0f);
            CreateDetailedStreetLamp("StreetLamp_VillageGate_R", lampsRoot, new Vector3(3.95f, 0f, 14.0f), overhangDirX: -1f, spotIntensity: 10.0f, spotRange: 14.0f, castShadows: false, enableHorrorFlicker: false, flickerSeed: 0f);
            CreateDetailedStreetLamp("StreetLamp_InsideVillage_R", lampsRoot, new Vector3(3.95f, 0f, 32.0f), overhangDirX: -1f, spotIntensity: 8.5f, spotRange: 13.5f, castShadows: false, enableHorrorFlicker: false, flickerSeed: 0f);

            // Safety Bollards & Reflective Traffic Cones
            CreateSafetyBollard("Bollard_BoothCorner", curbsRoot, new Vector3(-2.95f, 0f, -2.45f));
            CreateSafetyBollard("Bollard_GateLeft", curbsRoot, new Vector3(-2.7f, 0f, 1.15f));
            CreateSafetyBollard("Bollard_GateRight", curbsRoot, new Vector3(3.55f, 0f, 1.8f));

            CreateTrafficCone("Cone_Turnaround_1", curbsRoot, new Vector3(10.65f, 0f, -14.0f));
            CreateTrafficCone("Cone_Turnaround_2", curbsRoot, new Vector3(10.65f, 0f, -21.5f));
            CreateTrafficCone("Cone_Turnaround_3", curbsRoot, new Vector3(10.65f, 0f, -29.0f));
            CreateTrafficCone("Cone_Approach_L", curbsRoot, new Vector3(-3.45f, 0f, -18.5f));

            // Distant Background Village Houses & Warm Lit Windows beyond the Village Arch (Z = 25..46)
            Transform villageHousesRoot = new GameObject("VillageInterior_Houses").transform;
            villageHousesRoot.SetParent(parent);
            (string name, Vector3 pos, float yaw, bool litUpper)[] houseSpecs =
            {
                ("VillageHouse_L1", new Vector3(-11.5f, 0f, 25.5f), 18f, true),
                ("VillageHouse_L2", new Vector3(-13.0f, 0f, 35.5f), 10f, false),
                ("VillageHouse_L3", new Vector3(-10.8f, 0f, 45.0f), 22f, true),
                ("VillageHouse_R1", new Vector3(11.5f, 0f, 26.0f), -18f, true),
                ("VillageHouse_R2", new Vector3(13.2f, 0f, 36.0f), -10f, true),
                ("VillageHouse_R3", new Vector3(11.0f, 0f, 45.5f), -22f, false)
            };
            for (int h = 0; h < houseSpecs.Length; h++)
            {
                CreateVillageHouse(houseSpecs[h].name, villageHousesRoot, houseSpecs[h].pos, houseSpecs[h].yaw, houseSpecs[h].litUpper);
            }

            // Stylized Night Trees framing the extended foggy highway & village yards (guaranteed clear of all houses & fences)
            Transform treesRoot = new GameObject("NightTrees_Group").transform;
            treesRoot.SetParent(parent);
            Vector3[] treePlacements =
            {
                // Left highway & checkpoint exterior
                new Vector3(-10.5f, 0f, -60f),
                new Vector3(-13.2f, 0f, -49f),
                new Vector3(-9.8f, 0f, -38f),
                new Vector3(-9.6f, 0f, -26f),
                new Vector3(-12.6f, 0f, -18f),
                new Vector3(-9.4f, 0f, -11f),
                new Vector3(-11.2f, 0f, -3f),
                new Vector3(-9.6f, 0f, 6.5f),
                new Vector3(-12.4f, 0f, 13.5f),
                // Left village yards & outer treeline (strictly clear of L1, L2, L3)
                new Vector3(-19.8f, 0f, 23.0f),
                new Vector3(-6.2f, 0f, 30.6f),
                new Vector3(-20.5f, 0f, 40.2f),
                new Vector3(-18.5f, 0f, 49.5f),
                // Right highway & turnaround exterior
                new Vector3(10.2f, 0f, -58f),
                new Vector3(12.8f, 0f, -46f),
                new Vector3(10.5f, 0f, -36.5f),
                new Vector3(15.5f, 0f, -27f),
                new Vector3(15.8f, 0f, -16f),
                new Vector3(10.2f, 0f, -5.5f),
                new Vector3(9.4f, 0f, 5.5f),
                new Vector3(12.8f, 0f, 13.0f),
                // Right village yards & outer treeline (strictly clear of R1, R2, R3)
                new Vector3(19.8f, 0f, 23.5f),
                new Vector3(6.2f, 0f, 30.8f),
                new Vector3(20.6f, 0f, 40.5f),
                new Vector3(18.6f, 0f, 50.0f)
            };
            const float minHouseClearanceRadius = 7.1f;
            for (int i = 0; i < treePlacements.Length; i++)
            {
                Vector3 treePos = treePlacements[i];
                for (int h = 0; h < houseSpecs.Length; h++)
                {
                    Vector3 delta = treePos - houseSpecs[h].pos;
                    delta.y = 0f;
                    float dist = delta.magnitude;
                    if (dist < minHouseClearanceRadius)
                    {
                        Vector3 pushDir = dist > 0.01f ? delta.normalized : new Vector3(treePos.x < 0f ? -1f : 1f, 0f, 0f);
                        treePos = houseSpecs[h].pos + pushDir * minHouseClearanceRadius;
                    }
                }

                float scale = (Mathf.Abs(treePos.x) < 7.5f) ? 0.85f : (0.92f + (i % 4) * 0.14f);
                CreateStylizedPineTree($"NightTree_{i + 1:00}", treesRoot, treePos, scale);
            }

            // Atmospheric Dual-Layer Rolling Fog Clouds, Floating Dust Motes & Lamp Moths Particle Systems
            Transform fxRoot = new GameObject("Atmosphere_Particles").transform;
            fxRoot.SetParent(parent);
            CreateRollingGroundMist(
                "Road_LowRollingFog",
                fxRoot,
                new Vector3(0f, 0.70f, -8f),
                new Vector3(32f, 1.4f, 66f),
                maxParticles: 65,
                rateOverTime: 5.5f,
                minSize: 5.2f,
                maxSize: 9.2f,
                alpha: 0.11f,
                driftVelocity: new Vector3(0.28f, 0.0f, 0.12f)
            );
            CreateRollingGroundMist(
                "Forest_MidFogBanks",
                fxRoot,
                new Vector3(0f, 2.65f, -4f),
                new Vector3(46f, 3.2f, 78f),
                maxParticles: 45,
                rateOverTime: 3.4f,
                minSize: 8.0f,
                maxSize: 13.0f,
                alpha: 0.075f,
                driftVelocity: new Vector3(0.20f, 0.02f, 0.09f)
            );
            CreateNightMistParticles("NightRoad_FloatingMotes", fxRoot, new Vector3(0f, 2.2f, -2f), new Vector3(22f, 4.5f, 42f), maxCount: 75, startSize: 0.08f);
            CreateLampMothSwarm("LampMoths_Inspection", fxRoot, new Vector3(2.55f, 5.2f, 0.4f));
            CreateLampMothSwarm("LampMoths_Queue", fxRoot, new Vector3(-2.55f, 5.2f, -10.5f));

            // เปิด Static Batching ให้โครงสร้างฉากที่ไม่เคลื่อนที่ทั้งหมด เพื่อรวม Draw Calls หลายร้อยชิ้นให้เหลือน้อยที่สุดตอน Build
            MarkSubtreeBatchingStatic(roadRoot);
            MarkSubtreeBatchingStatic(curbsRoot);
            MarkSubtreeBatchingStatic(villageArch);
            MarkSubtreeBatchingStatic(villageHousesRoot);
            MarkSubtreeBatchingStatic(treesRoot);
        }

        private static void MarkSubtreeBatchingStatic(Transform root)
        {
            if (root == null) return;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<Light>() == null && t.GetComponent<ParticleSystem>() == null)
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
                }
            }
        }

        private static void CreateSampleDataAssets(
            GreyboxAudioSynthesizer.GeneratedAudioPack audioPack,
            out DocumentDataSO residentListDoc,
            out QuestDataSO mainQuest,
            out List<QuestDataSO> sideQuests,
            out List<VehicleDataSO> sampleVehicles,
            out ItemDataSO flashlightData,
            out ItemDataSO keyData,
            out ItemDataSO eliminatorData)
        {
            // Resident List Document (Includes Occupation & Household Notes for Verbal Cross-Examination!)
            residentListDoc = CreateOrLoadSO<DocumentDataSO>("ResidentList_Doc.asset");
            SerializedObject docSO = new SerializedObject(residentListDoc);
            docSO.FindProperty("documentTitle").stringValue = "Village Resident Registry & Profiles";
            docSO.FindProperty("documentType").enumValueIndex = (int)DocumentType.ResidentList;
            docSO.FindProperty("bodyText").stringValue = "Verify plate, vehicle color, AND cross-question driver occupation/lifestyle for verbal contradictions:";
            docSO.FindProperty("hiddenBackClueText").stringValue = "[OFFICIAL BOOTH REGISTRY]\nVERIFIED VILLAGE MANAGEMENT STAMP\nWARNING: Impostors may copy plates & cars—cross-examine their job & lifestyle!";
            SerializedProperty recordsProp = docSO.FindProperty("residentRecords");
            recordsProp.ClearArray();
            AddResidentRecord(recordsProp, 0, "Somchai Jaidee", "101/4", "AB-1234", "White Sedan", "Retired Math Teacher, lives alone, severe seafood allergy");
            AddResidentRecord(recordsProp, 1, "Wipa Raksangob", "102/8", "CD-5678", "Black SUV", "ER Nurse at St. Mary Hospital, lives with husband");
            AddResidentRecord(recordsProp, 2, "Anan Sukjai", "105/2", "EF-9012", "Blue Sedan", "Civil Engineer, married w/ 2 kids, owns Golden Retriever");
            AddResidentRecord(recordsProp, 3, "Nida Chaiyaporn", "108/1", "GH-3456", "Silver Hatchback", "Accountant, strict lifelong vegan (never carries meat)");
            AddResidentRecord(recordsProp, 4, "Thana Boonsri", "110/5", "MN-4321", "Red Pickup", "Cold-Storage Warehouse Supervisor, night shift");
            AddResidentRecord(recordsProp, 5, "Ploy Srisuk", "112/7", "PQ-8765", "Cream Compact", "Freelance Illustrator, parents live in Maple Town (North)");
            AddResidentRecord(recordsProp, 6, "Rattana Preecha", "115/3", "RS-2468", "Yellow Hatchback", "Owner of 'Sunrise Bakery' (closes 19:30), bakes bread");
            AddResidentRecord(recordsProp, 7, "Kavin Wattana", "118/9", "TK-1357", "Brown SUV", "Corporate Lawyer, lives alone, strict non-smoker (asthma)");
            AddResidentRecord(recordsProp, 8, "Malai Chanthara", "120/2", "BN-9753", "Navy Sedan", "24-Hour Pharmacist, 2-story corner house by Oak Park");
            AddResidentRecord(recordsProp, 9, "Suriya Detphol", "124/6", "WL-8642", "Orange Coupe", "Jazz Guitarist at Blue Note Lounge, carries guitar case");
            docSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(residentListDoc);

            // Item Data SOs
            flashlightData = CreateItemSO("Item_Flashlight.asset", "Flashlight", ItemType.Flashlight, "Flashlight for inspecting dark spots inside vehicles.");
            keyData = CreateItemSO("Item_Key.asset", "Cabinet Key", ItemType.Key, "Key for unlocking the booth cabinet or vehicle trunks.");
            eliminatorData = CreateItemSO("Item_Eliminator.asset", "Anomaly Eliminator", ItemType.Eliminator, "Device to eliminate Anomalies. Never use on innocent civilians.");

            sampleVehicles = new List<VehicleDataSO>();

            // =====================================================================
            // 10 Official Valid Village Residents (Rich Consistent Multi-Branch Stories)
            // =====================================================================
            VehicleDataSO vSomchai = CreateVehicleCase(
                "Somchai", NPCStatus.Normal_Valid, null, "",
                "Somchai Jaidee", "101/4",
                "Good evening, officer. Quiet breeze tonight—just heading back to 101/4.",
                "Somchai Jaidee, house 101/4. Driving my old White Sedan, plate AB-1234.",
                "Stopped by the 24-hour supermarket for milk, tea leaves, and reading glasses.",
                new[]
                {
                    "Is something wrong, officer? I've lived at 101/4 since I retired from teaching.",
                    "Check the Resident Registry on your desk—AB-1234, White Sedan, Somchai Jaidee.",
                    "Take your time, son. Better safe than sorry with the weird rumors lately."
                },
                "AB-1234", "AB-1234", "Sedan", "White", new Color(0.88f, 0.88f, 0.9f)
            );
            SetRichInterrogation(vSomchai,
                new[]
                {
                    ("Ask Occupation & Household", "I'm a retired high-school math teacher. Live alone at 101/4—quiet house, just my books and kettle."),
                    ("Ask About Dietary / Personal Habits", "Gotta read food labels carefully at the store—I have a nasty seafood allergy, even shrimp paste sets it off.")
                },
                new[]
                {
                    ("Ask What's in the Grocery Bags", "Just carton milk, jasmine tea, and apples in a paper bag on the passenger seat. No meat or fish."),
                    ("Ask Exact Time & Route", "Left Central Mart around twenty minutes ago and drove straight up Route 4.")
                },
                "The porch light at 101/4 is on a timer—should already be glowing near the front gate.",
                new[]
                {
                    ("Ask About Next-Door Neighbors", "Nurse Wipa at 102/8 usually gets home late from St. Mary Hospital too."),
                    ("Mention Strange Impostors Tonight", "Lord, really? Keep that gate locked tight then, officer. Glad you're double-checking us.")
                }
            );
            sampleVehicles.Add(vSomchai);

            VehicleDataSO vWipa = CreateVehicleCase(
                "Wipa", NPCStatus.Normal_Valid, null, "",
                "Wipa Raksangob", "102/8",
                "*Yawns softly* Good evening guard, finally clocked out from the ER.",
                "Wipa Raksangob, house 102/8. Black SUV, plate CD-5678.",
                "Double triage shift at St. Mary Hospital. My feet are killing me.",
                new[]
                {
                    "Officer, I still have my St. Mary Hospital nurse badge clipped to my scrubs.",
                    "My husband called ten minutes ago asking why I wasn't through the gate yet.",
                    "Look, check my pass and the registry—everything is completely legitimate."
                },
                "CD-5678", "CD-5678", "SUV", "Black", new Color(0.14f, 0.14f, 0.17f)
            );
            SetRichInterrogation(vWipa,
                new[]
                {
                    ("Ask Hospital & Department", "Emergency Room nurse at St. Mary Hospital downtown. Been working there nine years."),
                    ("Ask Who Lives at 102/8", "Just me and my husband—he's probably asleep on the couch waiting for me.")
                },
                new[]
                {
                    ("Ask Why Returning So Late", "Two ambulance transfers came in right before handover, so I stayed an extra hour to chart."),
                    ("Ask What's Inside the SUV", "Just my medical duffle bag, a thermos of black coffee, and a spare coat.")
                },
                "Mr. Somchai over at 101/4 waved to me this morning when I backed out of the driveway.",
                new[]
                {
                    ("Ask About Rental Car Repair", "Oh, my SUV's brakes were serviced last month, so I'm back in my registered Black SUV CD-5678 tonight."),
                    ("Ask If Anyone Followed Her", "Road behind me looked empty, just heavy fog near the highway turnoff.")
                }
            );
            sampleVehicles.Add(vWipa);

            VehicleDataSO vAnan = CreateVehicleCase(
                "Anan", NPCStatus.Normal_Valid, null, "",
                "Anan Sukjai", "105/2",
                "Evening officer! Chilly night out there at the booth, huh?",
                "Anan Sukjai, house number 105/2. Blue Sedan, EF-9012.",
                "Had a late site inspection blueprint review, then picked up batteries on the way back.",
                new[]
                {
                    "Hey, easy there—it's really me, Anan from 105/2!",
                    "My wife and two kids are asleep at home, and our Golden Retriever barks if I'm late.",
                    "Check both bumpers and plates if you want—no scratches, clean Blue Sedan."
                },
                "EF-9012", "EF-9012", "Sedan", "Blue", new Color(0.18f, 0.35f, 0.68f)
            );
            SetRichInterrogation(vAnan,
                new[]
                {
                    ("Ask Occupation & Family", "Civil engineer—mostly bridge and drainage projects. Live at 105/2 with my wife, two kids, and our Golden Retriever, Lucky."),
                    ("Ask About Blueprint Tubes on Seat", "Yeah, rolled-up municipal overpass drawings for tomorrow morning's contractor briefing.")
                },
                new[]
                {
                    ("Ask Where Site Meeting Was", "Over at the municipal engineering office near Riverside District."),
                    ("Ask If Anyone Else Is in the Car", "Nope, solo tonight. Kids had school so my wife stayed home with them.")
                },
                "House 105/2 is the two-story place with the doghouse in the front yard.",
                new[]
                {
                    ("Ask About Village Streetlights", "Noticed one of the outer highway lamps flickering on my way up—creepy vibe tonight."),
                    ("Ask If He Left Earlier Today", "Left at 07:30 AM this morning; this is my first time coming back tonight.")
                }
            );
            sampleVehicles.Add(vAnan);

            VehicleDataSO vNida = CreateVehicleCase(
                "Nida", NPCStatus.Normal_Valid, null, "",
                "Nida Chaiyaporn", "108/1",
                "Good evening officer. Here to check in for house 108/1.",
                "I'm Nida Chaiyaporn, house 108/1. Silver Hatchback, plate GH-3456.",
                "Finished quarterly tax reconciliations at the accounting firm.",
                new[]
                {
                    "Officer, you're making me nervous—did something happen in the village?",
                    "I'm just an accountant heading home with a stack of spreadsheets and soy milk.",
                    "You can inspect my trunk if you need to; there's only a yoga mat inside."
                },
                "GH-3456", "GH-3456", "Hatchback", "Silver", new Color(0.68f, 0.7f, 0.74f)
            );
            SetRichInterrogation(vNida,
                new[]
                {
                    ("Ask Occupation & Lifestyle", "Senior tax accountant. And yes, like my profile note says, I've been a strict vegan for twelve years."),
                    ("Ask About Groceries / Food in Car", "Just unsweetened soy milk and organic tofu salad from GreenLeaf Market—I never touch meat or animal products.")
                },
                new[]
                {
                    ("Ask Why Working So Late", "End-of-month audit deadline tomorrow at 09:00 AM. Numbers finally balanced."),
                    ("Ask About Trunk Contents", "Completely clean—just my purple yoga mat and an umbrella.")
                },
                "My house 108/1 has the potted ferns lined up along the front porch.",
                new[]
                {
                    ("Ask About Noise Complaint Last Week", "Suriya at 124/6 practiced guitar once with his window open, but he apologized right away."),
                    ("Ask If Car Had Any Leaks", "No leaks at all! Just had it washed yesterday.")
                }
            );
            sampleVehicles.Add(vNida);

            VehicleDataSO vThana = CreateVehicleCase(
                "Thana", NPCStatus.Normal_Valid, null, "",
                "Thana Boonsri", "110/5",
                "Evening boss! Heater's blasting—just got out of the cold-storage facility.",
                "Thana Boonsri, house 110/5. Red Pickup, plate MN-4321.",
                "Wrapped up inventory sign-off at the frozen logistics warehouse.",
                new[]
                {
                    "Whoa, hold on guard—it's Thana! Red Pickup MN-4321, same truck every night.",
                    "You can still see frost on my work boots from ColdBay Warehouse #3.",
                    "Check my pass—everything's valid. Don't mix me up with my troublemaker nephew!"
                },
                "MN-4321", "MN-4321", "Pickup", "Red", new Color(0.72f, 0.16f, 0.16f)
            );
            SetRichInterrogation(vThana,
                new[]
                {
                    ("Ask Occupation & Shift Details", "Supervisor at ColdBay Logistics—we run -18°C cold storage units. That's why I wear this insulated vest."),
                    ("Ask If Anyone Else Drives His Truck", "Nobody's allowed to touch MN-4321. Though my teenage nephew Pete keeps begging to borrow my spare truck.")
                },
                new[]
                {
                    ("Ask What's in the Pickup Bed", "Empty pallet straps and my yellow hard hat—unloaded all cargo at the depot."),
                    ("Ask What Time He Clocked Out", "Signed the night manifest about thirty-five minutes ago.")
                },
                "House 110/5—got the red toolbox sitting beside my carport.",
                new[]
                {
                    ("Ask About Truck Paint Color", "Factory Fire-Engine Red since the day I bought it. Never repainted."),
                    ("Ask About Highway Conditions", "Misty as heck back there, glad you've got the new street lamps up.")
                }
            );
            sampleVehicles.Add(vThana);

            VehicleDataSO vPloy = CreateVehicleCase(
                "Ploy", NPCStatus.Normal_Valid, null, "",
                "Ploy Srisuk", "112/7",
                "Good evening officer! Brrr, foggy drive down from the north tonight.",
                "I'm Ploy Srisuk, house 112/7. Cream Compact, plate PQ-8765.",
                "Drove back from having dinner with my parents up in Maple Town.",
                new[]
                {
                    "Wait, why are you looking at me like that? I'm really Ploy from 112/7!",
                    "Look, I have my Wacom drawing tablet right here in my messenger bag!",
                    "Please check the registry—Cream Compact PQ-8765, everything matches."
                },
                "PQ-8765", "PQ-8765", "Compact", "Cream", new Color(0.92f, 0.87f, 0.72f)
            );
            SetRichInterrogation(vPloy,
                new[]
                {
                    ("Ask Occupation & Work Routine", "Freelance children's book illustrator—I work from my studio room on the second floor of 112/7."),
                    ("Ask Where Parents Live", "Up in Maple Town, about thirty kilometers north along the pine ridge road.")
                },
                new[]
                {
                    ("Ask What She Brought Back", "Mom packed me two Tupperware boxes of cinnamon rolls and a knitted scarf."),
                    ("Ask How Long the Drive Took", "Roughly forty minutes because I slowed down for the fog near the river bridge.")
                },
                "House 112/7 has the little wooden mailbox painted with sunflowers.",
                new[]
                {
                    ("Ask About Neighbor Rattana", "Rattana at 115/3 runs Sunrise Bakery—she actually gave me sourdough starter last Tuesday!"),
                    ("Ask If She Already Entered Tonight", "No way, I left at 16:00 before your shift even started!")
                }
            );
            sampleVehicles.Add(vPloy);

            VehicleDataSO vRattana = CreateVehicleCase(
                "Rattana", NPCStatus.Normal_Valid, null, "",
                "Rattana Preecha", "115/3",
                "Evening officer! Sorry if my car smells like cinnamon and vanilla!",
                "Rattana Preecha, house 115/3. Yellow Hatchback, plate RS-2468.",
                "Closed Sunrise Bakery at 19:30, then stayed behind scrubbing baking trays and prepping dough.",
                new[]
                {
                    "Oh dear, is something wrong? I've got flour on my apron if you need proof!",
                    "Sunrise Bakery closes to customers at 19:30, but cleaning the ovens always takes hours.",
                    "I'm just tired and want to get some sleep before kneading dough at dawn, officer."
                },
                "RS-2468", "RS-2468", "Hatchback", "Yellow", new Color(0.92f, 0.78f, 0.18f)
            );
            SetRichInterrogation(vRattana,
                new[]
                {
                    ("Ask About Bakery Closing Hours", "We lock the customer door at 19:30 sharp, then spend two hours cleaning mixers and proofing tomorrow's croissants."),
                    ("Ask About Car Color & Plate", "Bright Butter-Yellow Hatchback, RS-2468—easiest car in the village to spot!")
                },
                new[]
                {
                    ("Ask What's in the Back Crates", "Two cooling racks and unsellable leftover baguettes I'm bringing home."),
                    ("Ask Weather Downtown Tonight", "Pitch dark and damp all evening—had my defroster running the whole drive.")
                },
                "House 115/3 is right past Ploy's place, with the rosemary bushes out front.",
                new[]
                {
                    ("Ask Who Supplies Her Flour", "Golden Mill Distributors drops sacks off every Monday morning."),
                    ("Ask If Anyone Strange Came to Shop", "One pale guy stood outside the bakery glass at closing time without blinking... gave me chills.")
                }
            );
            sampleVehicles.Add(vRattana);

            VehicleDataSO vKavin = CreateVehicleCase(
                "Kavin", NPCStatus.Normal_Valid, null, "",
                "Kavin Wattana", "118/9",
                "Good evening, officer. Reviewing passes thoroughly tonight, I hope?",
                "Kavin Wattana, resident at 118/9. Brown SUV, license plate TK-1357.",
                "Just wrapped up merger contract drafting at Wattana & Associates downtown.",
                new[]
                {
                    "Officer, as an attorney, I appreciate due diligence, but my credentials are impeccable.",
                    "Check house 118/9—Kavin Wattana, Brown SUV, TK-1357.",
                    "If my cousin showed up earlier writing the wrong house number again, don't blame me!"
                },
                "TK-1357", "TK-1357", "SUV", "Brown", new Color(0.38f, 0.24f, 0.14f)
            );
            SetRichInterrogation(vKavin,
                new[]
                {
                    ("Ask Occupation & Personal Habits", "Corporate contract lawyer. I live alone at 118/9, and I'm a strict non-smoker—childhood asthma, can't stand cigarette smoke."),
                    ("Ask About Expected Guests Tonight", "My scatterbrained cousin mentioned dropping off borrowed tools, though he always forgets my house number is 118/9.")
                },
                new[]
                {
                    ("Ask What's in His Leather Briefcase", "Confidential NDA binders and my asthma inhaler—nothing hazardous."),
                    ("Ask What Time He Left the Firm", "Signed out of the parking garage security log forty minutes ago.")
                },
                "118/9 is on the east bend—minimalist gray fence, motion sensor floods.",
                new[]
                {
                    ("Ask Why Car Interior Smells Clean", "Cedarwood air freshener. Nobody smokes or eats inside my SUV."),
                    ("Ask Opinion on Village Security", "Strict gate verification is the entire reason I bought property in Night Stand Village.")
                }
            );
            sampleVehicles.Add(vKavin);

            VehicleDataSO vMalai = CreateVehicleCase(
                "Malai", NPCStatus.Normal_Valid, null, "",
                "Malai Chanthara", "120/2",
                "Good evening, officer. Handing over my pass whenever you're ready.",
                "Malai Chanthara, house 120/2. Navy Sedan, plate BN-9753.",
                "Just finished the evening relief shift at CarePlus 24-Hour Pharmacy.",
                new[]
                {
                    "Officer, everything on my pass matches BN-9753 and house 120/2.",
                    "I'm a licensed pharmacist—my white lab coat is folded neatly on the back hanger.",
                    "Please verify the registry; I have no reason to hide anything."
                },
                "BN-9753", "BN-9753", "Sedan", "Navy", new Color(0.11f, 0.18f, 0.38f)
            );
            SetRichInterrogation(vMalai,
                new[]
                {
                    ("Ask Occupation & Pharmacy Location", "Lead night pharmacist at CarePlus Pharmacy across from St. Mary Hospital."),
                    ("Ask Description of House 120/2", "Two-story white-trimmed corner house right beside Oak Park—above ground with a balcony, obviously.")
                },
                new[]
                {
                    ("Ask About Prescriptions Filled Tonight", "Mostly cough syrups, blood pressure refills, and bandages—busy flu week."),
                    ("Ask If Carrying Controlled Substances", "Never outside the pharmacy vault; only my purse and lunchbox are in the car.")
                },
                "Oak Park's corner streetlamp shines right into my second-floor bedroom window at 120/2.",
                new[]
                {
                    ("Ask If She Knows Nurse Wipa", "Of course! Wipa from 102/8 sends ER discharge patients to our pharmacy window all the time."),
                    ("Ask About Weird Radio Static Lately", "My car radio buzzed near the milestone sign—must be atmospheric interference.")
                }
            );
            sampleVehicles.Add(vMalai);

            VehicleDataSO vSuriya = CreateVehicleCase(
                "Suriya", NPCStatus.Normal_Valid, null, "",
                "Suriya Detphol", "124/6",
                "Hey officer! What's grooving? Just cruising home after my gig.",
                "Suriya Detphol, house 124/6. Orange Coupe, plate WL-8642.",
                "Played two acoustic jazz sets at the Blue Note Lounge downtown.",
                new[]
                {
                    "Whoa man, chill! I know Orange Coupe looks flashy at night, but it's registered!",
                    "My hollow-body jazz guitar case is sitting right there in the back!",
                    "Promise I'll wear headphones if I practice tonight—don't wake Nida at 108/1!"
                },
                "WL-8642", "WL-8642", "Coupe", "Orange", new Color(0.88f, 0.42f, 0.12f)
            );
            SetRichInterrogation(vSuriya,
                new[]
                {
                    ("Ask Occupation & Instrument", "Session jazz guitarist—mostly play hollow-body Gibson sets at Blue Note Lounge till midnight."),
                    ("Ask About Soundproofing at 124/6", "Just installed foam panels in my spare room after Ms. Nida politely complained last week!")
                },
                new[]
                {
                    ("Ask What's Inside the Trunk / Back", "My hard-shell guitar case, pedalboard, and coiled amp cables."),
                    ("Ask What Time Last Set Ended", "Last encore wrapped thirty minutes ago; grabbed drive-thru fries on the way.")
                },
                "124/6 is at the quiet cul-de-sac end of the lane.",
                new[]
                {
                    ("Ask Name of Bandmates", "Drummer's name is Ton, bassist is Dao—neither of them lives here though."),
                    ("Ask If Anything Weird Happened on Route", "Saw a pitch-black van parked with its headlights completely off two miles back... super sketchy.")
                }
            );
            sampleVehicles.Add(vSuriya);

            // =====================================================================
            // 5 Normal (Invalid) Cases — Innocent Humans (Must DENY, NEVER Shoot!)
            // Includes Verbal-Deception Human Teenager Case!
            // =====================================================================
            VehicleDataSO vInvWrongHouse = CreateVehicleCase(
                "Invalid_WrongHouse", NPCStatus.Normal_Invalid, null, "Wrong house number written on pass (listed as 199/9 instead of 118/9).",
                "Chai (Kavin's Cousin)", "199/9",
                "Hi officer! Dropping off some power tools for my cousin Kavin!",
                "Name's Chai, visiting Kavin Wattana at house 199/9... wait, why are you squinting at my pass?",
                "Returning the cordless drill I borrowed from Kavin last month.",
                new[]
                {
                    "Wait—there IS no house 199/9 in Night Stand Village?!",
                    "Aw man, Kavin lives at 118/9! I scribbled 199/9 on the visitor form by mistake!",
                    "Please don't point anything at me—just hit DENY and I'll reverse out and call him!"
                },
                "HS-3099", "HS-3099", "Pickup", "Teal", new Color(0.16f, 0.52f, 0.52f)
            );
            SetRichInterrogation(vInvWrongHouse,
                new[]
                {
                    ("Ask Kavin's Occupation to Verify", "He's a super strict corporate lawyer—he's gonna lecture me for an hour if I wrote the wrong address!"),
                    ("Check House Number 199/9 on Pass", "Shoot, village house numbers only go up to 124! I totally wrote 199/9 by mistake.")
                },
                new[]
                {
                    ("Ask What's in the Toolbox", "Just a Bosch drill and socket wrenches—totally harmless hardware."),
                    ("Ask Why Visiting So Late", "Promised him I'd return it before Saturday morning.")
                },
                "I only visit twice a year, I always mix up 118/9 and 199/9!",
                new[]
                {
                    ("Ask If He Has Another Valid Pass", "No, just this messed-up guest slip. I understand if you have to turn me around.")
                }
            );
            sampleVehicles.Add(vInvWrongHouse);

            VehicleDataSO vInvExpired = CreateVehicleCase(
                "Invalid_Expired", NPCStatus.Normal_Invalid, null, "Entry pass expired last week.",
                "Kittipong", "103/9",
                "Good evening officer, quick stop to drop off fever medicine.",
                "Kittipong, guest pass for house 103/9. Everything should be fine... I think?",
                "Bringing cough syrup and soup to my brother's place.",
                new[]
                {
                    "Huh? Let me see the date on that pass... Last week?!",
                    "Oh man, I grabbed last month's expired visitor card from my glovebox!",
                    "Whoa, easy! I'm just a forgetful visitor—press DENY and I'll turn around peacefully!"
                },
                "JK-7711", "JK-7711", "Sedan", "Gray", new Color(0.45f, 0.46f, 0.5f)
            );
            SetRichInterrogation(vInvExpired,
                new[]
                {
                    ("Ask When Pass Was Issued", "Uh... my brother got it stamped at the management office a couple weeks back. Wait—did it expire already?"),
                    ("Ask Relationship to Resident", "Just an outside visitor—I don't live inside the village permanently.")
                },
                new[]
                {
                    ("Ask Where He Bought the Medicine", "CarePlus 24-Hour Pharmacy downtown—actually saw Ms. Malai behind the counter."),
                    ("Ask If He Can Renew Tonight", "Management office is closed till morning, so I guess my pass isn't valid tonight.")
                },
                "Rules are rules, officer—if the pass is expired, just deny me entry and I'll drive back.",
                new[]
                {
                    ("Verify He Is Unarmed Civilian", "Completely unarmed! Just soup and pharmacy bags!")
                }
            );
            sampleVehicles.Add(vInvExpired);

            VehicleDataSO vInvUnreg = CreateVehicleCase(
                "Invalid_Unregistered", NPCStatus.Normal_Invalid, null, "Rental car plate LM-2044 not registered in Resident List.",
                "Ms. Dao (Unregistered Rental)", "102/8",
                "Hello guard! Driving a loaner sedan from the dealership tonight.",
                "Visiting Wipa Raksangob's house at 102/8 in a green loaner car, plate LM-2044.",
                "Heading in to drop off hospital shift rosters for Wipa.",
                new[]
                {
                    "Wait—temporary loaner plates have to be pre-registered on the Resident List?",
                    "Shoot, LM-2044 isn't on your clipboard at all! Wipa forgot to call the gate!",
                    "Sorry officer, don't shoot! Hand my pass back and press DENY, I'll U-turn right out."
                },
                "LM-2044", "LM-2044", "Sedan", "Green", new Color(0.2f, 0.42f, 0.25f)
            );
            SetRichInterrogation(vInvUnreg,
                new[]
                {
                    ("Ask Why Plate LM-2044 Isn't Listed", "It's a courtesy car from City Auto Repair—nobody filed the temporary plate form before 17:00!"),
                    ("Ask Who She Works With", "Nurse colleague of Wipa at St. Mary Hospital.")
                },
                new[]
                {
                    ("Ask Why Not Wait Outside Gate", "Yeah, you're right—I can just text Wipa to meet me outside tomorrow.")
                },
                "I know checkpoint protocol forbids unregistered plates—totally my fault.",
                null
            );
            sampleVehicles.Add(vInvUnreg);

            VehicleDataSO vInvTypo = CreateVehicleCase(
                "Invalid_TypoPass", NPCStatus.Normal_Invalid, null, "Village name misspelled on pass ('Night Stnad' — unauthorized print).",
                "Prasert", "104/6",
                "Evening officer, got my printed guest pass right here!",
                "Prasert, visiting house 104/6 in my Silver Hatchback, PR-5521.",
                "Delivering second-hand textbooks a friend bought online.",
                new[]
                {
                    "What do you mean the header on my pass says 'NIGHT STNAD VILLAGE'?!",
                    "Aw, the seller gave me a cheap photocopied pass with a spelling mistake!",
                    "I swear I didn't know it was invalid! Please don't eliminate me—just DENY me!"
                },
                "PR-5521", "PR-5521", "Hatchback", "Silver", new Color(0.68f, 0.7f, 0.74f)
            );
            SetRichInterrogation(vInvTypo,
                new[]
                {
                    ("Ask Where He Got This Pass", "The guy on Marketplace emailed me a PDF to print myself... guess that's not official, huh?"),
                    ("Point Out 'Night Stnad' Spelling Error", "Oh crap, S-T-N-A-D! Yeah, that looks super amateur now that you point it out.")
                },
                new[]
                {
                    ("Ask What's in the Cardboard Boxes", "Old engineering and calculus textbooks—nothing weird, I swear!")
                },
                "I'm just a broke college student making a delivery, officer—please just turn me back!",
                null
            );
            sampleVehicles.Add(vInvTypo);

            // NEW Verbal-Catch Normal_Invalid: Scared Teenager Pretending to Be Uncle Thana!
            VehicleDataSO vInvTeenNephew = CreateVehicleCase(
                "Invalid_TeenNephew", NPCStatus.Normal_Invalid, null, "Teenage nephew driving unregistered spare pickup (MN-4320) pretending to be Thana!",
                "Thana Boonsri (Voice Cracking)", "110/5",
                "*Clears throat deeply* Uh, evening fellow adult! Totally Thana Boonsri here!",
                "Yep! Thana Boonsri, house 110/5! Look at my Red Pickup... uh, plate MN-4320!",
                "Just came back from... doing adult warehouse stuff! Freezing cold!",
                new[]
                {
                    "Uh... why are you staring at the last digit of my plate?! MN-4320 vs MN-4321?!",
                    "OKAY STOP! PUT THE GUN DOWN! I'M PETE—UNCLE THANA'S 19-YEAR-OLD NEPHEW!!",
                    "I'm 100% human, I swear on my life! I snuck his spare truck out to buy boba for a date! Just press DENY!"
                },
                "MN-4320", "MN-4320", "Pickup", "Red", new Color(0.72f, 0.16f, 0.16f)
            );
            SetRichInterrogation(vInvTeenNephew,
                new[]
                {
                    ("Ask Exact Warehouse Temperature & Role", "Uh... ColdBay Warehouse is... super hot? Wait no, cold! Like... zero degrees? Okay I'm sweating!"),
                    ("Ask Why His Voice Sounds 19 Years Old", "*Voice cracks* Puberty—I mean laryngitis! From yelling at forklifts!")
                },
                new[]
                {
                    ("Ask About Boba Tea Cups in Cupholder", "Uncle Thana LOVES brown sugar boba with extra cheese foam... doesn't he?!"),
                    ("Point Out Plate Says MN-4320, Not MN-4321", "Oh god, this is his unregistered farm spare! Please don't shoot me, I'm just a dumb kid—hit DENY!")
                },
                "Uncle Thana's gonna ground me until 2030 if you call him...",
                new[]
                {
                    ("Verify He's Human, Not an Anomaly", "Flesh and blood college freshman! Check my student ID! Just turn me back with the Red Button!")
                }
            );
            sampleVehicles.Add(vInvTeenNephew);

            // =====================================================================
            // PURE VERBAL-DECEPTION ANOMALIES (Spotless Visuals & Plates — Catch via Dialogue!)
            // =====================================================================
            AnomalyDataSO verbalImpostorW1 = CreateAnomalySO("Anomaly_VerbalImpostor_W1.asset", "Memory-Flaw Skinwalker", GameWave.Wave1, "Car & Plate match 100%, but driver's job/diet/family contradicts Resident List!");
            VehicleDataSO vVerbSomchai = CreateVehicleCase(
                "Anom_Verbal_ButcherSomchai", NPCStatus.Anomaly, verbalImpostorW1, "",
                "Somchai Jaidee", "101/4",
                "Good evening, officer! Pleasant night! Just heading home to 101/4 in my White Sedan.",
                "Somchai Jaidee, house 101/4, plate AB-1234. Everything on paper is spotless, see?",
                "Just finished a long evening shift and grabbed fresh ingredients for tonight's dinner!",
                new[]
                {
                    "Retired math teacher? Lives alone? Haha... that's outdated paperwork, officer.",
                    "Why does it matter if I eat raw shrimp with the shells still on?! Stop reading that list!",
                    "*Jaw unhinges slightly* I memorized his plate, not his pathetic allergies... OPEN THE GATE!!"
                },
                "AB-1234", "AB-1234", "Sedan", "White", new Color(0.88f, 0.88f, 0.9f),
                isVehicleAnomaly: false, anomalyCategory: AnomalyCategory.NPC_Anomaly
            );
            SetRichInterrogation(vVerbSomchai,
                new[]
                {
                    ("Ask Occupation & Household", "Oh, I've worked as a night-shift slaughterhouse butcher for twenty years! My lovely wife and three kids are waiting at 101/4!"),
                    ("Ask About Favorite Food Tonight", "Bought two kilos of raw tiger prawns and river crab! I eat shellfish every single night—love it!")
                },
                new[]
                {
                    ("Ask What He Teaches (Test Math Claim)", "Teach? Why would a butcher teach? Numbers hurt my head..."),
                    ("Ask What's in the Plastic Sack", "Just wet shells and warm meat. Don't shine your light on it.")
                },
                "House 101/4 is wonderful—my wife waves from the third-floor attic every night.",
                new[]
                {
                    ("Point Out 101/4 Has No Wife or 3rd Floor", "...You know too much about these people, little guard.")
                }
            );
            sampleVehicles.Add(vVerbSomchai);

            VehicleDataSO vVerbNida = CreateVehicleCase(
                "Anom_Verbal_SteakNida", NPCStatus.Anomaly, verbalImpostorW1, "",
                "Nida Chaiyaporn", "108/1",
                "Hi officer! Lovely evening, please check my pass for 108/1.",
                "Nida Chaiyaporn, house 108/1, Silver Hatchback GH-3456.",
                "Coming straight back from my shift downtown with supper in the cooler.",
                new[]
                {
                    "Vegan accountant? Oh... did I say steakhouse? You misheard me, officer.",
                    "Stop asking me about tax forms! The meat in the cooler is getting impatient...",
                    "*Wet rasping laugh* She screamed when we took her car... LET US FEED INSIDE!"
                },
                "GH-3456", "GH-3456", "Hatchback", "Silver", new Color(0.68f, 0.7f, 0.74f),
                isVehicleAnomaly: false, anomalyCategory: AnomalyCategory.NPC_Anomaly
            );
            SetRichInterrogation(vVerbNida,
                new[]
                {
                    ("Ask Occupation & Diet", "I'm head grill chef at RedBone Steakhouse! Nothing beats rare bloody ribeye every night, right?"),
                    ("Ask About Accounting / Tax Work", "Accounting? Never touched a calculator in my life—I work with cleavers.")
                },
                new[]
                {
                    ("Ask What's Inside the Cooler Box", "Fresh raw liver and marrow... still warm. Want a bite, guard?"),
                    ("Ask Why Car Looks Clean Outside", "We wiped the hatchback very, very carefully before driving up.")
                },
                "108/1 is nice and dark once you pull all the curtains shut.",
                null
            );
            sampleVehicles.Add(vVerbNida);

            AnomalyDataSO verbalParadoxW2 = CreateAnomalySO("Anomaly_VerbalParadox_W2.asset", "Cognitive-Slip Mimic", GameWave.Wave2, "Clean vehicle, but driver fails basic human time/logic & personal profile facts!");
            VehicleDataSO vVerbRattana = CreateVehicleCase(
                "Anom_Verbal_NoonSunRattana", NPCStatus.Anomaly, verbalParadoxW2, "",
                "Rattana Preecha", "115/3",
                "Good morning officer! Bright, sunny afternoon today, isn't it?",
                "Rattana Preecha, house 115/3, Yellow Hatchback RS-2468.",
                "Just left my workplace ten minutes ago!",
                new[]
                {
                    "Wait... it's night? Oh! Yes, humans call the black sky 'night'! Silly me!",
                    "Bakery? Bread? No, Sunrise Bakery sells spare tires and motor oil, obviously!",
                    "*Neck clicks sideways* TIME IS SO CONFUSING INSIDE HUMAN HEADS!! OPEN UP!!"
                },
                "RS-2468", "RS-2468", "Hatchback", "Yellow", new Color(0.92f, 0.78f, 0.18f),
                isVehicleAnomaly: false, anomalyCategory: AnomalyCategory.NPC_Anomaly
            );
            SetRichInterrogation(vVerbRattana,
                new[]
                {
                    ("Ask What 'Sunrise Bakery' Sells", "Sunrise Bakery? We weld exhaust pipes and sell diesel fuel! Open 24 hours, never closes at 19:30!"),
                    ("Ask Why Car Doesn't Smell Like Bread", "What is 'bread'? Is that the soft stuff humans put inside their mouths?")
                },
                new[]
                {
                    ("Question 'Bright Sunny Afternoon' Remark", "The blazing noon sun was shining on the highway ten minutes ago! Why are your streetlamps on?"),
                    ("Ask What Time It Is Right Now", "It is 27:80 o'clock... normal Earth time, officer.")
                },
                "I love sleeping upright on the ceiling at house 115/3.",
                null
            );
            sampleVehicles.Add(vVerbRattana);

            VehicleDataSO vVerbKavin = CreateVehicleCase(
                "Anom_Verbal_SmokerKavin", NPCStatus.Anomaly, verbalParadoxW2, "",
                "Kavin Wattana", "118/9",
                "Good evening, officer. Everything is compliant. Open the gate.",
                "Kavin Wattana, 118/9, Brown SUV TK-1357.",
                "Driving back from downtown. Just enjoying a pack of cigarettes on the drive.",
                new[]
                {
                    "Asthma? Strict non-smoker? ...Ah. This body's lungs WERE wheezing earlier.",
                    "Stop shining light through the window. The stitches along the jawline aren't dry yet.",
                    "*Two overlapping voices* HIS SKIN FITS POORLY—GIVE US YOURS INSTEAD!!"
                },
                "TK-1357", "TK-1357", "SUV", "Brown", new Color(0.38f, 0.24f, 0.14f),
                isVehicleAnomaly: false, anomalyCategory: AnomalyCategory.NPC_Anomaly
            );
            SetRichInterrogation(vVerbKavin,
                new[]
                {
                    ("Ask Occupation & Smoking Habit", "I smoke three packs of unfiltered cigarettes a day! Asthma? Never heard of it. And I work as a circus acrobat, not a lawyer."),
                    ("Ask Who Lives With Him at 118/9", "Seven of us live inside the crawlspace under 118/9... waiting for the rest.")
                },
                new[]
                {
                    ("Ask Why His Hands Are Twitching", "How many knuckles are human fingers supposed to bend at? Three or five?"),
                    ("Ask About Briefcase Contents", "It's empty. We threw the paper binders into the river.")
                },
                "118/9 is best when all the motion floodlights are smashed.",
                null
            );
            sampleVehicles.Add(vVerbKavin);

            AnomalyDataSO verbalAbyssW3 = CreateAnomalySO("Anomaly_VerbalAbyss_W3.asset", "Whispering Skin-Walker", GameWave.Wave3, "Perfect visual disguise in Wave 3—only exposed through deep interrogation!");
            VehicleDataSO vVerbMalai = CreateVehicleCase(
                "Anom_Verbal_BasementMalai", NPCStatus.Anomaly, verbalAbyssW3, "",
                "Malai Chanthara", "120/2",
                "Good evening, officer. Cold night. May I proceed to 120/2?",
                "Malai Chanthara, house 120/2. Navy Sedan, plate BN-9753.",
                "Just finished dispensing medicine for the patients.",
                new[]
                {
                    "Corner house above ground? No, officer... 120/2 goes six levels down into the wet earth.",
                    "You actually read every line of that registry, didn't you? How inconvenient.",
                    "*Voice turns ice-cold* WHEN YOUR SHIFT ENDS AT 06:00, DON'T LOOK BEHIND THE BOOTH!!"
                },
                "BN-9753", "BN-9753", "Sedan", "Navy", new Color(0.11f, 0.18f, 0.38f),
                isVehicleAnomaly: false, anomalyCategory: AnomalyCategory.NPC_Anomaly
            );
            SetRichInterrogation(vVerbMalai,
                new[]
                {
                    ("Ask Description of House 120/2", "120/2 has no windows and no roof—it's six stories underground beneath the black lake."),
                    ("Ask What Medicine a Pharmacist Dispenses", "Powdered teeth and stagnant pond water... cures the heartbeat permanently.")
                },
                new[]
                {
                    ("Ask If She Knows Nurse Wipa (102/8)", "Wipa? Never heard that name. Nobody in this village works at a hospital."),
                    ("Ask Why Her Eyes Aren't Blinking", "Blinking wastes time when watching prey through booth glass.")
                },
                "Oak Park looks lovely tonight—especially the shapes hanging from the branches.",
                null
            );
            sampleVehicles.Add(vVerbMalai);

            // --- Existing Wave 1–3 Physical & Hybrid Anomalies (Upgraded with Deep Dialogue!) ---
            AnomalyDataSO fakePlateAnomaly = CreateAnomalySO("Anomaly_FakePlate.asset", "Fake Plate", GameWave.Wave1, "Front and rear license plates do not match!");
            VehicleDataSO vAnomFakePlate = CreateVehicleCase(
                "Anom_FakePlate", NPCStatus.Anomaly, fakePlateAnomaly, "",
                "Somchai (Impostor)", "101/4",
                "Hurry up and open the gate... don't bother walking behind my car.",
                "I'm... Somchai, house 101/4. Front plate says AB-1234, no need to check the back.",
                "Going home... just lift the barrier now.",
                new[]
                {
                    "Maybe the rear plate fell off! Mind your own business!",
                    "Why did you walk behind my trunk?! XX-9999 is none of your concern!",
                    "OPEN THE GATE NOW OR I'LL RAM THROUGH IT!!"
                },
                "AB-1234", "XX-9999", "Sedan", "Dark Red", new Color(0.45f, 0.1f, 0.1f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Hybrid_Anomaly, vehicleAnomalyData: fakePlateAnomaly
            );
            SetRichInterrogation(vAnomFakePlate,
                new[]
                {
                    ("Ask Why Car Is Dark Red Instead of White", "Streetlight glare makes White look Dark Red! Check your eyes, guard!"),
                    ("Ask What Subject Somchai Used to Teach", "Uh... gym? History? Who cares, I'm retired!")
                },
                new[]
                {
                    ("Ask Why Rear Plate Reads XX-9999", "...You walked to the rear bumper?! Stay inside your booth!")
                },
                "101/4 is right past this gate—open it before I lose my patience.",
                null
            );
            sampleVehicles.Add(vAnomFakePlate);

            AnomalyDataSO hitRunAnomaly = CreateAnomalySO("Anomaly_HitAndRun.asset", "Hit & Run", GameWave.Wave1, "Front bumper has blood stains and heavy damage!");
            VehicleDataSO vAnomHitRun = CreateVehicleCase(
                "Anom_HitAndRun", NPCStatus.Anomaly, hitRunAnomaly, "",
                "Anan Sukjai", "105/2",
                "Evening officer... keep your flashlight pointed away from my front grille, okay?",
                "Anan Sukjai, house 105/2. Blue Sedan EF-9012.",
                "Just bought groceries... hit a pothole on the dark highway, that's all.",
                new[]
                {
                    "That red splatter on the bumper? Just... spilled tomato sauce.",
                    "Stop shining light on the hood! Whatever stood in the road wasn't human anyway!",
                    "*Eyes dilate black* IT CLIMBED INTO THE ENGINE—LET US BOTH INSIDE!!"
                },
                "EF-9012", "EF-9012", "Sedan", "Blue", new Color(0.18f, 0.35f, 0.68f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Vehicle_Anomaly, vehicleAnomalyData: hitRunAnomaly
            );
            SetRichInterrogation(vAnomHitRun,
                new[]
                {
                    ("Ask Name of Family Dog at 105/2", "Dog? The dog won't stop barking at me through the window anymore..."),
                    ("Ask Why Hands Are Shaking on the Wheel", "Just cold! Turn the green light on!")
                },
                new[]
                {
                    ("Ask About Fresh Blood on Front Bumper", "I told you, a crate of overripe tomatoes burst on Route 4!")
                },
                "Just let me park inside my garage and hose the hood down...",
                null
            );
            sampleVehicles.Add(vAnomHitRun);

            // Vehicle-Type Anomaly: Driver acts 100% normal, but the car is the WRONG COLOR for AB-1234!
            AnomalyDataSO colorMismatchAnomaly = CreateAnomalySO("Anomaly_ColorMismatch.asset", "Color Mismatch Vehicle", GameWave.Wave1, "Resident List says White Sedan for AB-1234, but this car is Matte Black!");
            VehicleDataSO vAnomColor = CreateVehicleCase(
                "Anom_VehicleColorMismatch", NPCStatus.Normal_Valid, null, "",
                "Somchai Jaidee", "101/4",
                "Good evening officer. Everything is completely normal tonight, right?",
                "Somchai Jaidee, house 101/4. Driving my White Sedan, plate AB-1234.",
                "Heading home after picking up jasmine tea.",
                new[]
                {
                    "Matte Black? What are you talking about, officer—my sedan is pure White!",
                    "Why is the paint absorbing your flashlight beam...? Wait... this isn't my car...",
                    "*Car engine revs by itself* THE CAR IS HUNGRY, OFFICER."
                },
                "AB-1234", "AB-1234", "Sedan", "Matte Black (Mismatch!)", new Color(0.08f, 0.08f, 0.09f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Vehicle_Anomaly, vehicleAnomalyData: colorMismatchAnomaly
            );
            SetRichInterrogation(vAnomColor,
                new[]
                {
                    ("Ask What Color Car He Thinks He's Driving", "White, of course! Registered White Sedan AB-1234... why do you look pale?"),
                    ("Ask Occupation to Check Driver's Mind", "Retired math teacher—my memory is sharp, though the seat leather feels... warm and breathing.")
                },
                new[]
                {
                    ("Tell Him the Exterior Paint Is Pitch Matte Black", "That's impossible... wait—why won't the door lock let me step out?!")
                },
                "The car drove itself the last three miles without me touching the pedals...",
                null
            );
            sampleVehicles.Add(vAnomColor);

            // --- Wave 2 Anomalies ---
            AnomalyDataSO stowawayAnomaly = CreateAnomalySO("Anomaly_Stowaway.asset", "Stowaway", GameWave.Wave2, "Someone is hiding in the back seat!");
            VehicleDataSO vAnomStowaway = CreateVehicleCase(
                "Anom_Stowaway", NPCStatus.Anomaly, stowawayAnomaly, "",
                "Nervous Driver", "105/2",
                "*Whispers frantically* Please... open the gate quickly and DO NOT look in the back window.",
                "Anan... house 105/2. I am the ONLY person inside this sedan!",
                "Driving straight home—nobody hitched a ride at the crossroads!",
                new[]
                {
                    "There's nobody crouching behind my seat! Don't shine your flashlight back there!",
                    "He told me if the guard sees him, he'll snap both our necks—PLEASE!",
                    "*Raspy whisper from back seat* TOO LATE, HE SAW ME!!"
                },
                "ST-8822", "ST-8822", "Sedan", "Navy", new Color(0.1f, 0.14f, 0.3f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Hybrid_Anomaly, vehicleAnomalyData: stowawayAnomaly
            );
            SetRichInterrogation(vAnomStowaway,
                new[]
                {
                    ("Ask Why Rearview Mirror Is Tilted Away", "I broke it! I don't like looking behind me at night!"),
                    ("Ask Why Plate ST-8822 Isn't Registered", "I—I grabbed whatever car keys were on the table, just open up!")
                },
                new[]
                {
                    ("Ask About Heavy Breathing in Back Seat", "That's the air conditioning vents rattling! Nobody is back there!")
                },
                "Keep your flashlight off the rear glass if you value your life...",
                null
            );
            sampleVehicles.Add(vAnomStowaway);

            // Vehicle-Type Anomaly: Normal-acting driver, blood leaking from Trunk!
            AnomalyDataSO trunkBloodAnomaly = CreateAnomalySO("Anomaly_TrunkBlood.asset", "Trunk Blood Leak", GameWave.Wave2, "Blood is leaking from the rear trunk!");
            VehicleDataSO vAnomTrunk = CreateVehicleCase(
                "Anom_TrunkBlood", NPCStatus.Normal_Valid, null, "",
                "Nida Chaiyaporn", "108/1",
                "Hi officer, long night isn't it? Ready to head to 108/1.",
                "Nida Chaiyaporn, house 108/1. Silver Hatchback GH-3456.",
                "Just bringing home heavy supplies from downtown—nothing worth unlocking the trunk over.",
                new[]
                {
                    "Red liquid dripping from the trunk latch? Oh, must be... beet juice.",
                    "Wait—why is something thumping against my rear seats from inside the trunk?!",
                    "DO NOT USE YOUR KEY ON THAT TRUNK LOCK!!"
                },
                "GH-3456", "GH-3456", "Hatchback", "Silver", new Color(0.68f, 0.7f, 0.74f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Vehicle_Anomaly, vehicleAnomalyData: trunkBloodAnomaly
            );
            SetRichInterrogation(vAnomTrunk,
                new[]
                {
                    ("Ask If Vegan Accountant Buys Raw Meat", "Of course not, I'm vegan! Wait... then why does my car smell like iron?"),
                    ("Ask When She Last Opened Her Trunk", "Not since yesterday—though the rear suspension felt weirdly heavy on the highway.")
                },
                new[]
                {
                    ("Ask Permission to Unlock Trunk with Key (Slot 2)", "Go ahead if your checkpoint protocol requires it, officer... wait, what was that thud?!")
                },
                "Something scratched the inside of my trunk lid at the red light...",
                null
            );
            sampleVehicles.Add(vAnomTrunk);

            // Vehicle-Type Anomaly: Possessed Red Headlights
            AnomalyDataSO redHeadlightsAnomaly = CreateAnomalySO("Anomaly_RedHeadlights.asset", "Possessed Red Headlights", GameWave.Wave2, "Vehicle headlights are glowing unnatural blood-red!");
            VehicleDataSO vAnomRedHL = CreateVehicleCase(
                "Anom_RedHeadlights", NPCStatus.Normal_Valid, null, "",
                "Wipa Raksangob", "102/8",
                "Evening officer, fog looked strangely crimson on my whole drive up.",
                "Wipa Raksangob, house 102/8. Black SUV, plate CD-5678.",
                "Returning from night shift... though my dashboard gauges are reading backwards.",
                new[]
                {
                    "Blood-red headlights? No, standard halogen bulbs—why are you backing away?",
                    "The steering wheel locked itself toward the village gate...",
                    "*Horn blares a low distorted chord* LET THE LANTERNS BLEED THROUGH."
                },
                "CD-5678", "CD-5678", "SUV", "Black", new Color(0.14f, 0.14f, 0.17f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Vehicle_Anomaly, vehicleAnomalyData: redHeadlightsAnomaly
            );
            SetRichInterrogation(vAnomRedHL,
                new[]
                {
                    ("Ask Why Headlight Beams Are Crimson Red", "From inside the cabin they looked pale... wait, why is the asphalt glowing red in front of me?")
                },
                new[]
                {
                    ("Ask If SUV Electronics Were Tampered With", "All radio stations only broadcast a low heartbeat since midnight...")
                },
                "Even when I turn the ignition key off, the headlights stay wide awake.",
                null
            );
            sampleVehicles.Add(vAnomRedHL);

            AnomalyDataSO doppelAnomaly = CreateAnomalySO("Anomaly_Doppelganger.asset", "Doppelganger", GameWave.Wave2, "Duplicate resident plate and robotic memorized speech!");
            VehicleDataSO vDoppelSomchai = CreateVehicleCase(
                "Anom_Doppelganger", NPCStatus.Anomaly, doppelAnomaly, "",
                "Somchai Jaidee?", "101/4",
                "GREETINGS GATEKEEPER. I AM SOMCHAI. REQUESTING DOMICILE ACCESS.",
                "DESIGNATION: SOMCHAI JAIDEE. UNIT 101/4. WHITE SEDAN AB-1234.",
                "COMPLETED GROCERY ACQUISITION. CONSUMING CALORIES SOON.",
                new[]
                {
                    "NEGATIVE. NO PRIOR SOMCHAI HAS ENTERED THIS CHECKPOINT.",
                    "FACIAL MUSCLE SYMMETRY IS WITHIN 98.4% ACCEPTABLE HUMAN PARAMETERS.",
                    "ERROR. EXPOSURE DETECTED. ELIMINATE WITNESS—OPEN GATE. OPEN GATE."
                },
                "AB-1234", "AB-1234", "Sedan", "White", new Color(0.9f, 0.9f, 0.92f),
                isVehicleAnomaly: false, anomalyCategory: AnomalyCategory.NPC_Anomaly
            );
            SetRichInterrogation(vDoppelSomchai,
                new[]
                {
                    ("Test Emotion: Ask About Favorite Memory", "MEMORY FILE 04: TEACHING ALGEBRA TO SMALL BIPEDS. VERY PLEASING."),
                    ("Ask Why He Speaks in Monotone Cadence", "VOCAL MODULATION CALIBRATING... Ahem. Howdy, fellow neighbor.")
                },
                new[]
                {
                    ("Ask What Groceries He Purchased", "NUTRIENT CYLINDERS AND LIQUID CALCIUM. DELICIOUS.")
                },
                "DOMICILE 101/4 REQUIRES EXACTLY ONE SOMCHAI. THE PREVIOUS ONE WILL BE REPLACED.",
                null
            );
            sampleVehicles.Add(vDoppelSomchai);

            VehicleDataSO vDoppelPloy = CreateVehicleCase(
                "Anom_Doppelganger_Ploy", NPCStatus.Anomaly, doppelAnomaly, "",
                "Ploy Srisuk?", "112/7",
                "GOOD EVENING OFFICER. ATMOSPHERIC TEMPERATURE IS LOW, IS IT NOT.",
                "I AM PLOY SRISUK. HOUSE 112/7. CREAM COMPACT PQ-8765.",
                "PARENTAL VISITATION IN MAPLE TOWN CONCLUDED.",
                new[]
                {
                    "MY SMILE CORNERS ARE RAISED AT THE CORRECT ANGLE.",
                    "IF PLOY ALREADY ENTERED AT 19:00, THEN SHE IS THE FAKE. LET ME REPLACE HER.",
                    "OPEN THE BARRIER BEFORE MY FACE MELTS!!"
                },
                "PQ-8765", "PQ-8765", "Compact", "Cream", new Color(0.92f, 0.87f, 0.72f),
                isVehicleAnomaly: false, anomalyCategory: AnomalyCategory.NPC_Anomaly
            );
            SetRichInterrogation(vDoppelPloy,
                new[]
                {
                    ("Ask What Books She Illustrates", "I GENERATE TWO-DIMENSIONAL PIGMENT IMAGES FOR HUMAN LARVAE.")
                },
                new[]
                {
                    ("Ask Parents' Names in Maple Town", "PARENT_A AND PARENT_B. THEY WERE VERY SOFT.")
                },
                "MAILBOX AT 112/7 HAS YELLOW FLORA PATTERNS. SEE? I STUDIED HER WELL.",
                null
            );
            sampleVehicles.Add(vDoppelPloy);

            VehicleDataSO vColorThana = CreateVehicleCase(
                "Anom_ColorMismatch_Thana", NPCStatus.Normal_Valid, null, "",
                "Thana Boonsri", "110/5",
                "Evening guard, open up please—heater's acting weird tonight.",
                "Thana Boonsri, house 110/5. Pickup MN-4321.",
                "Coming back from ColdBay Warehouse.",
                new[]
                {
                    "Deep Purple?! Don't mess with me guard, my pickup is Fire-Engine Red!",
                    "Why is the hood pulsing under the streetlamp...?",
                    "GET BACK—THE TRUCK DOORS JUST LOCKED ME IN!!"
                },
                "MN-4321", "MN-4321", "Pickup", "Deep Purple (Mismatch!)", new Color(0.38f, 0.12f, 0.52f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Vehicle_Anomaly, vehicleAnomalyData: colorMismatchAnomaly
            );
            sampleVehicles.Add(vColorThana);

            // --- Wave 3 Anomalies ---
            AnomalyDataSO ghostDriverAnomaly = CreateAnomalySO("Anomaly_GhostDriver.asset", "Ghost Driver", GameWave.Wave3, "Driver seat is completely empty! Voice comes from the radio.");
            VehicleDataSO vGhost = CreateVehicleCase(
                "Anom_GhostDriver", NPCStatus.Anomaly, ghostDriverAnomaly, "",
                "Radio Static", "108/1",
                "*FM Static Crackle* ...Let... us... come... home...",
                "*Tuning whine* ...House 108/1... nobody is in the seat... yet the pedal is pressed...",
                "*Static* ...We crashed on Route 4 three winters ago... still driving home...",
                new[]
                {
                    "*Ear-splitting static screech*",
                    "*Radio whispers your exact breathing rhythm back to you*",
                    "*DEAD CHANNEL VOICE: DO NOT LEAVE THE BOOTH ALONE AT 03:33 AM*"
                },
                "GH-0000", "GH-0000", "Sedan", "Black", new Color(0.05f, 0.05f, 0.06f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Hybrid_Anomaly, vehicleAnomalyData: ghostDriverAnomaly
            );
            SetRichInterrogation(vGhost,
                new[]
                {
                    ("Speak Into Window: 'Who Is Steering This Car?'", "*Seatbelt clicks by itself* ...Nobody... and everybody...")
                },
                new[]
                {
                    ("Ask How Entry Pass Reached the Window", "*Cold draft blows pass outward* ...Take it... before the frost burns your fingers...")
                },
                "*Emergency broadcast tone plays faintly from the dashboard speakers*",
                null
            );
            sampleVehicles.Add(vGhost);

            AnomalyDataSO mimicAnomaly = CreateAnomalySO("Anomaly_Mimic.asset", "Mimic", GameWave.Wave3, "Strange dark slime on the vehicle body.");
            VehicleDataSO vMimic = CreateVehicleCase(
                "Anom_Mimic", NPCStatus.Anomaly, mimicAnomaly, "",
                "Wipa?", "102/8",
                "H-hello... guard... lovely... wet... night...",
                "Wipa... Raksangob... 102/8... ignore the black ooze on the doors...",
                "Returning... from... digesting—I mean... hospital shift...",
                new[]
                {
                    "Why are you staring at the black slime dripping off the fender?",
                    "STOP ASKING QUESTIONS!! *Wet jaw-splitting roar*",
                    "*TENDRILS SLAM AGAINST THE DRIVER GLASS*"
                },
                "MM-6666", "MM-6666", "SUV", "Dark Green", new Color(0.08f, 0.22f, 0.12f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Hybrid_Anomaly, vehicleAnomalyData: mimicAnomaly
            );
            SetRichInterrogation(vMimic,
                new[]
                {
                    ("Ask What Hospital Wipa Works At", "St... Meat... Hospital... lots of warm red bags there...")
                },
                new[]
                {
                    ("Ask Why Plate Reads MM-6666 Instead of CD-5678", "Letters... are hard... to grow... out of bone...")
                },
                "The entire SUV is one single organism—those aren't rubber tires...",
                null
            );
            sampleVehicles.Add(vMimic);

            AnomalyDataSO beastClawAnomaly = CreateAnomalySO("Anomaly_BeastClaw.asset", "Beast Claw Car", GameWave.Wave3, "Deep monster claw marks across the side of the car!");
            VehicleDataSO vBeast = CreateVehicleCase(
                "Anom_BeastClaw", NPCStatus.Normal_Valid, null, "",
                "Anan Sukjai", "105/2",
                "*Panting in terror* Let me in! Hurry! Raise the barrier NOW!",
                "Anan, 105/2! Don't waste time looking at the torn metal on my doors!",
                "Something huge lunged out of the pine trees two hundred meters back!",
                new[]
                {
                    "Those three-inch claw gouges tore right through the steel panel!",
                    "Wait... why is the roof sagging above my head...?!",
                    "*Heavy claws rip through the headliner from the roof*"
                },
                "EF-9012", "EF-9012", "Sedan", "Blue", new Color(0.18f, 0.35f, 0.68f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Vehicle_Anomaly, vehicleAnomalyData: beastClawAnomaly
            );
            SetRichInterrogation(vBeast,
                new[]
                {
                    ("Tell Him Something Clung Under the Chassis", "No, I shook it off on the highway—wait, what's scraping underneath my floorboards?!")
                },
                new[]
                {
                    ("Warn Him Contamination Protocol Requires Elimination", "Wait—what are you reaching for in Slot 3?! IT'S INSIDE THE TRUNK VENT—")
                },
                "If you open this gate, whatever latched onto my car gets loose in the village!",
                null
            );
            sampleVehicles.Add(vBeast);

            AnomalyDataSO cultAnomaly = CreateAnomalySO("Anomaly_Cult.asset", "The Cult / Intruder", GameWave.Wave3, "No license plates at all!");
            VehicleDataSO vCult = CreateVehicleCase(
                "Anom_Cult", NPCStatus.Anomaly, cultAnomaly, "",
                "Masked Stranger", "NONE",
                "Open the gate.",
                "Names belong to the waking world. Open the gate.",
                "The bell strikes before dawn. Open the gate.",
                new[]
                {
                    "Your registry will burn with the rest.",
                    "Four robes in the back. Room for one guard more.",
                    "OPEN THE GATE."
                },
                "NONE", "NONE", "Van", "Pitch Black", new Color(0.03f, 0.03f, 0.03f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Hybrid_Anomaly, vehicleAnomalyData: cultAnomaly
            );
            SetRichInterrogation(vCult,
                new[]
                {
                    ("Demand Identification & License Plates", "We removed the plates. We removed our faces. Open the gate.")
                },
                new[]
                {
                    ("Ask Why Headlights Are Completely Off", "The dark already knows where we are driving.")
                },
                "We know the safe code in your booth, watchman. 4-8-2-9.",
                null
            );
            sampleVehicles.Add(vCult);

            // Sample Quests (Main Quest + 6 Side Quests with State Suspect Vehicles & Fake Intel)
            mainQuest = CreateOrLoadSO<QuestDataSO>("Quest_Main_SurviveShift.asset");
            SerializedObject mqSO = new SerializedObject(mainQuest);
            mqSO.FindProperty("questId").stringValue = "main_shift";
            mqSO.FindProperty("questTitle").stringValue = "Survive the Night Shift (18:00 - 06:00)";
            mqSO.FindProperty("category").enumValueIndex = (int)QuestCategory.MainQuest;
            mqSO.FindProperty("description").stringValue = "Clock in at 17:30, inspect every vehicle, and do not let any Anomaly enter.";
            mqSO.FindProperty("partnerIntroMessage").stringValue = "Clock in at the Terminal Box first. Check documents, press [F] to inspect 360° back stamps, and watch for State Dispatches.";
            mqSO.FindProperty("partnerCompleteMessage").stringValue = "06:00 AM! Shift complete. Outstanding work!";
            mqSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mainQuest);

            sideQuests = new List<QuestDataSO>();

            // SQ1: Locker Key + Memo
            DocumentDataSO sq1Doc = CreateSideQuestDoc("Doc_SQ1_LockerMemo.asset", "Booth Equipment Memo",
                "URGENT MEMO:\nUse your Key (Slot 2) to unlock the metal cabinet inside the booth.\nBackup Eliminator battery is stored inside.",
                "[BACK STAMP]\nINTERNAL SECURITY SEAL - VALID", isFake: false, "sq_locker");
            sideQuests.Add(CreateSideQuestSO("Quest_Side_UnlockLocker.asset", "sq_locker",
                "SQ1: Unlock Booth Locker with Key (Slot 2)", GameWave.Wave1,
                "Press 2 to equip Key and Left-Click the locked cabinet inside the booth.",
                " Check the Terminal Box! I sent a memo about unlocking the booth locker.",
                "Nice! I sent an extra Anomaly Eliminator to your desk.",
                sq1Doc, null, isFake: false, rewardSpawnIdx: 2));

            // SQ2: State Urgent Suspect Outsider (Non-resident fugitive -> Must DENY)
            VehicleDataSO sq2Suspect = CreateVehicleCase(
                "SQ2_GovFugitive", NPCStatus.Normal_Invalid, null, "STATE WATCHLIST: Unregistered outsider fleeing police.",
                "Victor K. (Outsider)", "NONE",
                "Hey guard, let me hide in your village for a few hours.",
                "I don't live here! Just let me through, I'll pay you!",
                "Running from a traffic checkpoint down the road.",
                new[] { "Fine, I have no resident pass! Just turn me back, don't shoot!" },
                "GV-9001", "GV-9001", "Van", "Crimson", new Color(0.6f, 0.12f, 0.18f)
            );
            sampleVehicles.Add(sq2Suspect);
            DocumentDataSO sq2Doc = CreateSideQuestDoc("Doc_SQ2_StateFugitive.asset", "State Dispatch #9001 (Suspect Outsider)",
                "URGENT GOVERNMENT WATCHLIST:\nVehicle: Crimson Van | Plate: GV-9001\nSuspect: Victor K. (Non-Resident Fugitive - Human)\nINSTRUCTION: DO NOT ELIMINATE. DENY ENTRY (Red Button) immediately!",
                "[BACK STAMP]\nOFFICIAL STATE POLICE SEAL #9001\nAUTHENTIC DISPATCH", isFake: false, "sq_fugitive");
            sideQuests.Add(CreateSideQuestSO("Quest_Side_StateFugitive.asset", "sq_fugitive",
                "SQ2: Intercept Suspect Outsider (GV-9001 - DENY)", GameWave.Wave1,
                "Read State Dispatch #9001 on desk. When Crimson Van (GV-9001) arrives, DENY entry (do not shoot).",
                "Urgent Government Dispatch waiting at the Terminal Box! A fugitive outsider is heading your way.",
                "Suspect GV-9001 turned back! State Police intercepted him outside.",
                sq2Doc, sq2Suspect, isFake: false));

            // SQ3: FAKE Intel Document (Must Throw in Trash Bin!)
            DocumentDataSO sq3FakeDoc = CreateSideQuestDoc("Doc_SQ3_FakeOrder.asset", "Urgent Blacklist Notice (Suspicious)",
                "DIRECTIVE:\nImmediately arrest or shoot Resident 'Somchai Jaidee (AB-1234)' on sight!\n(Hold this paper and press [F] to rotate 360° and inspect the back stamp!)",
                "[BACK STAMP - WARNING]\nFORGERY / FAKE INTEL DETECTED!\nSENDER: UNKNOWN_SPOOF_NODE\nACTION: THROW THIS PAPER INTO THE TRASH BIN!", isFake: true, "sq_fake_blacklist");
            sideQuests.Add(CreateSideQuestSO("Quest_Side_FakeBlacklist.asset", "sq_fake_blacklist",
                "SQ3: Verify Suspicious Directive (Press [F] 360° & Trash if Fake)", GameWave.Wave1,
                "Pick up the suspicious directive from the desk, press [F] to check the back stamp, and throw it in the Trash Bin if fake.",
                "Weird transmission at the Terminal Box... Pick up the printout and press [F] to inspect its back stamp!",
                "Good catch! That directive was a forgery trying to trick you into shooting an innocent resident.",
                sq3FakeDoc, null, isFake: true));

            // SQ4: State Bio-Hazard Anomaly Vehicle (Wave 2 -> Must ELIMINATE)
            AnomalyDataSO sq4Anom = CreateAnomalySO("Anomaly_SQ4_BioHazard.asset", "Bio-Hazard Slime Vehicle", GameWave.Wave2, "Government Bio-Containment Target: Leaking toxic dark slime!");
            VehicleDataSO sq4Suspect = CreateVehicleCase(
                "SQ4_BioHazard", NPCStatus.Anomaly, sq4Anom, "",
                "Infected Driver", "108/1",
                "*Coughing black fluid* ...Open... the barrier...",
                "I live at... 108/1... let me inside...",
                "Coming back from... the quarantine zone...",
                new[] { "*Gurgling screech* WE NEED HOSTS!", "OPEN IT!!" },
                "BZ-4404", "BZ-4404", "Sedan", "Toxic Yellow", new Color(0.65f, 0.75f, 0.12f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Hybrid_Anomaly, vehicleAnomalyData: sq4Anom
            );
            sampleVehicles.Add(sq4Suspect);
            DocumentDataSO sq4Doc = CreateSideQuestDoc("Doc_SQ4_BioHazard.asset", "State Bio-Containment Alert #4404",
                "URGENT BIO-HAZARD ALERT:\nTarget: Toxic Yellow Sedan | Plate: BZ-4404\nClassification: Class-A Bio-Anomaly\nINSTRUCTION: Use ELIMINATOR (Slot 3) immediately upon arrival!",
                "[BACK STAMP]\nSTATE BIO-CONTAINMENT BUREAU\nVERIFIED AUTHENTIC SEAL #4404", isFake: false, "sq_biohazard");
            sideQuests.Add(CreateSideQuestSO("Quest_Side_BioHazard.asset", "sq_biohazard",
                "SQ4: Eliminate Bio-Hazard Vehicle (BZ-4404)", GameWave.Wave2,
                "Read Bio-Containment Alert #4404. Eliminate Toxic Yellow Sedan (BZ-4404) with Eliminator (Slot 3).",
                "Wave 2 Priority Alert at the Terminal Box! State Bio-Containment sent an urgent target.",
                "Bio-Hazard BZ-4404 neutralized! Containment team confirms clean elimination.",
                sq4Doc, sq4Suspect, isFake: false));

            // SQ5: FAKE Open-Gate Prank Transmission (Wave 2 -> Throw in Trash Bin!)
            DocumentDataSO sq5FakeDoc = CreateSideQuestDoc("Doc_SQ5_FakeGateOrder.asset", "Emergency Gate Override Memo",
                "SYSTEM OVERRIDE:\nKeep the barrier gate OPEN for all vehicles tonight without checking passes.\n(Press [F] while holding to inspect the back of this paper 360°!)",
                "[BACK STAMP - CORRUPTED]\nANOMALY RADIO INTERFERENCE - FAKE DOCUMENT!\nDISCARD IN TRASH BIN IMMEDIATELY!", isFake: true, "sq_fake_override");
            sideQuests.Add(CreateSideQuestSO("Quest_Side_FakeOverride.asset", "sq_fake_override",
                "SQ5: Inspect Gate Override Memo ([F] 360° & Discard if Fake)", GameWave.Wave2,
                "Hold the Gate Override Memo, press [F] to rotate 360° and verify authenticity. Throw in Trash Bin if fake.",
                "Another strange printout at the Terminal Box. Check its back stamp with [F] before trusting it!",
                "Smart move trashing that fake override! Anomalies are trying to jam our terminal.",
                sq5FakeDoc, null, isFake: true));

            // SQ6: Wave 3 High-Command Cult Convoy Alert (Must ELIMINATE)
            AnomalyDataSO sq6Anom = CreateAnomalySO("Anomaly_SQ6_CultLeader.asset", "Possessed Red Headlights", GameWave.Wave3, "High-Threat Cult Leader Vehicle with blood-red headlights!");
            VehicleDataSO sq6Suspect = CreateVehicleCase(
                "SQ6_CultLeader", NPCStatus.Anomaly, sq6Anom, "",
                "Cult Harbinger", "NONE",
                "The night belongs to us. Step aside, guard.",
                "We have no need for names or house numbers.",
                "We are here to claim the village.",
                new[] { "Your weapon cannot save you.", "THE GATE WILL FALL!" },
                "CL-0666", "CL-0666", "SUV", "Obsidian Black", new Color(0.05f, 0.02f, 0.05f),
                isVehicleAnomaly: true, anomalyCategory: AnomalyCategory.Hybrid_Anomaly, vehicleAnomalyData: sq6Anom
            );
            sampleVehicles.Add(sq6Suspect);
            DocumentDataSO sq6Doc = CreateSideQuestDoc("Doc_SQ6_CultAlert.asset", "High-Command Red Alert #0666",
                "FINAL WAVE LOCKDOWN DISPATCH:\nTarget: Obsidian Black SUV | Plate: CL-0666\nVisual Clue: Glowing Blood-Red Headlights\nINSTRUCTION: Extreme Anomaly Threat. ELIMINATE on sight!",
                "[BACK STAMP]\nHIGH COMMAND CLASSIFIED SEAL #0666\nAUTHENTIC PRIORITY-1", isFake: false, "sq_cult_leader");
            sideQuests.Add(CreateSideQuestSO("Quest_Side_CultLeader.asset", "sq_cult_leader",
                "SQ6: Eliminate Cult Harbinger SUV (CL-0666)", GameWave.Wave3,
                "Read High-Command Alert #0666. Eliminate Obsidian SUV (CL-0666) with red headlights.",
                "FINAL WAVE RED ALERT at the Terminal Box! High Command tracked a Cult Harbinger heading to your gate!",
                "Cult Harbinger CL-0666 eliminated! The village is safe.",
                sq6Doc, sq6Suspect, isFake: false));
        }

        private static DocumentDataSO CreateSideQuestDoc(
            string fileName,
            string title,
            string body,
            string backClue,
            bool isFake,
            string questId)
        {
            DocumentDataSO doc = CreateOrLoadSO<DocumentDataSO>(fileName);
            SerializedObject so = new SerializedObject(doc);
            so.FindProperty("documentTitle").stringValue = title;
            so.FindProperty("documentType").enumValueIndex = (int)DocumentType.Memo;
            so.FindProperty("bodyText").stringValue = body;
            so.FindProperty("hiddenBackClueText").stringValue = backClue;
            so.FindProperty("isSideQuestDocument").boolValue = true;
            so.FindProperty("isFakeDocument").boolValue = isFake;
            so.FindProperty("linkedQuestId").stringValue = questId;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(doc);
            return doc;
        }

        private static QuestDataSO CreateSideQuestSO(
            string fileName,
            string id,
            string title,
            GameWave wave,
            string desc,
            string introMsg,
            string completeMsg,
            DocumentDataSO intelDoc,
            VehicleDataSO suspectVehicle,
            bool isFake,
            int rewardSpawnIdx = -1)
        {
            QuestDataSO q = CreateOrLoadSO<QuestDataSO>(fileName);
            SerializedObject so = new SerializedObject(q);
            so.FindProperty("questId").stringValue = id;
            so.FindProperty("questTitle").stringValue = title;
            so.FindProperty("category").enumValueIndex = (int)QuestCategory.SideQuest;
            so.FindProperty("triggerWave").intValue = (int)wave;
            so.FindProperty("description").stringValue = desc;
            so.FindProperty("partnerIntroMessage").stringValue = introMsg;
            so.FindProperty("partnerCompleteMessage").stringValue = completeMsg;
            so.FindProperty("rewardDeskSpawnIndex").intValue = rewardSpawnIdx;
            so.FindProperty("questIntelDocument").objectReferenceValue = intelDoc;
            so.FindProperty("suspectVehicleData").objectReferenceValue = suspectVehicle;
            so.FindProperty("isFakeIntelQuest").boolValue = isFake;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(q);
            return q;
        }

        private static AnomalyDataSO CreateAnomalySO(string fileName, string anomalyName, GameWave wave, string clue)
        {
            AnomalyDataSO asset = CreateOrLoadSO<AnomalyDataSO>(fileName);
            SerializedObject so = new SerializedObject(asset);
            so.FindProperty("anomalyName").stringValue = anomalyName;
            so.FindProperty("appearWave").intValue = (int)wave;
            so.FindProperty("vehicleClue").stringValue = clue;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static VehicleDataSO CreateVehicleCase(
            string key,
            NPCStatus status,
            AnomalyDataSO anomalyData,
            string invalidReason,
            string npcName,
            string houseNumber,
            string greeting,
            string identityResp,
            string purposeResp,
            string[] suspiciousResps,
            string frontPlate,
            string rearPlate,
            string model,
            string colorName,
            Color color,
            bool isVehicleAnomaly = false,
            AnomalyCategory anomalyCategory = AnomalyCategory.None,
            AnomalyDataSO vehicleAnomalyData = null)
        {
            NPCDataSO npc = CreateOrLoadSO<NPCDataSO>($"NPC_{key}.asset");
            SerializedObject npcSO = new SerializedObject(npc);
            npcSO.FindProperty("npcName").stringValue = npcName;
            npcSO.FindProperty("status").enumValueIndex = (int)status;
            npcSO.FindProperty("anomalyData").objectReferenceValue = anomalyData;
            npcSO.FindProperty("invalidReason").stringValue = invalidReason;
            npcSO.FindProperty("houseNumber").stringValue = houseNumber;
            npcSO.FindProperty("greetingDialogue").stringValue = greeting;
            npcSO.FindProperty("identityResponse").stringValue = identityResp;
            npcSO.FindProperty("purposeResponse").stringValue = purposeResp;

            SerializedProperty suspProp = npcSO.FindProperty("suspiciousResponses");
            suspProp.ClearArray();
            if (suspiciousResps != null && suspiciousResps.Length > 0)
            {
                for (int i = 0; i < suspiciousResps.Length; i++)
                {
                    suspProp.InsertArrayElementAtIndex(i);
                    suspProp.GetArrayElementAtIndex(i).stringValue = suspiciousResps[i];
                }
                // ผูกเสียงหลอนเฉพาะเคสปีศาจโจ่งแจ้งบางส่วนเท่านั้น (ไม่ผูกให้ Impostor พูดหลอกหรือ Doppelganger เพื่อไม่ให้จับทางได้)
                bool isOvertMonster =
                    status == NPCStatus.Anomaly &&
                    (key.IndexOf("Cult", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                     key.IndexOf("Mimic", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                     key.IndexOf("Skinwalker", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                     key.IndexOf("BioHazard", System.StringComparison.OrdinalIgnoreCase) >= 0);

                npcSO.FindProperty("suspiciousJumpscareClip").objectReferenceValue = isOvertMonster
                    ? AssetDatabase.LoadAssetAtPath<AudioClip>($"{GreyboxAudioSynthesizer.AudioOutputFolder}/SFX_JumpscareSting.wav")
                    : null;
            }
            npcSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(npc);

            VehicleDataSO vehicle = CreateOrLoadSO<VehicleDataSO>($"Vehicle_{key}.asset");
            SerializedObject vehSO = new SerializedObject(vehicle);
            vehSO.FindProperty("frontLicensePlate").stringValue = frontPlate;
            vehSO.FindProperty("rearLicensePlate").stringValue = rearPlate;
            vehSO.FindProperty("vehicleModel").stringValue = model;
            vehSO.FindProperty("vehicleColorName").stringValue = colorName;
            vehSO.FindProperty("vehicleColor").colorValue = color;
            vehSO.FindProperty("npcData").objectReferenceValue = npc;
            vehSO.FindProperty("isVehicleAnomaly").boolValue = isVehicleAnomaly;
            vehSO.FindProperty("anomalyCategory").enumValueIndex = (int)anomalyCategory;
            vehSO.FindProperty("vehicleAnomalyData").objectReferenceValue = vehicleAnomalyData;
            vehSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(vehicle);

            return vehicle;
        }

        private static ItemDataSO CreateItemSO(string fileName, string itemName, ItemType type, string desc)
        {
            ItemDataSO asset = CreateOrLoadSO<ItemDataSO>(fileName);
            SerializedObject so = new SerializedObject(asset);
            so.FindProperty("itemName").stringValue = itemName;
            so.FindProperty("itemType").enumValueIndex = (int)type;
            so.FindProperty("description").stringValue = desc;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void AddResidentRecord(SerializedProperty listProp, int index, string name, string house, string plate, string info, string profileNote = "")
        {
            listProp.InsertArrayElementAtIndex(index);
            SerializedProperty el = listProp.GetArrayElementAtIndex(index);
            el.FindPropertyRelative("residentName").stringValue = name;
            el.FindPropertyRelative("houseNumber").stringValue = house;
            el.FindPropertyRelative("licensePlate").stringValue = plate;
            el.FindPropertyRelative("vehicleInfo").stringValue = info;
            el.FindPropertyRelative("profileNote").stringValue = profileNote;
        }

        private static void SetRichInterrogation(
            VehicleDataSO vehicle,
            (string q, string a)[] identityFollowUps,
            (string q, string a)[] purposeFollowUps,
            string alibiResponse,
            (string q, string a)[] alibiFollowUps)
        {
            if (vehicle == null || vehicle.NpcData == null)
            {
                return;
            }

            SerializedObject npcSO = new SerializedObject(vehicle.NpcData);
            if (!string.IsNullOrWhiteSpace(alibiResponse))
            {
                npcSO.FindProperty("alibiResponse").stringValue = alibiResponse;
            }

            PopulateFollowUpProperty(npcSO.FindProperty("identityFollowUps"), identityFollowUps);
            PopulateFollowUpProperty(npcSO.FindProperty("purposeFollowUps"), purposeFollowUps);
            PopulateFollowUpProperty(npcSO.FindProperty("alibiFollowUps"), alibiFollowUps);

            npcSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(vehicle.NpcData);
        }

        private static void PopulateFollowUpProperty(SerializedProperty listProp, (string q, string a)[] items)
        {
            if (listProp == null) return;
            listProp.ClearArray();
            if (items == null) return;

            for (int i = 0; i < items.Length; i++)
            {
                listProp.InsertArrayElementAtIndex(i);
                SerializedProperty el = listProp.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("questionPrompt").stringValue = items[i].q;
                el.FindPropertyRelative("npcAnswer").stringValue = items[i].a;
            }
        }

        private static GameObject CreateGreyboxVehiclePrefab(GreyboxAudioSynthesizer.GeneratedAudioPack audioPack)
        {
            GameObject root = new GameObject("GreyboxVehicle");
            BoxCollider rootCol = root.AddComponent<BoxCollider>();
            rootCol.center = new Vector3(0f, 0.85f, 0f);
            rootCol.size = new Vector3(2.1f, 1.5f, 4.3f);

            AudioSource engineAudio = root.AddComponent<AudioSource>();
            engineAudio.clip = audioPack.carEngineIdle;
            engineAudio.loop = true;
            engineAudio.playOnAwake = true;
            engineAudio.spatialBlend = 1f;
            engineAudio.rolloffMode = AudioRolloffMode.Linear;
            engineAudio.minDistance = 2.2f;
            engineAudio.maxDistance = 20f;
            engineAudio.volume = 0.28f;

            GameObject hornObj = new GameObject("HornAudio");
            hornObj.transform.SetParent(root.transform, false);
            hornObj.transform.localPosition = new Vector3(0f, 0.65f, 1.95f);
            AudioSource hornAudio = hornObj.AddComponent<AudioSource>();
            hornAudio.playOnAwake = false;
            hornAudio.loop = false;
            hornAudio.spatialBlend = 0.82f;
            hornAudio.rolloffMode = AudioRolloffMode.Linear;
            hornAudio.minDistance = 5f;
            hornAudio.maxDistance = 55f;
            hornAudio.volume = 0.8f;

            VehicleController vc = root.AddComponent<VehicleController>();

            // Detailed Sculpted Body + Hollow Windowed Cabin (Distinct Long Sloped Front Hood vs Shorter Rear Trunk)
            GameObject chassis = CreateBox("Chassis", root.transform, new Vector3(0f, 0.54f, 0f), new Vector3(1.9f, 0.62f, 4.24f), matWhite, withCollider: false);
            GameObject hoodTrim = CreateBox("HoodSlope", root.transform, new Vector3(0f, 0.86f, 1.46f), new Vector3(1.78f, 0.08f, 1.18f), matWhite, withCollider: false);
            hoodTrim.transform.localRotation = Quaternion.Euler(3.5f, 0f, 0f);
            CreateBox("HoodWiperCowl", root.transform, new Vector3(0f, 0.865f, 0.88f), new Vector3(1.66f, 0.04f, 0.16f), matBlack, withCollider: false);

            // Hollow Cabin Roof + A / B / C Pillars (Shifted slightly rearward so Front Hood is visibly longer than Rear Trunk)
            GameObject cabinRoof = CreateBox("CabinRoof", root.transform, new Vector3(0f, 1.42f, -0.22f), new Vector3(1.56f, 0.07f, 1.84f), matWhite, withCollider: false);

            GameObject pillarAL = CreateBox("Pillar_A_Left", root.transform, new Vector3(-0.76f, 1.13f, 0.80f), new Vector3(0.08f, 0.64f, 0.09f), matWhite, withCollider: false);
            pillarAL.transform.localRotation = Quaternion.Euler(-27f, 0f, 0f);
            GameObject pillarAR = CreateBox("Pillar_A_Right", root.transform, new Vector3(0.76f, 1.13f, 0.80f), new Vector3(0.08f, 0.64f, 0.09f), matWhite, withCollider: false);
            pillarAR.transform.localRotation = Quaternion.Euler(-27f, 0f, 0f);

            CreateBox("Pillar_B_Left", root.transform, new Vector3(-0.79f, 1.13f, -0.16f), new Vector3(0.07f, 0.56f, 0.11f), matBlack, withCollider: false);
            CreateBox("Pillar_B_Right", root.transform, new Vector3(0.79f, 1.13f, -0.16f), new Vector3(0.07f, 0.56f, 0.11f), matBlack, withCollider: false);

            GameObject pillarCL = CreateBox("Pillar_C_Left", root.transform, new Vector3(-0.76f, 1.13f, -1.18f), new Vector3(0.10f, 0.60f, 0.20f), matWhite, withCollider: false);
            pillarCL.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            GameObject pillarCR = CreateBox("Pillar_C_Right", root.transform, new Vector3(0.76f, 1.13f, -1.18f), new Vector3(0.10f, 0.60f, 0.20f), matWhite, withCollider: false);
            pillarCR.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);

            CreateBox("FrontBumper", root.transform, new Vector3(0f, 0.30f, 2.10f), new Vector3(1.96f, 0.20f, 0.18f), matBlack, withCollider: false);
            CreateBox("RearBumper", root.transform, new Vector3(0f, 0.30f, -2.10f), new Vector3(1.96f, 0.20f, 0.18f), matBlack, withCollider: false);
            CreateBox("SideSkirt_L", root.transform, new Vector3(-0.96f, 0.26f, 0f), new Vector3(0.05f, 0.10f, 3.6f), matBlack, withCollider: false);
            CreateBox("SideSkirt_R", root.transform, new Vector3(0.96f, 0.26f, 0f), new Vector3(0.05f, 0.10f, 3.6f), matBlack, withCollider: false);
            CreateBox("SideMirror_L", root.transform, new Vector3(-0.96f, 0.96f, 0.72f), new Vector3(0.22f, 0.11f, 0.14f), matBlack, withCollider: false);
            CreateBox("SideMirror_R", root.transform, new Vector3(0.96f, 0.96f, 0.72f), new Vector3(0.22f, 0.11f, 0.14f), matBlack, withCollider: false);
            CreateBox("DoorHandle_FL", root.transform, new Vector3(-0.96f, 0.76f, 0.05f), new Vector3(0.03f, 0.04f, 0.15f), matChrome, withCollider: false);
            CreateBox("DoorHandle_FR", root.transform, new Vector3(0.96f, 0.76f, 0.05f), new Vector3(0.03f, 0.04f, 0.15f), matChrome, withCollider: false);
            CreateBox("DoorHandle_RL", root.transform, new Vector3(-0.96f, 0.76f, -0.82f), new Vector3(0.03f, 0.04f, 0.15f), matChrome, withCollider: false);
            CreateBox("DoorHandle_RR", root.transform, new Vector3(0.96f, 0.76f, -0.82f), new Vector3(0.03f, 0.04f, 0.15f), matChrome, withCollider: false);
            CreateBox("RoofSharkFin", root.transform, new Vector3(0f, 1.49f, -0.92f), new Vector3(0.06f, 0.11f, 0.22f), matBlack, withCollider: false);
            CreatePrimitiveChild("ExhaustPipe", PrimitiveType.Cylinder, root.transform, new Vector3(-0.58f, 0.21f, -2.16f), new Vector3(0.09f, 0.12f, 0.09f), matChrome);
            root.transform.Find("ExhaustPipe").localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Raked Front Windshield, Angled Rear Window & 4 Side Windows (Driver Front Window Half-Rolled Down!)
            GameObject frontGlass = CreateBox("FrontWindshield", root.transform, new Vector3(0f, 1.13f, 0.81f), new Vector3(1.46f, 0.62f, 0.035f), matGlass, withCollider: false);
            frontGlass.transform.localRotation = Quaternion.Euler(-27f, 0f, 0f);
            GameObject rearGlass = CreateBox("RearWindshield", root.transform, new Vector3(0f, 1.13f, -1.19f), new Vector3(1.44f, 0.58f, 0.035f), matGlass, withCollider: false);
            rearGlass.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);

            CreateBox("SideWindow_FrontDriver_HalfOpen", root.transform, new Vector3(-0.80f, 0.99f, 0.30f), new Vector3(0.025f, 0.26f, 0.80f), matGlass, withCollider: false);
            CreateBox("SideWindow_FrontPassenger", root.transform, new Vector3(0.80f, 1.12f, 0.30f), new Vector3(0.025f, 0.52f, 0.80f), matGlass, withCollider: false);
            CreateBox("SideWindow_RearLeft", root.transform, new Vector3(-0.80f, 1.12f, -0.66f), new Vector3(0.025f, 0.52f, 0.84f), matGlass, withCollider: false);
            CreateBox("SideWindow_RearRight", root.transform, new Vector3(0.80f, 1.12f, -0.66f), new Vector3(0.025f, 0.52f, 0.84f), matGlass, withCollider: false);

            // Interior Cabin Floor Mask, Seats, Dashboard & Steering Wheel (Visible through windows)
            CreateBox("InteriorDashboard", root.transform, new Vector3(0f, 0.89f, 0.66f), new Vector3(1.48f, 0.22f, 0.32f), matBlack, withCollider: false);
            CreateBox("FrontSeat_Driver", root.transform, new Vector3(-0.40f, 0.96f, 0.05f), new Vector3(0.46f, 0.44f, 0.14f), matBlack, withCollider: false);
            CreateBox("FrontSeat_Passenger", root.transform, new Vector3(0.40f, 0.96f, 0.05f), new Vector3(0.46f, 0.44f, 0.14f), matBlack, withCollider: false);
            CreateBox("RearSeatBench", root.transform, new Vector3(0f, 0.94f, -0.92f), new Vector3(1.38f, 0.40f, 0.22f), matBlack, withCollider: false);
            GameObject steerWheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            steerWheel.name = "SteeringWheel";
            steerWheel.transform.SetParent(root.transform, false);
            steerWheel.transform.localPosition = new Vector3(-0.4f, 0.98f, 0.48f);
            steerWheel.transform.localRotation = Quaternion.Euler(68f, 0f, 0f);
            steerWheel.transform.localScale = new Vector3(0.28f, 0.02f, 0.28f);
            steerWheel.GetComponent<Renderer>().sharedMaterial = matBlack;
            Object.DestroyImmediate(steerWheel.GetComponent<Collider>());

            // 4 Detailed Wheels + Alloy Rims
            Vector3[] wheelPos =
            {
                new Vector3(-0.95f, 0.35f, 1.3f),
                new Vector3(0.95f, 0.35f, 1.3f),
                new Vector3(-0.95f, 0.35f, -1.3f),
                new Vector3(0.95f, 0.35f, -1.3f)
            };
            for (int i = 0; i < wheelPos.Length; i++)
            {
                GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = $"Wheel_{i}";
                wheel.transform.SetParent(root.transform);
                wheel.transform.localPosition = wheelPos[i];
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(0.7f, 0.18f, 0.7f);
                wheel.GetComponent<Renderer>().sharedMaterial = matBlack;
                Object.DestroyImmediate(wheel.GetComponent<Collider>());

                float rimOut = wheelPos[i].x < 0f ? 0.95f : -0.95f;
                CreatePrimitiveChild("AlloyRim", PrimitiveType.Cylinder, wheel.transform, new Vector3(0f, rimOut, 0f), new Vector3(0.62f, 0.08f, 0.62f), matChrome);
            }

            // Sculpted Driver NPC (Shoulders, Torso, Neck, Head & Eyes)
            GameObject driver = new GameObject("DriverNPC");
            driver.transform.SetParent(root.transform);
            driver.transform.localPosition = new Vector3(-0.4f, 0.9f, 0.22f);
            CreatePrimitiveChild("Body", PrimitiveType.Capsule, driver.transform, Vector3.zero, new Vector3(0.42f, 0.38f, 0.34f), matFabricChair);
            CreateBox("Shoulders", driver.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.48f, 0.14f, 0.24f), matFabricChair, withCollider: false);
            CreatePrimitiveChild("Head", PrimitiveType.Sphere, driver.transform, new Vector3(0f, 0.46f, 0.02f), new Vector3(0.30f, 0.32f, 0.30f), matNPC);
            CreateBox("Eye_L", driver.transform, new Vector3(-0.055f, 0.48f, 0.155f), new Vector3(0.04f, 0.025f, 0.02f), matBlack, withCollider: false);
            CreateBox("Eye_R", driver.transform, new Vector3(0.055f, 0.48f, 0.155f), new Vector3(0.04f, 0.025f, 0.02f), matBlack, withCollider: false);

            // Stowaway NPC at BackSeat (Hidden by default)
            GameObject stowaway = new GameObject("StowawayNPC_Hidden");
            stowaway.transform.SetParent(root.transform);
            stowaway.transform.localPosition = new Vector3(0.35f, 0.8f, -0.65f);
            CreatePrimitiveChild("Body", PrimitiveType.Capsule, stowaway.transform, Vector3.zero, new Vector3(0.42f, 0.35f, 0.42f), matBlack);
            CreatePrimitiveChild("Head", PrimitiveType.Sphere, stowaway.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.3f, 0.3f, 0.3f), matBlack);
            stowaway.SetActive(false);

            // Anomaly Visual Props (Hit & Run blood/dent on front bumper + Mimic slime)
            GameObject hitAndRunStain = CreateBox("HitAndRun_BumperStain", root.transform, new Vector3(0.25f, 0.42f, 2.11f), new Vector3(0.75f, 0.25f, 0.08f), matRed, withCollider: false);
            hitAndRunStain.SetActive(false);

            GameObject mimicSlime = CreateBox("Mimic_SlimeStain", root.transform, new Vector3(-0.96f, 0.58f, -0.4f), new Vector3(0.06f, 0.38f, 1.3f), matBlack, withCollider: false);
            mimicSlime.SetActive(false);

            GameObject trunkBlood = CreateBox("Trunk_BloodLeak", root.transform, new Vector3(0f, 0.3f, -2.13f), new Vector3(0.9f, 0.32f, 0.06f), matRed, withCollider: false);
            trunkBlood.SetActive(false);

            // Openable Trunk Lid Pivot + Hidden Anomaly Cargo inside Trunk (Unlocked with Key)
            GameObject trunkLidPivot = new GameObject("TrunkLidPivot");
            trunkLidPivot.transform.SetParent(root.transform, false);
            trunkLidPivot.transform.localPosition = new Vector3(0f, 0.86f, -1.26f);
            GameObject trunkLidMesh = CreateBox("TrunkLidMesh", trunkLidPivot.transform, new Vector3(0f, 0.02f, -0.42f), new Vector3(1.66f, 0.05f, 0.84f), matWhite, withCollider: false);

            GameObject trunkAnomalyCargo = new GameObject("Trunk_HiddenAnomalyCargo");
            trunkAnomalyCargo.transform.SetParent(root.transform, false);
            trunkAnomalyCargo.transform.localPosition = new Vector3(0f, 0.78f, -1.68f);
            CreatePrimitiveChild("BoundBodyBag", PrimitiveType.Capsule, trunkAnomalyCargo.transform, Vector3.zero, new Vector3(0.45f, 0.55f, 0.35f), matRed);
            trunkAnomalyCargo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            trunkAnomalyCargo.SetActive(false);

            GameObject clawMarks = CreateBox("Beast_ClawMarks", root.transform, new Vector3(-0.96f, 0.72f, 0.4f), new Vector3(0.05f, 0.28f, 1.1f), matRed, withCollider: false);
            clawMarks.SetActive(false);

            // Normal Headlights (Emissive Warm Lenses + Real Forward SpotLight Beams matching Flashlight clarity)
            GameObject normalHeadlights = new GameObject("NormalHeadlights");
            normalHeadlights.transform.SetParent(root.transform, false);
            CreateHeadlightUnit("HL_Warm_Left", normalHeadlights.transform, new Vector3(-0.65f, 0.6f, 2.11f), matHeadlightGlow, new Color(1f, 0.95f, 0.84f), 18.0f);
            CreateHeadlightUnit("HL_Warm_Right", normalHeadlights.transform, new Vector3(0.65f, 0.6f, 2.11f), matHeadlightGlow, new Color(1f, 0.95f, 0.84f), 18.0f);

            // Possessed / Red Headlights Anomaly (Emissive Crimson Lenses + Red SpotLight Beams)
            GameObject redHeadlights = new GameObject("RedHeadlights");
            redHeadlights.transform.SetParent(root.transform, false);
            CreateHeadlightUnit("HL_Red_Left", redHeadlights.transform, new Vector3(-0.65f, 0.6f, 2.11f), matRedGlow, new Color(1f, 0.12f, 0.08f), 20.0f);
            CreateHeadlightUnit("HL_Red_Right", redHeadlights.transform, new Vector3(0.65f, 0.6f, 2.11f), matRedGlow, new Color(1f, 0.12f, 0.08f), 20.0f);
            redHeadlights.SetActive(false);

            // Emissive Red Rear Taillights, White Reverse Lights & Chrome Front Bumper Grille Trim
            CreateBox("FrontGrille", root.transform, new Vector3(0f, 0.60f, 2.125f), new Vector3(0.88f, 0.19f, 0.03f), matBlack, withCollider: false);
            CreateBox("FrontGrilleBar_Top", root.transform, new Vector3(0f, 0.64f, 2.138f), new Vector3(0.82f, 0.025f, 0.02f), matChrome, withCollider: false);
            CreateBox("FrontGrilleBar_Mid", root.transform, new Vector3(0f, 0.58f, 2.138f), new Vector3(0.82f, 0.025f, 0.02f), matChrome, withCollider: false);
            CreateBox("Taillight_Left", root.transform, new Vector3(-0.68f, 0.62f, -2.125f), new Vector3(0.34f, 0.14f, 0.04f), matRedGlow, withCollider: false);
            CreateBox("Taillight_Right", root.transform, new Vector3(0.68f, 0.62f, -2.125f), new Vector3(0.34f, 0.14f, 0.04f), matRedGlow, withCollider: false);

            GameObject reverseLights = new GameObject("ReverseLights");
            reverseLights.transform.SetParent(root.transform, false);
            CreateBox("RevLight_Left", reverseLights.transform, new Vector3(-0.44f, 0.62f, -2.115f), new Vector3(0.14f, 0.11f, 0.04f), matHeadlightGlow, withCollider: false);
            CreateBox("RevLight_Right", reverseLights.transform, new Vector3(0.44f, 0.62f, -2.115f), new Vector3(0.14f, 0.11f, 0.04f), matHeadlightGlow, withCollider: false);
            reverseLights.SetActive(false);

            // License Plates (Front & Rear)
            TMP_Text frontPlate = CreateLicensePlate("FrontPlate", root.transform, new Vector3(0f, 0.45f, 2.12f), Quaternion.Euler(0f, 180f, 0f));
            TMP_Text rearPlate = CreateLicensePlate("RearPlate", root.transform, new Vector3(0f, 0.45f, -2.12f), Quaternion.identity);

            // 4 Waypoints
            CreateWaypoint(root.transform, "WP_Front", new Vector3(0f, 0.9f, 2.25f), VehicleWaypointType.Front, true, GameWave.Wave1);
            CreateWaypoint(root.transform, "WP_DriverWindow", new Vector3(-1.05f, 1.15f, 0.3f), VehicleWaypointType.DriverWindow, true, GameWave.Wave1);
            GameObject wpBack = CreateWaypoint(root.transform, "WP_BackSeat", new Vector3(-1.05f, 1.15f, -0.65f), VehicleWaypointType.BackSeat, false, GameWave.Wave2);
            FlashlightJumpscareTarget backScare = wpBack.AddComponent<FlashlightJumpscareTarget>();
            SerializedObject bsSO = new SerializedObject(backScare);
            bsSO.FindProperty("scareClip").objectReferenceValue = audioPack.jumpscareSting;
            bsSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject wpTrunk = CreateWaypoint(root.transform, "WP_Trunk", new Vector3(0f, 0.9f, -2.25f), VehicleWaypointType.Trunk, false, GameWave.Wave2);
            AudioSource trunkAudio = wpTrunk.AddComponent<AudioSource>();
            trunkAudio.spatialBlend = 1f;
            LockedTarget trunkLock = wpTrunk.AddComponent<LockedTarget>();
            SerializedObject tlSO = new SerializedObject(trunkLock);
            tlSO.FindProperty("audioSource").objectReferenceValue = trunkAudio;
            tlSO.FindProperty("lockedClip").objectReferenceValue = audioPack.lockedRattle;
            tlSO.FindProperty("unlockClip").objectReferenceValue = audioPack.keyUnlock;
            tlSO.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(trunkLock.OnUnlockedEvent, vc.OpenTrunk);
            EditorUtility.SetDirty(trunkLock);

            // Dedicated Driver Dialogue Trigger at Driver Window
            GameObject dialogueZone = new GameObject("DriverDialogueInteractable");
            dialogueZone.transform.SetParent(root.transform);
            dialogueZone.transform.localPosition = new Vector3(-0.98f, 1.25f, 0.25f);
            BoxCollider dCol = dialogueZone.AddComponent<BoxCollider>();
            dCol.size = new Vector3(0.4f, 0.6f, 0.7f);
            dCol.isTrigger = true;
            NPCDialogueInteractable npcDialogue = dialogueZone.AddComponent<NPCDialogueInteractable>();
            SerializedObject dSO = new SerializedObject(npcDialogue);
            dSO.FindProperty("vehicleController").objectReferenceValue = vc;
            dSO.ApplyModifiedPropertiesWithoutUndo();

            // Driver Handout Pass (3D card held out at driver window)
            GameObject handoutPass = CreateBox("DriverPassHandout", root.transform, new Vector3(-1.02f, 1.02f, 0.45f), new Vector3(0.24f, 0.02f, 0.34f), matPaper, withCollider: true);
            DriverPassInteractable handoutComp = handoutPass.AddComponent<DriverPassInteractable>();
            SerializedObject hoSO = new SerializedObject(handoutComp);
            hoSO.FindProperty("vehicleController").objectReferenceValue = vc;
            hoSO.ApplyModifiedPropertiesWithoutUndo();
            handoutPass.SetActive(false);

            // Wire VehicleController references
            SerializedObject vcSO = new SerializedObject(vc);
            Renderer[] paintedParts =
            {
                chassis.GetComponent<Renderer>(),
                cabinRoof.GetComponent<Renderer>(),
                hoodTrim.GetComponent<Renderer>(),
                trunkLidMesh.GetComponent<Renderer>(),
                pillarAL.GetComponent<Renderer>(),
                pillarAR.GetComponent<Renderer>(),
                pillarCL.GetComponent<Renderer>(),
                pillarCR.GetComponent<Renderer>()
            };
            SerializedProperty renderersProp = vcSO.FindProperty("bodyRenderers");
            renderersProp.ClearArray();
            for (int r = 0; r < paintedParts.Length; r++)
            {
                renderersProp.InsertArrayElementAtIndex(r);
                renderersProp.GetArrayElementAtIndex(r).objectReferenceValue = paintedParts[r];
            }
            vcSO.FindProperty("frontPlateText").objectReferenceValue = frontPlate;
            vcSO.FindProperty("rearPlateText").objectReferenceValue = rearPlate;
            vcSO.FindProperty("reverseLightsVisual").objectReferenceValue = reverseLights;
            vcSO.FindProperty("normalHeadlightsVisual").objectReferenceValue = normalHeadlights;
            vcSO.FindProperty("driverVisual").objectReferenceValue = driver;
            vcSO.FindProperty("stowawayVisual").objectReferenceValue = stowaway;
            vcSO.FindProperty("hitAndRunVisual").objectReferenceValue = hitAndRunStain;
            vcSO.FindProperty("mimicSlimeVisual").objectReferenceValue = mimicSlime;
            vcSO.FindProperty("trunkBloodVisual").objectReferenceValue = trunkBlood;
            vcSO.FindProperty("clawMarksVisual").objectReferenceValue = clawMarks;
            vcSO.FindProperty("redHeadlightsVisual").objectReferenceValue = redHeadlights;
            vcSO.FindProperty("driverHandoutPassVisual").objectReferenceValue = handoutPass;
            vcSO.FindProperty("trunkLidPivot").objectReferenceValue = trunkLidPivot.transform;
            vcSO.FindProperty("trunkAnomalyCargoVisual").objectReferenceValue = trunkAnomalyCargo;
            vcSO.FindProperty("engineAudioSource").objectReferenceValue = engineAudio;
            vcSO.FindProperty("hornAudioSource").objectReferenceValue = hornAudio;
            vcSO.FindProperty("impatientHornClip").objectReferenceValue = audioPack.carHornImpatient;
            vcSO.ApplyModifiedPropertiesWithoutUndo();

            string prefabPath = $"{PrefabsFolder}/GreyboxVehicle.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static TMP_Text CreateLicensePlate(string name, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            GameObject plate = CreateBox(name, parent, localPos, new Vector3(0.65f, 0.22f, 0.04f), matWhite, withCollider: false);
            plate.transform.localRotation = localRot;

            GameObject textObj = new GameObject("PlateText");
            textObj.transform.SetParent(plate.transform);
            textObj.transform.localPosition = new Vector3(0f, 0f, -0.6f);
            textObj.transform.localRotation = Quaternion.identity;
            textObj.transform.localScale = new Vector3(1f, 3f, 1f);

            TextMeshPro tmp = textObj.AddComponent<TextMeshPro>();
            tmp.text = "ABC-1234";
            tmp.fontSize = 1.6f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.black;
            return tmp;
        }

        private static GameObject CreateWaypoint(
            Transform parent,
            string name,
            Vector3 localPos,
            VehicleWaypointType type,
            bool isBasic,
            GameWave unlockWave)
        {
            GameObject wpObj = new GameObject(name);
            wpObj.transform.SetParent(parent);
            wpObj.transform.localPosition = localPos;

            BoxCollider col = wpObj.AddComponent<BoxCollider>();
            col.size = new Vector3(0.6f, 0.6f, 0.6f);
            col.isTrigger = true;

            GameObject marker = CreateGlowingWaypointVisual("MarkerVisual", wpObj.transform, new Vector3(0f, 0.42f, 0f), scaleMultiplier: 0.85f, spinAroundY: false);

            VehicleWaypoint wp = wpObj.AddComponent<VehicleWaypoint>();
            SerializedObject so = new SerializedObject(wp);
            so.FindProperty("waypointType").enumValueIndex = (int)type;
            so.FindProperty("isBasicWaypoint").boolValue = isBasic;
            so.FindProperty("unlockWave").intValue = (int)unlockWave;
            so.FindProperty("markerVisual").objectReferenceValue = marker;
            so.ApplyModifiedPropertiesWithoutUndo();

            return wpObj;
        }

        private static GameObject CreateDocumentPrefab(string name, DocumentDataSO docData, bool isVehiclePass)
        {
            GameObject docObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            docObj.name = name;
            docObj.transform.localScale = new Vector3(0.32f, 0.02f, 0.42f);
            docObj.GetComponent<Renderer>().sharedMaterial = matPaper;

            // Uniform world-unit scale (0.08m) compensating for paper aspect (0.32 x 0.42) + strict padded margins
            const float worldUnit = 0.08f;
            Vector3 correctedTmpScale = new Vector3(worldUnit / 0.32f, worldUnit / 0.42f, 1f);
            Vector2 paddedRectSize = new Vector2((0.32f - 0.052f) / worldUnit, (0.42f - 0.068f) / worldUnit);

            // Front Title Label (3D TMP on top surface)
            GameObject frontTxtObj = new GameObject("FrontLabel3D");
            frontTxtObj.transform.SetParent(docObj.transform, false);
            frontTxtObj.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            frontTxtObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            frontTxtObj.transform.localScale = correctedTmpScale;
            TextMeshPro frontTmp = frontTxtObj.AddComponent<TextMeshPro>();
            frontTmp.text = isVehiclePass ? "ENTRY PASS" : (docData != null ? docData.DocumentTitle : "INTEL DISPATCH");
            frontTmp.rectTransform.sizeDelta = paddedRectSize;
            frontTmp.textWrappingMode = TextWrappingModes.Normal;
            frontTmp.overflowMode = TextOverflowModes.Ellipsis;
            frontTmp.enableAutoSizing = true;
            frontTmp.fontSizeMin = 0.90f;
            frontTmp.fontSizeMax = 1.60f;
            frontTmp.fontStyle = FontStyles.Bold;
            frontTmp.lineSpacing = 8f;
            frontTmp.alignment = TextAlignmentOptions.Center;
            frontTmp.color = new Color(0.10f, 0.11f, 0.14f, 1f);

            // Back-Side Hidden Stamp / Clue (Visible when rotating 360° with F key!)
            GameObject backTxtObj = new GameObject("BackHiddenClue3D");
            backTxtObj.transform.SetParent(docObj.transform, false);
            backTxtObj.transform.localPosition = new Vector3(0f, -0.55f, 0f);
            backTxtObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            backTxtObj.transform.localScale = correctedTmpScale;
            TextMeshPro backTmp = backTxtObj.AddComponent<TextMeshPro>();
            backTmp.text = docData != null ? docData.HiddenBackClueText : "[BACK STAMP]\nROTATE 360° TO INSPECT";
            backTmp.rectTransform.sizeDelta = paddedRectSize;
            backTmp.textWrappingMode = TextWrappingModes.Normal;
            backTmp.overflowMode = TextOverflowModes.Ellipsis;
            backTmp.enableAutoSizing = true;
            backTmp.fontSizeMin = 0.72f;
            backTmp.fontSizeMax = 1.24f;
            backTmp.fontStyle = FontStyles.Bold;
            backTmp.lineSpacing = 10f;
            backTmp.alignment = TextAlignmentOptions.Center;
            backTmp.color = new Color(0.46f, 0.08f, 0.08f, 1f);

            DocumentInteractable interactable = docObj.AddComponent<DocumentInteractable>();
            SerializedObject so = new SerializedObject(interactable);
            so.FindProperty("documentData").objectReferenceValue = docData;
            so.FindProperty("showCurrentVehiclePass").boolValue = isVehiclePass;
            so.FindProperty("backSideClueTextMesh").objectReferenceValue = backTmp;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{PrefabsFolder}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(docObj, path);
            Object.DestroyImmediate(docObj);
            return prefab;
        }

        private static GameObject CreateEliminatorPickupPrefab()
        {
            GameObject obj = new GameObject("GreyboxEliminatorPickup");
            BoxCollider col = obj.AddComponent<BoxCollider>();
            col.size = new Vector3(0.28f, 0.16f, 0.38f);

            CreateBox("TacticalCaseBody", obj.transform, Vector3.zero, new Vector3(0.26f, 0.13f, 0.36f), matMetal, withCollider: false);
            CreateBox("CaseTopStripe", obj.transform, new Vector3(0f, 0.068f, 0f), new Vector3(0.18f, 0.01f, 0.28f), matRed, withCollider: false);
            CreateBox("CaseGlowLatch", obj.transform, new Vector3(0f, 0.01f, 0.185f), new Vector3(0.08f, 0.04f, 0.02f), matCoolSignGlow, withCollider: false);

            EquipmentPickupInteractable pickup = obj.AddComponent<EquipmentPickupInteractable>();
            SerializedObject so = new SerializedObject(pickup);
            so.FindProperty("itemDisplayName").stringValue = "Anomaly Eliminator";
            so.FindProperty("equipmentSlotIndex").intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{PrefabsFolder}/GreyboxEliminatorPickup.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
            Object.DestroyImmediate(obj);
            return prefab;
        }

        private static void CreateManagers(
            Transform parent,
            GreyboxAudioSynthesizer.GeneratedAudioPack audioPack,
            GameObject vehiclePrefab,
            Transform spawnPoint,
            Transform queueWaitPoint,
            Transform gateStopPoint,
            List<VehicleDataSO> sampleVehicles,
            out GameManager gameManager,
            out TimeWaveManager timeWaveManager,
            out VehicleSpawner vehicleSpawner,
            out AIPartnerManager aiPartnerManager,
            out JumpscareManager jumpscareManager,
            out EndingManager endingManager,
            out ResidentDatabase residentDatabase,
            out GameSettingsManager settingsManager)
        {
            // Looping Dark Night Ambience BGM
            GameObject bgmObj = new GameObject("NightAmbience_BGM");
            bgmObj.transform.SetParent(parent);
            AudioSource bgmSource = bgmObj.AddComponent<AudioSource>();
            bgmSource.clip = audioPack.nightAmbienceBgm;
            bgmSource.loop = true;
            bgmSource.playOnAwake = true;
            bgmSource.spatialBlend = 0f;
            bgmSource.volume = 0.38f;

            GameObject twObj = new GameObject("TimeWaveManager");
            twObj.transform.SetParent(parent);
            timeWaveManager = twObj.AddComponent<TimeWaveManager>();
            SerializedObject twSO = new SerializedObject(timeWaveManager);
            twSO.FindProperty("preShiftDurationSeconds").floatValue = 15f;
            twSO.FindProperty("shiftDurationSeconds").floatValue = 540f;
            twSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject gmObj = new GameObject("GameManager");
            gmObj.transform.SetParent(parent);
            gameManager = gmObj.AddComponent<GameManager>();
            SerializedObject gmSO = new SerializedObject(gameManager);
            gmSO.FindProperty("timeWaveManager").objectReferenceValue = timeWaveManager;
            gmSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject vsObj = new GameObject("VehicleSpawner");
            vsObj.transform.SetParent(parent);
            vehicleSpawner = vsObj.AddComponent<VehicleSpawner>();
            SerializedObject vsSO = new SerializedObject(vehicleSpawner);
            vsSO.FindProperty("vehiclePrefab").objectReferenceValue = vehiclePrefab.GetComponent<VehicleController>();
            vsSO.FindProperty("spawnPoint").objectReferenceValue = spawnPoint;
            vsSO.FindProperty("queueWaitPoint").objectReferenceValue = queueWaitPoint;
            vsSO.FindProperty("gateStopPoint").objectReferenceValue = gateStopPoint;
            vsSO.FindProperty("timeWaveManager").objectReferenceValue = timeWaveManager;
            SerializedProperty poolProp = vsSO.FindProperty("vehiclePool");
            poolProp.ClearArray();
            for (int i = 0; i < sampleVehicles.Count; i++)
            {
                poolProp.InsertArrayElementAtIndex(i);
                poolProp.GetArrayElementAtIndex(i).objectReferenceValue = sampleVehicles[i];
            }
            vsSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject aiObj = new GameObject("AIPartnerManager");
            aiObj.transform.SetParent(parent);
            AudioSource aiAudio = aiObj.AddComponent<AudioSource>();
            aiPartnerManager = aiObj.AddComponent<AIPartnerManager>();
            SerializedObject aiSO = new SerializedObject(aiPartnerManager);
            aiSO.FindProperty("radioAudioSource").objectReferenceValue = aiAudio;
            aiSO.FindProperty("radioMessageClip").objectReferenceValue = audioPack.radioChirp;
            aiSO.FindProperty("questCompleteClip").objectReferenceValue = audioPack.questComplete;
            aiSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject jsObj = new GameObject("JumpscareManager");
            jsObj.transform.SetParent(parent);
            AudioSource jsAudio = jsObj.AddComponent<AudioSource>();
            jumpscareManager = jsObj.AddComponent<JumpscareManager>();
            SerializedObject jsSO = new SerializedObject(jumpscareManager);
            jsSO.FindProperty("audioSource").objectReferenceValue = jsAudio;
            jsSO.FindProperty("defaultScareClip").objectReferenceValue = audioPack.jumpscareSting;
            jsSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject endObj = new GameObject("EndingManager");
            endObj.transform.SetParent(parent);
            AudioSource endAudio = endObj.AddComponent<AudioSource>();
            endingManager = endObj.AddComponent<EndingManager>();
            SerializedObject endSO = new SerializedObject(endingManager);
            endSO.FindProperty("audioSource").objectReferenceValue = endAudio;
            endSO.FindProperty("arrestSirenClip").objectReferenceValue = audioPack.policeSirenArrest;
            endSO.FindProperty("badEndingClip").objectReferenceValue = audioPack.badEndingDread;
            endSO.FindProperty("goodEndingClip").objectReferenceValue = audioPack.goodEndingDawn;
            endSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject resObj = new GameObject("ResidentDatabase");
            resObj.transform.SetParent(parent);
            residentDatabase = resObj.AddComponent<ResidentDatabase>();

            GameObject skyObj = new GameObject("NightSkyboxController");
            skyObj.transform.SetParent(parent);
            NightSkyboxController skyCtrl = skyObj.AddComponent<NightSkyboxController>();
            SerializedObject skySO = new SerializedObject(skyCtrl);
            skySO.FindProperty("timeWaveManager").objectReferenceValue = timeWaveManager;
            skySO.FindProperty("directionalLight").objectReferenceValue = RenderSettings.sun;
            skySO.FindProperty("proceduralSkyboxMaterial").objectReferenceValue = RenderSettings.skybox;
            skySO.ApplyModifiedPropertiesWithoutUndo();

            GameObject setObj = new GameObject("GameSettingsManager");
            setObj.transform.SetParent(parent);
            settingsManager = setObj.AddComponent<GameSettingsManager>();
            SerializedObject setSO = new SerializedObject(settingsManager);
            setSO.FindProperty("bgmAudioSource").objectReferenceValue = bgmSource;
            setSO.FindProperty("nightSkyboxController").objectReferenceValue = skyCtrl;
            setSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateSecurityBoothAndGate(
            Transform parent,
            GreyboxAudioSynthesizer.GeneratedAudioPack audioPack,
            VehicleSpawner vehicleSpawner,
            TimeWaveManager timeWaveManager,
            AIPartnerManager aiPartnerManager,
            Transform exitPoint,
            Transform returnPoint,
            Transform reverseStopPoint,
            Transform[] turnaroundLoopPoints,
            DocumentDataSO residentListDoc,
            GameObject docPrefab,
            GameObject passPrefab,
            GameObject sideQuestDocPrefab,
            GameObject eliminatorPickupPrefab,
            QuestDataSO lockerSideQuest,
            out DeskItemSpawner deskSpawner)
        {
            // Booth Dimensions: center at (-4.8, 0, 0), size 3.6 x 3 x 4.2
            Transform booth = new GameObject("SecurityBooth").transform;
            booth.SetParent(parent);

            CreateBox("Booth_Floor", booth, new Vector3(-4.8f, 0.05f, 0f), new Vector3(3.6f, 0.1f, 4.2f), matBoothWall);
            CreateBox("Booth_Roof", booth, new Vector3(-4.8f, 3.12f, 0f), new Vector3(4.0f, 0.18f, 4.6f), matBoothWall);
            CreateBox("Booth_RoofFasciaTrim", booth, new Vector3(-4.8f, 3.20f, 0f), new Vector3(4.14f, 0.09f, 4.74f), matMetal, withCollider: false);
            CreateBox("Booth_BackWall", booth, new Vector3(-6.55f, 1.55f, 0f), new Vector3(0.15f, 3f, 4.2f), matBoothWall);
            CreateBox("Booth_NorthWall", booth, new Vector3(-4.8f, 1.55f, 2.05f), new Vector3(3.6f, 3f, 0.15f), matBoothWall);

            // South Wall with Open Doorway + Exterior Porch Light
            CreateBox("Booth_SouthWall_Left", booth, new Vector3(-6.0f, 1.55f, -2.05f), new Vector3(1.2f, 3f, 0.15f), matBoothWall);
            CreateBox("Booth_SouthWall_Header", booth, new Vector3(-4.2f, 2.65f, -2.05f), new Vector3(2.4f, 0.8f, 0.15f), matBoothWall);
            CreateWallLantern("Booth_ExteriorPorchLight", booth, new Vector3(-4.35f, 2.48f, -2.2f), 2.0f, 5.5f);

            // Front Wall (facing Road +X) with Transparent Window, Sill & Mullions
            CreateBox("Booth_FrontWall_Bottom", booth, new Vector3(-3.05f, 0.5f, 0f), new Vector3(0.15f, 1f, 4.2f), matBoothWall);
            CreateBox("Booth_FrontWall_Top", booth, new Vector3(-3.05f, 2.65f, 0f), new Vector3(0.15f, 0.8f, 4.2f), matBoothWall);
            CreateBox("Booth_WindowSill", booth, new Vector3(-3.02f, 1.0f, 0f), new Vector3(0.26f, 0.05f, 4.22f), matMetal, withCollider: false);
            CreateBox("Booth_FrontWindow_Glass", booth, new Vector3(-3.05f, 1.62f, 0f), new Vector3(0.05f, 1.25f, 3.8f), matGlass, withCollider: false);
            CreateBox("Booth_WindowMullion_L", booth, new Vector3(-3.04f, 1.62f, -1.25f), new Vector3(0.08f, 1.25f, 0.05f), matMetal, withCollider: false);
            CreateBox("Booth_WindowMullion_R", booth, new Vector3(-3.04f, 1.62f, 1.25f), new Vector3(0.08f, 1.25f, 0.05f), matMetal, withCollider: false);

            // Glowing Exterior "SECURITY" Sign Board facing Road (+X)
            CreateBox("Booth_SignBacking", booth, new Vector3(-2.95f, 2.72f, 0f), new Vector3(0.08f, 0.42f, 2.6f), matBlack, withCollider: false);
            CreateWorldSignText(
                "Booth_SecuritySignText",
                booth,
                "SECURITY CHECKPOINT",
                new Vector3(-2.89f, 2.72f, 0f),
                Quaternion.Euler(0f, -90f, 0f),
                2.2f,
                new Color(0.55f, 0.92f, 1f),
                new Vector2(2.5f, 0.4f)
            );

            // Booth Interior Light (Clear comfortable interior illumination)
            CreateBox("Booth_CeilingLightFixture", booth, new Vector3(-4.6f, 2.94f, 0f), new Vector3(0.45f, 0.05f, 1.2f), matWarmLampGlow, withCollider: false);
            GameObject boothLightObj = new GameObject("Booth_InteriorLight");
            boothLightObj.transform.SetParent(booth);
            boothLightObj.transform.position = new Vector3(-4.6f, 2.75f, 0f);
            Light boothLight = boothLightObj.AddComponent<Light>();
            boothLight.type = LightType.Point;
            boothLight.color = new Color(0.96f, 0.88f, 0.74f);
            boothLight.intensity = 2.6f;
            boothLight.range = 6.2f;

            // Interior Decorations: Wall CCTV Monitor & Notice Board (North Wall) + Desk Lamp
            CreateBox("Booth_CCTVMonitorFrame", booth, new Vector3(-4.55f, 1.78f, 1.94f), new Vector3(0.95f, 0.58f, 0.06f), matBlack, withCollider: false);
            CreateBox("Booth_CCTVMonitorScreen", booth, new Vector3(-4.55f, 1.78f, 1.905f), new Vector3(0.86f, 0.48f, 0.02f), matCoolSignGlow, withCollider: false);
            CreateWorldSignText(
                "Booth_CCTVScreenLabel",
                booth,
                "CAM-01 : GATE LIVE\nCAM-02 : ARCHWAY",
                new Vector3(-4.55f, 1.78f, 1.885f),
                Quaternion.identity,
                1.05f,
                new Color(0.05f, 0.14f, 0.2f),
                new Vector2(0.82f, 0.44f)
            );
            CreateBox("Booth_NoticeBoard", booth, new Vector3(-6.45f, 1.65f, 0.55f), new Vector3(0.04f, 0.75f, 0.95f), matDesk, withCollider: false);
            CreateBox("Booth_NoticePinnedNote1", booth, new Vector3(-6.42f, 1.75f, 0.35f), new Vector3(0.02f, 0.28f, 0.22f), matPaper, withCollider: false);
            CreateBox("Booth_NoticePinnedNote2", booth, new Vector3(-6.42f, 1.58f, 0.72f), new Vector3(0.02f, 0.24f, 0.28f), matPaper, withCollider: false);

            // Desk & Item Spawn Points + Coffee Mug, Pen Cup & Guard Chair
            GameObject desk = CreateBox("Booth_Desk", booth, new Vector3(-3.65f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 3.2f), matDesk);
            CreateBox("Booth_DeskTopTrim", booth, new Vector3(-3.64f, 0.905f, 0f), new Vector3(0.96f, 0.04f, 3.26f), matDesk, withCollider: false);
            CreateDeskLamp(booth, new Vector3(-3.45f, 0.92f, -1.35f));
            CreateCoffeeMugAndProps(booth, new Vector3(-3.38f, 0.92f, -1.08f));
            CreateGuardSwivelChair(booth, new Vector3(-5.65f, 0f, 0.45f));
            CreateWallFireExtinguisher(booth, new Vector3(-6.36f, 0.95f, -0.88f));
            Transform spResident = CreateMarkerTransform("Spawn_ResidentList", booth, new Vector3(-3.65f, 0.92f, -0.75f));
            Transform spPass = CreateMarkerTransform("Spawn_VehiclePass", booth, new Vector3(-3.65f, 0.92f, -0.15f));
            Transform spSideQuestDoc = CreateMarkerTransform("Spawn_SideQuestIntel", booth, new Vector3(-3.65f, 0.92f, 0.42f));
            Transform spReward = CreateMarkerTransform("Spawn_AIReward", booth, new Vector3(-3.65f, 0.92f, 0.85f));

            deskSpawner = desk.AddComponent<DeskItemSpawner>();
            SerializedObject dsSO = new SerializedObject(deskSpawner);
            SerializedProperty entriesProp = dsSO.FindProperty("spawnEntries");
            entriesProp.ClearArray();
            AddDeskEntry(entriesProp, 0, "Resident List", spResident, docPrefab, residentListDoc, true);
            AddDeskEntry(entriesProp, 1, "Vehicle Pass", spPass, passPrefab, null, true);
            AddDeskEntry(entriesProp, 2, "AI Eliminator Reward", spReward, eliminatorPickupPrefab, null, false);
            dsSO.FindProperty("sideQuestDocSpawnPoint").objectReferenceValue = spSideQuestDoc;
            dsSO.FindProperty("sideQuestDocPrefab").objectReferenceValue = sideQuestDocPrefab;
            dsSO.ApplyModifiedPropertiesWithoutUndo();

            // Trash Bin next to Desk (for discarding Fake Side Quest Intel documents, uses Stack<DocumentDataSO> capacity 1)
            GameObject trashBin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trashBin.name = "Booth_TrashBin";
            trashBin.transform.SetParent(booth);
            trashBin.transform.localPosition = new Vector3(-3.75f, 0.35f, -1.78f);
            trashBin.transform.localScale = new Vector3(0.45f, 0.35f, 0.45f);
            trashBin.GetComponent<Renderer>().sharedMaterial = matMetal;

            GameObject trashedPaperVis = CreateBox("TrashedPaperVisual", trashBin.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.55f, 0.15f, 0.55f), matPaper, withCollider: false);
            trashedPaperVis.transform.localRotation = Quaternion.Euler(12f, 35f, -18f);
            trashedPaperVis.SetActive(false);

            TrashBinInteractable trashComp = trashBin.AddComponent<TrashBinInteractable>();
            SerializedObject tbSO = new SerializedObject(trashComp);
            tbSO.FindProperty("aiPartnerManager").objectReferenceValue = aiPartnerManager;
            tbSO.FindProperty("deskItemSpawner").objectReferenceValue = deskSpawner;
            tbSO.FindProperty("trashedPaperVisual").objectReferenceValue = trashedPaperVis;
            tbSO.ApplyModifiedPropertiesWithoutUndo();

            // Shift Clock-In & Side Quest Terminal Box (with 3D Waypoint Marker & Dummy ID Card Slot)
            GameObject terminalBox = CreateBox("Shift_TerminalBox", booth, new Vector3(-6.1f, 1.15f, -0.2f), new Vector3(0.45f, 0.7f, 0.65f), matMetal);
            CreateBox("Terminal_Screen", terminalBox.transform, new Vector3(0.52f, 0.15f, 0f), new Vector3(0.05f, 0.45f, 0.7f), matGlass, withCollider: false);
            GameObject idCardSlotVisual = CreateBox("Inserted_DummyIDCard", terminalBox.transform, new Vector3(0.56f, -0.2f, 0f), new Vector3(0.28f, 0.03f, 0.22f), matGreen, withCollider: false);
            idCardSlotVisual.SetActive(false);

            GameObject termWaypoint = CreateGlowingWaypointVisual("Terminal_WaypointMarker", terminalBox.transform, new Vector3(0.55f, 0.95f, 0f), scaleMultiplier: 1.15f, spinAroundY: true, includePointLight: true);

            AudioSource termAudio = terminalBox.AddComponent<AudioSource>();
            termAudio.spatialBlend = 0.6f;
            ShiftTerminalBox termComp = terminalBox.AddComponent<ShiftTerminalBox>();
            SerializedObject tmSO = new SerializedObject(termComp);
            tmSO.FindProperty("insertedIdCardVisual").objectReferenceValue = idCardSlotVisual;
            tmSO.FindProperty("waypointMarker").objectReferenceValue = termWaypoint;
            tmSO.FindProperty("timeWaveManager").objectReferenceValue = timeWaveManager;
            tmSO.FindProperty("aiPartnerManager").objectReferenceValue = aiPartnerManager;
            tmSO.FindProperty("audioSource").objectReferenceValue = termAudio;
            tmSO.FindProperty("cardInsertClip").objectReferenceValue = audioPack.terminalBeep;
            tmSO.FindProperty("cardRetrieveClip").objectReferenceValue = audioPack.terminalBeep;
            tmSO.FindProperty("questPrintClip").objectReferenceValue = audioPack.printerDispatch;
            tmSO.ApplyModifiedPropertiesWithoutUndo();

            // AI Partner Radio on Desk
            GameObject radio = CreateBox("AI_Partner_Radio", booth, new Vector3(-3.55f, 1.0f, 1.25f), new Vector3(0.25f, 0.2f, 0.35f), matMetal);
            CreatePrimitiveChild("Antenna", PrimitiveType.Cylinder, radio.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.1f, 0.8f, 0.1f), matBlack);
            CreateBox("Radio_LED", radio.transform, new Vector3(-0.52f, 0.2f, 0.25f), new Vector3(0.06f, 0.14f, 0.12f), matCoolSignGlow, withCollider: false);

            // Locker (Lockable with Key -> Completes SQ1 Locker Side Quest)
            GameObject locker = CreateBox("Booth_LockedCabinet", booth, new Vector3(-5.9f, 1.0f, 1.4f), new Vector3(0.75f, 1.9f, 0.85f), matMetal);
            CreateBox("Cabinet_Handle", locker.transform, new Vector3(0.52f, 0.05f, -0.22f), new Vector3(0.06f, 0.16f, 0.04f), matRoadLine, withCollider: false);
            AudioSource lockerAudio = locker.AddComponent<AudioSource>();
            lockerAudio.spatialBlend = 0.7f;
            LockedTarget lockedTarget = locker.AddComponent<LockedTarget>();
            SerializedObject lkSO = new SerializedObject(lockedTarget);
            lkSO.FindProperty("audioSource").objectReferenceValue = lockerAudio;
            lkSO.FindProperty("lockedClip").objectReferenceValue = audioPack.lockedRattle;
            lkSO.FindProperty("unlockClip").objectReferenceValue = audioPack.keyUnlock;
            lkSO.ApplyModifiedPropertiesWithoutUndo();

            QuestObjectiveTrigger questTrigger = locker.AddComponent<QuestObjectiveTrigger>();
            SerializedObject qtSO = new SerializedObject(questTrigger);
            qtSO.FindProperty("targetQuest").objectReferenceValue = lockerSideQuest;
            qtSO.ApplyModifiedPropertiesWithoutUndo();

            // 4-Digit Keypad Safe Box (Hollow interior, door swings OUTWARD +105° when unlocked with 4829)
            GameObject safeBox = new GameObject("Booth_SafeBox");
            safeBox.transform.SetParent(booth, false);
            safeBox.transform.localPosition = new Vector3(-5.95f, 0.55f, -1.35f);
            BoxCollider safeCol = safeBox.AddComponent<BoxCollider>();
            safeCol.size = new Vector3(0.65f, 0.75f, 0.7f);

            // Hollow Safe Walls (Back, Left, Right, Top, Bottom)
            CreateBox("Safe_Back", safeBox.transform, new Vector3(-0.29f, 0f, 0f), new Vector3(0.07f, 0.75f, 0.7f), matBlack, withCollider: false);
            CreateBox("Safe_Left", safeBox.transform, new Vector3(0f, 0f, -0.315f), new Vector3(0.65f, 0.75f, 0.07f), matBlack, withCollider: false);
            CreateBox("Safe_Right", safeBox.transform, new Vector3(0f, 0f, 0.315f), new Vector3(0.65f, 0.75f, 0.07f), matBlack, withCollider: false);
            CreateBox("Safe_Top", safeBox.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.65f, 0.07f, 0.7f), matBlack, withCollider: false);
            CreateBox("Safe_Bottom", safeBox.transform, new Vector3(0f, -0.34f, 0f), new Vector3(0.65f, 0.07f, 0.7f), matBlack, withCollider: false);

            // Door Pivot on Front-Left Edge (+X front, -Z hinge), swings OUTWARD (+105° around Y)
            GameObject safeDoorPivot = new GameObject("SafeDoorPivot");
            safeDoorPivot.transform.SetParent(safeBox.transform, false);
            safeDoorPivot.transform.localPosition = new Vector3(0.32f, 0f, -0.31f);
            CreateBox("SafeDoorMesh", safeDoorPivot.transform, new Vector3(0f, 0f, 0.31f), new Vector3(0.06f, 0.66f, 0.62f), matMetal, withCollider: false);
            CreateBox("SafeKeypadVisual", safeDoorPivot.transform, new Vector3(0.04f, 0.08f, 0.44f), new Vector3(0.03f, 0.22f, 0.18f), matGreen, withCollider: false);
            CreateBox("SafeHandle", safeDoorPivot.transform, new Vector3(0.05f, -0.05f, 0.54f), new Vector3(0.04f, 0.14f, 0.03f), matRoadLine, withCollider: false);

            AudioSource safeAudio = safeBox.AddComponent<AudioSource>();
            safeAudio.spatialBlend = 0.7f;
            SafeBoxInteractable safeComp = safeBox.AddComponent<SafeBoxInteractable>();
            SerializedObject sbSO = new SerializedObject(safeComp);
            sbSO.FindProperty("correctPasscode").stringValue = "4829";
            sbSO.FindProperty("safeDoorPivot").objectReferenceValue = safeDoorPivot.transform;
            sbSO.FindProperty("openDoorEuler").vector3Value = new Vector3(0f, 105f, 0f);
            sbSO.FindProperty("audioSource").objectReferenceValue = safeAudio;
            sbSO.FindProperty("unlockClip").objectReferenceValue = audioPack.keyUnlock;
            sbSO.FindProperty("wrongCodeClip").objectReferenceValue = audioPack.lockedRattle;
            sbSO.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(lockedTarget.OnUnlockedEvent, questTrigger.CompleteTargetQuest);
            EditorUtility.SetDirty(lockedTarget);
            EditorUtility.SetDirty(locker);

            // Barrier Gate
            GameObject gateRoot = new GameObject("BarrierGate");
            gateRoot.transform.SetParent(parent);
            gateRoot.transform.position = new Vector3(-2.7f, 0f, 1.8f);
            CreateBox("Gate_Post", gateRoot.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.35f, 1.2f, 0.35f), matMetal);
            CreatePrimitiveChild("Gate_TopBeacon", PrimitiveType.Cylinder, gateRoot.transform, new Vector3(0f, 1.28f, 0f), new Vector3(0.16f, 0.08f, 0.16f), matRedGlow);

            GameObject armPivot = new GameObject("BarrierArmPivot");
            armPivot.transform.SetParent(gateRoot.transform);
            armPivot.transform.localPosition = new Vector3(0f, 1.05f, 0f);

            // Barrier Arm segments (White-Red Cylinder)
            for (int i = 0; i < 6; i++)
            {
                GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                seg.name = $"ArmSegment_{i}";
                seg.transform.SetParent(armPivot.transform);
                seg.transform.localPosition = new Vector3(0.55f + i * 0.9f, 0f, 0f);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                seg.transform.localScale = new Vector3(0.1f, 0.45f, 0.1f);
                seg.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? matRed : matWhite;
                Object.DestroyImmediate(seg.GetComponent<Collider>());
            }

            AudioSource gateAudio = gateRoot.AddComponent<AudioSource>();
            gateAudio.spatialBlend = 0.85f;
            gateAudio.maxDistance = 16f;
            GateController gateController = gateRoot.AddComponent<GateController>();
            SerializedObject gcSO = new SerializedObject(gateController);
            gcSO.FindProperty("vehicleSpawner").objectReferenceValue = vehicleSpawner;
            gcSO.FindProperty("exitPoint").objectReferenceValue = exitPoint;
            gcSO.FindProperty("returnPoint").objectReferenceValue = returnPoint;
            gcSO.FindProperty("reverseStopPoint").objectReferenceValue = reverseStopPoint;
            if (turnaroundLoopPoints != null)
            {
                SerializedProperty loopProp = gcSO.FindProperty("turnaroundLoopPoints");
                loopProp.ClearArray();
                for (int i = 0; i < turnaroundLoopPoints.Length; i++)
                {
                    loopProp.InsertArrayElementAtIndex(i);
                    loopProp.GetArrayElementAtIndex(i).objectReferenceValue = turnaroundLoopPoints[i];
                }
            }
            gcSO.FindProperty("barrierArm").objectReferenceValue = armPivot.transform;
            gcSO.FindProperty("openLocalEuler").vector3Value = new Vector3(0f, 0f, 80f);
            gcSO.FindProperty("barrierTransitionDuration").floatValue = 2.25f;
            gcSO.FindProperty("audioSource").objectReferenceValue = gateAudio;
            gcSO.FindProperty("gateMoveClip").objectReferenceValue = audioPack.gateMotor;
            gcSO.FindProperty("denyBuzzClip").objectReferenceValue = audioPack.lockedRattle;
            gcSO.ApplyModifiedPropertiesWithoutUndo();

            // Barrier Control Panel with Allow (Green) & Deny (Red) Buttons
            GameObject panelStand = CreateBox("BarrierControlPanel", booth, new Vector3(-3.35f, 0.55f, 1.55f), new Vector3(0.45f, 1.1f, 0.6f), matMetal);
            GameObject allowBtn = CreateBox("Button_Allow", panelStand.transform, new Vector3(0f, 0.56f, -0.22f), new Vector3(0.3f, 0.15f, 0.25f), matGreen);
            GateButton allowComp = allowBtn.AddComponent<GateButton>();
            SerializedObject abSO = new SerializedObject(allowComp);
            abSO.FindProperty("buttonType").enumValueIndex = (int)GateButtonType.Allow;
            abSO.FindProperty("gateController").objectReferenceValue = gateController;
            abSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject denyBtn = CreateBox("Button_Deny", panelStand.transform, new Vector3(0f, 0.56f, 0.22f), new Vector3(0.3f, 0.15f, 0.25f), matRed);
            GateButton denyComp = denyBtn.AddComponent<GateButton>();
            SerializedObject dbSO = new SerializedObject(denyComp);
            dbSO.FindProperty("buttonType").enumValueIndex = (int)GateButtonType.Deny;
            dbSO.FindProperty("gateController").objectReferenceValue = gateController;
            dbSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddDeskEntry(
            SerializedProperty listProp,
            int index,
            string label,
            Transform spawnPoint,
            GameObject prefab,
            DocumentDataSO docOverride,
            bool spawnOnStart)
        {
            listProp.InsertArrayElementAtIndex(index);
            SerializedProperty el = listProp.GetArrayElementAtIndex(index);
            el.FindPropertyRelative("label").stringValue = label;
            el.FindPropertyRelative("spawnPoint").objectReferenceValue = spawnPoint;
            el.FindPropertyRelative("itemPrefab").objectReferenceValue = prefab;
            el.FindPropertyRelative("overrideDocumentData").objectReferenceValue = docOverride;
            el.FindPropertyRelative("spawnOnStart").boolValue = spawnOnStart;
        }

        private static void CreatePlayer(
            GreyboxAudioSynthesizer.GeneratedAudioPack audioPack,
            ItemDataSO flashlightData,
            ItemDataSO keyData,
            ItemDataSO eliminatorData,
            out FirstPersonController fps,
            out EquipmentManager equipmentManager,
            out ItemInspectorController itemInspector)
        {
            GameObject player = new GameObject("Player");
            player.transform.position = new Vector3(-4.6f, 1.05f, -0.8f);
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;

            fps = player.AddComponent<FirstPersonController>();
            equipmentManager = player.AddComponent<EquipmentManager>();
            itemInspector = player.AddComponent<ItemInspectorController>();

            // Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(player.transform);
            camObj.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            camObj.transform.localRotation = Quaternion.identity;

            Camera cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            UniversalAdditionalCameraData urpCam = camObj.GetComponent<UniversalAdditionalCameraData>();
            if (urpCam == null)
            {
                urpCam = camObj.AddComponent<UniversalAdditionalCameraData>();
            }
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<CameraShake>();

            // 360° Inspect Center Anchor & Light under Main Camera
            GameObject inspectAnchor = new GameObject("InspectCenterAnchor");
            inspectAnchor.transform.SetParent(camObj.transform);
            inspectAnchor.transform.localPosition = new Vector3(0f, 0f, 0.52f);
            inspectAnchor.transform.localRotation = Quaternion.identity;

            GameObject inspectLightObj = new GameObject("InspectLight");
            inspectLightObj.transform.SetParent(camObj.transform);
            inspectLightObj.transform.localPosition = new Vector3(0f, 0.15f, 0.1f);
            Light inspLight = inspectLightObj.AddComponent<Light>();
            inspLight.type = LightType.Point;
            inspLight.range = 1.2f;
            inspLight.intensity = 0.45f;
            inspLight.color = new Color(1f, 0.95f, 0.86f);
            inspLight.enabled = false;

            SerializedObject inspSO = new SerializedObject(itemInspector);
            inspSO.FindProperty("playerController").objectReferenceValue = fps;
            inspSO.FindProperty("equipmentManager").objectReferenceValue = equipmentManager;
            inspSO.FindProperty("inspectCenterAnchor").objectReferenceValue = inspectAnchor.transform;
            inspSO.FindProperty("inspectLight").objectReferenceValue = inspLight;
            inspSO.ApplyModifiedPropertiesWithoutUndo();

            // Right Hand Anchor
            GameObject handAnchor = new GameObject("RightHandAnchor");
            handAnchor.transform.SetParent(camObj.transform);
            handAnchor.transform.localPosition = new Vector3(0.32f, -0.25f, 0.5f);
            handAnchor.transform.localRotation = Quaternion.identity;

            // Slot 0: Detailed Tactical Flashlight (Root scale = 1,1,1 for clean 360° Inspect)
            GameObject flashObj = new GameObject("Equip_Flashlight");
            flashObj.transform.SetParent(handAnchor.transform, false);
            flashObj.transform.localPosition = Vector3.zero;
            flashObj.transform.localRotation = Quaternion.identity;
            flashObj.transform.localScale = Vector3.one;

            GameObject flBarrel = CreatePrimitiveChildReturn("BarrelGrip", PrimitiveType.Cylinder, flashObj.transform, new Vector3(0f, 0f, -0.01f), new Vector3(0.052f, 0.11f, 0.052f), matBlack);
            flBarrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            GameObject flRing1 = CreatePrimitiveChildReturn("GripRing_1", PrimitiveType.Cylinder, flashObj.transform, new Vector3(0f, 0f, -0.05f), new Vector3(0.056f, 0.012f, 0.056f), matMetal);
            flRing1.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            GameObject flRing2 = CreatePrimitiveChildReturn("GripRing_2", PrimitiveType.Cylinder, flashObj.transform, new Vector3(0f, 0f, 0.03f), new Vector3(0.056f, 0.012f, 0.056f), matMetal);
            flRing2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            GameObject flBezel = CreatePrimitiveChildReturn("BezelHead", PrimitiveType.Cylinder, flashObj.transform, new Vector3(0f, 0f, 0.122f), new Vector3(0.076f, 0.032f, 0.076f), matMetal);
            flBezel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            GameObject flLens = CreatePrimitiveChildReturn("GlowingLens", PrimitiveType.Cylinder, flashObj.transform, new Vector3(0f, 0f, 0.153f), new Vector3(0.064f, 0.004f, 0.064f), matHeadlightGlow);
            flLens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateBox("PowerButton", flashObj.transform, new Vector3(0f, 0.028f, 0.055f), new Vector3(0.014f, 0.008f, 0.022f), matRed, withCollider: false);
            CreateBox("ClueNameplate", flashObj.transform, new Vector3(0f, -0.026f, -0.015f), new Vector3(0.042f, 0.004f, 0.075f), matMetal, withCollider: false);

            GameObject flashLightChild = new GameObject("SpotLight");
            flashLightChild.transform.SetParent(flashObj.transform, false);
            flashLightChild.transform.localPosition = new Vector3(0f, 0f, 0.165f);
            flashLightChild.transform.localRotation = Quaternion.identity;
            Light spot = flashLightChild.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.intensity = 23.4f;
            spot.range = 24f;
            spot.spotAngle = 58f;
            spot.innerSpotAngle = 24f;
            spot.color = new Color(0.93f, 0.97f, 1.0f);

            // Volumetric Fog Light Shaft attached to Detective Flashlight
            GameObject flashVolBeam = CreateVolumetricBeamChild(
                "VolumetricBeam",
                flashLightChild.transform,
                Vector3.zero,
                Quaternion.identity,
                new Vector3(3.1f, 3.1f, 8.8f),
                matVolumetricCool
            );

            AudioSource flashAudio = flashObj.AddComponent<AudioSource>();
            FlashlightItem flashItem = flashObj.AddComponent<FlashlightItem>();
            WireEquipmentItemData(flashItem, flashlightData);
            SerializedObject flSO = new SerializedObject(flashItem);
            flSO.FindProperty("spotLight").objectReferenceValue = spot;
            flSO.FindProperty("volumetricBeamTransform").objectReferenceValue = flashVolBeam.transform;
            flSO.FindProperty("lensGlowRenderer").objectReferenceValue = flLens.GetComponent<Renderer>();
            flSO.FindProperty("audioSource").objectReferenceValue = flashAudio;
            flSO.FindProperty("toggleClip").objectReferenceValue = audioPack.flashlightClick;
            flSO.ApplyModifiedPropertiesWithoutUndo();
            Attach3DHiddenSafeClue(flashObj.transform, "SafeClue_Flashlight", "CODE [1/3]\n4 8 - -", new Vector3(0f, -0.029f, -0.015f), Quaternion.Euler(-90f, 0f, 0f), new Color(1f, 0.92f, 0.2f));

            // Slot 1: Detailed Brass Security Key (Bow Handle + Collar + Shaft + 3 Key Teeth)
            GameObject keyObj = new GameObject("Equip_Key");
            keyObj.transform.SetParent(handAnchor.transform, false);
            keyObj.transform.localPosition = Vector3.zero;
            keyObj.transform.localRotation = Quaternion.identity;
            keyObj.transform.localScale = Vector3.one;

            CreateBox("KeyBowPlate", keyObj.transform, new Vector3(0f, 0f, -0.055f), new Vector3(0.062f, 0.012f, 0.056f), matRoadLine, withCollider: false);
            CreateBox("KeyBowHoleAccent", keyObj.transform, new Vector3(0f, 0.0065f, -0.068f), new Vector3(0.028f, 0.002f, 0.016f), matBlack, withCollider: false);
            GameObject keyShaft = CreatePrimitiveChildReturn("KeyShaft", PrimitiveType.Cylinder, keyObj.transform, new Vector3(0f, 0f, 0.032f), new Vector3(0.014f, 0.068f, 0.014f), matRoadLine);
            keyShaft.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            GameObject keyCollar = CreatePrimitiveChildReturn("KeyCollar", PrimitiveType.Cylinder, keyObj.transform, new Vector3(0f, 0f, -0.018f), new Vector3(0.024f, 0.008f, 0.024f), matChrome);
            keyCollar.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateBox("KeyTooth_1", keyObj.transform, new Vector3(0f, -0.016f, 0.052f), new Vector3(0.008f, 0.022f, 0.012f), matRoadLine, withCollider: false);
            CreateBox("KeyTooth_2", keyObj.transform, new Vector3(0f, -0.013f, 0.070f), new Vector3(0.008f, 0.016f, 0.010f), matRoadLine, withCollider: false);
            CreateBox("KeyTooth_3", keyObj.transform, new Vector3(0f, -0.018f, 0.088f), new Vector3(0.008f, 0.026f, 0.012f), matRoadLine, withCollider: false);

            AudioSource keyAudio = keyObj.AddComponent<AudioSource>();
            KeyItem keyItem = keyObj.AddComponent<KeyItem>();
            WireEquipmentItemData(keyItem, keyData);
            SerializedObject kSO = new SerializedObject(keyItem);
            kSO.FindProperty("audioSource").objectReferenceValue = keyAudio;
            kSO.FindProperty("useClip").objectReferenceValue = audioPack.keyUnlock;
            kSO.FindProperty("failClip").objectReferenceValue = audioPack.lockedRattle;
            kSO.ApplyModifiedPropertiesWithoutUndo();
            Attach3DHiddenSafeClue(keyObj.transform, "SafeClue_Key", "CODE [2/3]\n- - 2 -", new Vector3(0f, -0.007f, -0.055f), Quaternion.Euler(-90f, 0f, 0f), Color.black);

            // Slot 2: Detailed High-Voltage Anomaly Eliminator (Sci-Fi Pistol + Glowing Energy Coils)
            GameObject elimObj = new GameObject("Equip_Eliminator");
            elimObj.transform.SetParent(handAnchor.transform, false);
            elimObj.transform.localPosition = Vector3.zero;
            elimObj.transform.localRotation = Quaternion.identity;
            elimObj.transform.localScale = Vector3.one;

            CreateBox("ReceiverBody", elimObj.transform, new Vector3(0f, 0.012f, 0.02f), new Vector3(0.068f, 0.078f, 0.24f), matMetal, withCollider: false);
            CreateBox("UpperCrimsonShroud", elimObj.transform, new Vector3(0f, 0.048f, 0.015f), new Vector3(0.056f, 0.022f, 0.22f), matRed, withCollider: false);
            GameObject pistolGrip = CreateBox("PistolGrip", elimObj.transform, new Vector3(0f, -0.052f, -0.058f), new Vector3(0.046f, 0.095f, 0.052f), matBlack, withCollider: false);
            pistolGrip.transform.localRotation = Quaternion.Euler(16f, 0f, 0f);
            CreateBox("PlasmaCoil_1", elimObj.transform, new Vector3(0f, 0.018f, 0.045f), new Vector3(0.074f, 0.042f, 0.014f), matCoolSignGlow, withCollider: false);
            CreateBox("PlasmaCoil_2", elimObj.transform, new Vector3(0f, 0.018f, 0.085f), new Vector3(0.074f, 0.042f, 0.014f), matCoolSignGlow, withCollider: false);
            CreateBox("PlasmaCoil_3", elimObj.transform, new Vector3(0f, 0.018f, 0.125f), new Vector3(0.074f, 0.042f, 0.014f), matRedGlow, withCollider: false);
            CreateBox("MuzzleProng_L", elimObj.transform, new Vector3(-0.022f, 0.012f, 0.165f), new Vector3(0.014f, 0.024f, 0.06f), matChrome, withCollider: false);
            CreateBox("MuzzleProng_R", elimObj.transform, new Vector3(0.022f, 0.012f, 0.165f), new Vector3(0.014f, 0.024f, 0.06f), matChrome, withCollider: false);
            CreateBox("RearIronSight", elimObj.transform, new Vector3(0f, 0.066f, -0.075f), new Vector3(0.036f, 0.014f, 0.016f), matBlack, withCollider: false);

            GameObject pfxObj = new GameObject("FireParticle");
            pfxObj.transform.SetParent(elimObj.transform, false);
            pfxObj.transform.localPosition = new Vector3(0f, 0.012f, 0.195f);
            ParticleSystem ps = pfxObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.4f;
            main.startLifetime = 0.35f;
            main.startSpeed = 4.5f;
            main.startSize = 0.14f;
            main.startColor = new Color(0.45f, 0.9f, 1f, 0.9f);
            var psRend = pfxObj.GetComponent<ParticleSystemRenderer>();
            if (psRend != null && matParticleSoftGlow != null)
            {
                psRend.sharedMaterial = matParticleSoftGlow;
            }

            AudioSource elimAudio = elimObj.AddComponent<AudioSource>();
            EliminatorItem elimItem = elimObj.AddComponent<EliminatorItem>();
            WireEquipmentItemData(elimItem, eliminatorData);
            SerializedObject elSO = new SerializedObject(elimItem);
            elSO.FindProperty("fireParticle").objectReferenceValue = ps;
            elSO.FindProperty("audioSource").objectReferenceValue = elimAudio;
            elSO.FindProperty("fireClip").objectReferenceValue = audioPack.eliminatorFire;
            elSO.FindProperty("eliminateClip").objectReferenceValue = audioPack.eliminatorPurge;
            elSO.ApplyModifiedPropertiesWithoutUndo();
            Attach3DHiddenSafeClue(elimObj.transform, "SafeClue_Eliminator", "CODE [3/3]: - - - 9\n(SAFE: 4829)", new Vector3(0f, -0.029f, 0.035f), Quaternion.Euler(-90f, 0f, 0f), Color.white);

            // Wire FirstPersonController & EquipmentManager
            SerializedObject fpsSO = new SerializedObject(fps);
            fpsSO.FindProperty("playerCamera").objectReferenceValue = camObj.transform;
            fpsSO.FindProperty("equipmentManager").objectReferenceValue = equipmentManager;
            fpsSO.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject eqSO = new SerializedObject(equipmentManager);
            eqSO.FindProperty("rightHandAnchor").objectReferenceValue = handAnchor.transform;
            eqSO.FindProperty("playerCamera").objectReferenceValue = camObj.transform;
            eqSO.FindProperty("startingSlotIndex").intValue = -1;
            eqSO.FindProperty("startEmptyHanded").boolValue = true;
            SerializedProperty slotsProp = eqSO.FindProperty("slots");
            slotsProp.ClearArray();
            AddEquipmentSlot(slotsProp, 0, "1: Flashlight", flashItem, true);
            AddEquipmentSlot(slotsProp, 1, "2: Key", keyItem, true);
            AddEquipmentSlot(slotsProp, 2, "3: Eliminator", elimItem, true);
            eqSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Attach3DHiddenSafeClue(Transform parent, string name, string clueText, Vector3 localPos, Quaternion localRot, Color textColor)
        {
            GameObject txtObj = new GameObject(name);
            txtObj.transform.SetParent(parent, false);
            txtObj.transform.localPosition = localPos;
            txtObj.transform.localRotation = localRot;

            // ชดเชย Non-uniform scale ของตัวโมเดลอุปกรณ์เพื่อไม่ให้ตัวอักษรบี้หรือยืด
            Vector3 ps = parent.localScale;
            float invX = ps.x > 0.0001f ? 0.01f / ps.x : 0.1f;
            float invY = ps.z > 0.0001f ? 0.01f / ps.z : 0.1f;
            float invZ = ps.y > 0.0001f ? 0.01f / ps.y : 0.1f;
            txtObj.transform.localScale = new Vector3(invX, invY, invZ);

            TextMeshPro tmp = txtObj.AddComponent<TextMeshPro>();
            tmp.text = clueText;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 2f;
            tmp.fontSizeMax = 12f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = textColor;
            tmp.rectTransform.sizeDelta = new Vector2(5.5f, 3.5f);
        }

        private static void WireEquipmentItemData(EquipmentItemBase item, ItemDataSO data)
        {
            SerializedObject so = new SerializedObject(item);
            so.FindProperty("itemData").objectReferenceValue = data;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddEquipmentSlot(SerializedProperty slotsProp, int index, string label, EquipmentItemBase item, bool unlocked)
        {
            slotsProp.InsertArrayElementAtIndex(index);
            SerializedProperty el = slotsProp.GetArrayElementAtIndex(index);
            el.FindPropertyRelative("slotLabel").stringValue = label;
            el.FindPropertyRelative("itemInstance").objectReferenceValue = item;
            el.FindPropertyRelative("unlocked").boolValue = unlocked;
        }

        private static void WireManagerReferences(
            TimeWaveManager timeWaveManager,
            AIPartnerManager aiPartnerManager,
            DeskItemSpawner deskSpawner,
            EquipmentManager equipmentManager,
            VehicleSpawner vehicleSpawner,
            ResidentDatabase residentDatabase,
            GameSettingsManager settingsManager,
            FirstPersonController playerController,
            DocumentDataSO residentListDoc,
            QuestDataSO mainQuest,
            List<QuestDataSO> sideQuests)
        {
            SerializedObject aiSO = new SerializedObject(aiPartnerManager);
            aiSO.FindProperty("mainQuest").objectReferenceValue = mainQuest;
            SerializedProperty sqList = aiSO.FindProperty("sideQuests");
            sqList.ClearArray();
            for (int i = 0; i < sideQuests.Count; i++)
            {
                sqList.InsertArrayElementAtIndex(i);
                sqList.GetArrayElementAtIndex(i).objectReferenceValue = sideQuests[i];
            }
            aiSO.FindProperty("timeWaveManager").objectReferenceValue = timeWaveManager;
            aiSO.FindProperty("deskItemSpawner").objectReferenceValue = deskSpawner;
            aiSO.FindProperty("equipmentManager").objectReferenceValue = equipmentManager;
            aiSO.FindProperty("vehicleSpawner").objectReferenceValue = vehicleSpawner;
            aiSO.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject rdSO = new SerializedObject(residentDatabase);
            rdSO.FindProperty("residentListDocument").objectReferenceValue = residentListDoc;
            rdSO.ApplyModifiedPropertiesWithoutUndo();

            if (settingsManager != null && playerController != null)
            {
                SerializedObject smSO = new SerializedObject(settingsManager);
                smSO.FindProperty("playerController").objectReferenceValue = playerController;
                if (playerController.PlayerCamera != null)
                {
                    smSO.FindProperty("mainCamera").objectReferenceValue = playerController.PlayerCamera.GetComponent<Camera>();
                }
                smSO.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CreateUICanvas(
            GreyboxAudioSynthesizer.GeneratedAudioPack audioPack,
            GameSettingsManager settingsManager,
            FirstPersonController playerController,
            EquipmentManager equipmentManager,
            ItemInspectorController itemInspector,
            TimeWaveManager timeWaveManager,
            AIPartnerManager aiPartnerManager,
            GameManager gameManager,
            EndingManager endingManager,
            JumpscareManager jumpscareManager,
            VehicleSpawner vehicleSpawner)
        {
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<InputSystemUIInputModule>();

            GameObject canvasObj = new GameObject("MainHUD_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasObj.AddComponent<GraphicRaycaster>();

            // 1. Tactical Crosshair & Interaction Prompt
            GameObject crossRing = CreatePanel(canvasObj.transform, "CrosshairShadow", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), new Color(0f, 0f, 0f, 0.55f));
            crossRing.GetComponent<Image>().raycastTarget = false;
            GameObject crossObj = new GameObject("CrosshairDot");
            crossObj.transform.SetParent(canvasObj.transform, false);
            Image crossImg = crossObj.AddComponent<Image>();
            crossImg.raycastTarget = false;
            crossImg.rectTransform.sizeDelta = new Vector2(6f, 6f);

            TMP_Text promptText = CreateTMP(canvasObj.transform, "InteractionPrompt", "", new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(580f, 42f), 21, TextAlignmentOptions.Center);
            promptText.fontStyle = FontStyles.Bold;
            CrosshairUI crosshairUI = canvasObj.AddComponent<CrosshairUI>();
            SerializedObject chSO = new SerializedObject(crosshairUI);
            chSO.FindProperty("playerController").objectReferenceValue = playerController;
            chSO.FindProperty("crosshairImage").objectReferenceValue = crossImg;
            chSO.FindProperty("interactionPromptText").objectReferenceValue = promptText;
            chSO.ApplyModifiedPropertiesWithoutUndo();

            // 2. Digital Clock Card (Top Right)
            GameObject clockCard = CreatePanel(canvasObj.transform, "ClockHUD_Card", new Vector2(1f, 1f), new Vector2(-148f, -64f), new Vector2(260f, 92f), new Color(0.04f, 0.06f, 0.09f, 0.78f));
            CreatePanel(clockCard.transform, "ClockTopAccent", new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(260f, 4f), new Color(0.35f, 0.82f, 1f, 0.9f));
            TMP_Text clockText = CreateTMP(clockCard.transform, "ClockText", "18:00", new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(232f, 46f), 34, TextAlignmentOptions.Right);
            clockText.fontStyle = FontStyles.Bold;
            TMP_Text waveText = CreateTMP(clockCard.transform, "WaveText", "WAVE 1", new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(232f, 30f), 17, TextAlignmentOptions.Right);
            waveText.color = new Color(1f, 0.84f, 0.35f, 1f);
            DigitalClockUI clockUI = canvasObj.AddComponent<DigitalClockUI>();
            SerializedObject clSO = new SerializedObject(clockUI);
            clSO.FindProperty("timeWaveManager").objectReferenceValue = timeWaveManager;
            clSO.FindProperty("clockText").objectReferenceValue = clockText;
            clSO.FindProperty("waveText").objectReferenceValue = waveText;
            clSO.ApplyModifiedPropertiesWithoutUndo();

            // 3. Tactical 3-Slot Equipment Hotbar & Inspector Hints (Bottom Center)
            string[] slotTitles = { "[1] FLASHLIGHT", "[2] CABINET KEY", "[3] ELIMINATOR" };
            Image[] slotBgs = new Image[3];
            Image[] slotAccents = new Image[3];
            GameObject[] hotbarSlotCards = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                float xPos = (i - 1) * 186f;
                GameObject slotCard = CreatePanel(canvasObj.transform, $"HotbarSlot_{i + 1}", new Vector2(0.5f, 0f), new Vector2(xPos, 86f), new Vector2(176f, 40f), new Color(0.08f, 0.10f, 0.14f, 0.82f));
                hotbarSlotCards[i] = slotCard;
                slotBgs[i] = slotCard.GetComponent<Image>();
                slotBgs[i].raycastTarget = false;

                GameObject acc = CreatePanel(slotCard.transform, "BottomAccent", new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(176f, 4f), new Color(0.28f, 0.32f, 0.38f, 0.5f));
                slotAccents[i] = acc.GetComponent<Image>();
                slotAccents[i].raycastTarget = false;

                TMP_Text sTxt = CreateTMP(slotCard.transform, "SlotLabel", slotTitles[i], new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(166f, 32f), 15, TextAlignmentOptions.Center);
                sTxt.fontStyle = FontStyles.Bold;
                sTxt.raycastTarget = false;
            }

            TMP_Text equipText = CreateTMP(canvasObj.transform, "ActiveEquipmentText", "Empty Hands", new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(760f, 32f), 20, TextAlignmentOptions.Center);
            TMP_Text inspectHint = CreateTMP(canvasObj.transform, "InspectControlsHint", "[1-3 / 0] Equip or Empty Hands  |  [G] Flourish  |  [F] 360° Inspect  |  [Q] Put Down Doc", new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(820f, 26f), 15, TextAlignmentOptions.Center);
            inspectHint.color = new Color(0.75f, 0.82f, 0.90f, 0.9f);
            EquipmentSlotUI equipUI = canvasObj.AddComponent<EquipmentSlotUI>();
            SerializedObject eqUiSO = new SerializedObject(equipUI);
            eqUiSO.FindProperty("equipmentManager").objectReferenceValue = equipmentManager;
            eqUiSO.FindProperty("activeItemNameText").objectReferenceValue = equipText;
            SerializedProperty bgArr = eqUiSO.FindProperty("slotBackgrounds");
            bgArr.ClearArray();
            SerializedProperty accArr = eqUiSO.FindProperty("slotAccentBars");
            accArr.ClearArray();
            for (int i = 0; i < 3; i++)
            {
                bgArr.InsertArrayElementAtIndex(i);
                bgArr.GetArrayElementAtIndex(i).objectReferenceValue = slotBgs[i];
                accArr.InsertArrayElementAtIndex(i);
                accArr.GetArrayElementAtIndex(i).objectReferenceValue = slotAccents[i];
            }
            eqUiSO.ApplyModifiedPropertiesWithoutUndo();

            if (itemInspector != null)
            {
                SerializedObject inspUiSO = new SerializedObject(itemInspector);
                inspUiSO.FindProperty("inspectHintText").objectReferenceValue = inspectHint;
                inspUiSO.ApplyModifiedPropertiesWithoutUndo();
            }

            // 4. AI Partner Quest HUD (Top Left - Tactical Backdrop + Non-overlapping layout)
            GameObject questBackdrop = CreatePanel(canvasObj.transform, "QuestHUD_Backdrop", new Vector2(0f, 1f), new Vector2(390f, -96f), new Vector2(756f, 168f), new Color(0.04f, 0.06f, 0.09f, 0.68f));
            questBackdrop.GetComponent<Image>().raycastTarget = false;
            GameObject qLeftBar = CreatePanel(questBackdrop.transform, "QuestLeftAccent", new Vector2(0f, 0.5f), new Vector2(2.5f, 0f), new Vector2(5f, 168f), new Color(1f, 0.82f, 0.22f, 0.9f));
            qLeftBar.GetComponent<Image>().raycastTarget = false;

            TMP_Text mainQText = CreateTMP(canvasObj.transform, "MainQuestText", "Main Quest...", new Vector2(0f, 1f), new Vector2(396f, -50f), new Vector2(730f, 75f), 19, TextAlignmentOptions.TopLeft);
            TMP_Text sideQText = CreateTMP(canvasObj.transform, "SideQuestText", "Side Quest...", new Vector2(0f, 1f), new Vector2(396f, -135f), new Vector2(730f, 85f), 17, TextAlignmentOptions.TopLeft);
            GameObject radioBanner = CreatePanel(canvasObj.transform, "RadioBanner", new Vector2(0.5f, 1f), new Vector2(120f, -55f), new Vector2(700f, 72f), new Color(0.04f, 0.07f, 0.11f, 0.92f));
            CreatePanel(radioBanner.transform, "RadioTopTrim", new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(700f, 4f), new Color(0.35f, 0.88f, 1f, 0.95f));
            TMP_Text radioText = CreateTMP(radioBanner.transform, "RadioText", "", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(676f, 60f), 19, TextAlignmentOptions.Center);
            AIPartnerUI aiUI = canvasObj.AddComponent<AIPartnerUI>();
            SerializedObject aiUiSO = new SerializedObject(aiUI);
            aiUiSO.FindProperty("aiPartnerManager").objectReferenceValue = aiPartnerManager;
            aiUiSO.FindProperty("mainQuestText").objectReferenceValue = mainQText;
            aiUiSO.FindProperty("sideQuestText").objectReferenceValue = sideQText;
            aiUiSO.FindProperty("radioBannerRoot").objectReferenceValue = radioBanner;
            aiUiSO.FindProperty("radioMessageText").objectReferenceValue = radioText;
            aiUiSO.ApplyModifiedPropertiesWithoutUndo();

            // 5. Document Viewer UI (Styled Folder Card Sized for 10 Resident Records + Profile Notes)
            GameObject docPanel = CreatePanel(canvasObj.transform, "DocumentPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 650f), new Color(0.08f, 0.09f, 0.12f, 0.98f));
            CreatePanel(docPanel.transform, "DocTopAccent", new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(820f, 8f), new Color(0.92f, 0.78f, 0.28f, 0.95f));
            CreatePanel(docPanel.transform, "DocPaperInset", new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(768f, 498f), new Color(0.13f, 0.14f, 0.18f, 0.95f));
            TMP_Text docTitle = CreateTMP(docPanel.transform, "DocTitle", "Document", new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(740f, 46f), 26, TextAlignmentOptions.Center);
            docTitle.fontStyle = FontStyles.Bold;
            TMP_Text docBody = CreateTMP(docPanel.transform, "DocBody", "", new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(740f, 476f), 16, TextAlignmentOptions.TopLeft);
            docBody.enableAutoSizing = true;
            docBody.fontSizeMin = 12f;
            docBody.fontSizeMax = 16.5f;
            Button docClose = CreateButton(docPanel.transform, "CloseDocBtn", "Close (ESC)", new Vector2(0f, -280f), new Vector2(200f, 44f));
            DocumentViewerUI docViewer = canvasObj.AddComponent<DocumentViewerUI>();
            SerializedObject dvSO = new SerializedObject(docViewer);
            dvSO.FindProperty("panelRoot").objectReferenceValue = docPanel;
            dvSO.FindProperty("titleText").objectReferenceValue = docTitle;
            dvSO.FindProperty("bodyText").objectReferenceValue = docBody;
            dvSO.FindProperty("closeButton").objectReferenceValue = docClose;
            dvSO.FindProperty("playerController").objectReferenceValue = playerController;
            dvSO.ApplyModifiedPropertiesWithoutUndo();

            // 6. Multi-Branch Cross-Examination Dialogue UI (Dynamic 2x2 Choice Grid + Previous Claim Memory)
            GameObject dlgPanel = CreatePanel(canvasObj.transform, "DialoguePanel", new Vector2(0.5f, 0f), new Vector2(0f, 224f), new Vector2(940f, 405f), new Color(0.05f, 0.07f, 0.105f, 0.97f));
            CreatePanel(dlgPanel.transform, "DialogueTopAccent", new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(940f, 6f), new Color(0.35f, 0.78f, 0.96f, 0.9f));

            TMP_Text npcName = CreateTMP(dlgPanel.transform, "NPCName", "NPC", new Vector2(0f, 1f), new Vector2(225f, -28f), new Vector2(390f, 34f), 24, TextAlignmentOptions.Left);
            npcName.fontStyle = FontStyles.Bold;
            npcName.color = new Color(1f, 0.86f, 0.38f, 1f);

            TMP_Text breadcrumbTxt = CreateTMP(dlgPanel.transform, "TopicBreadcrumb", "MAIN INTERROGATION TOPICS", new Vector2(1f, 1f), new Vector2(-265f, -28f), new Vector2(490f, 30f), 14, TextAlignmentOptions.Right);
            breadcrumbTxt.color = new Color(0.70f, 0.84f, 0.96f, 0.95f);

            TMP_Text prevClaimTxt = CreateTMP(dlgPanel.transform, "PreviousClaimMemory", "", new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(886f, 24f), 13.5f, TextAlignmentOptions.Left);

            CreatePanel(dlgPanel.transform, "SpeechBubbleInset", new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(896f, 92f), new Color(0.09f, 0.12f, 0.17f, 0.95f));
            TMP_Text dlgBody = CreateTMP(dlgPanel.transform, "DialogueBody", "...", new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(868f, 82f), 19, TextAlignmentOptions.TopLeft);
            dlgBody.enableAutoSizing = true;
            dlgBody.fontSizeMin = 14.5f;
            dlgBody.fontSizeMax = 19.5f;

            // Dynamic 2x2 Branching Interrogation Choice Container
            GameObject choiceGridObj = new GameObject("ChoiceButtonsGrid");
            choiceGridObj.transform.SetParent(dlgPanel.transform, false);
            RectTransform cgRT = choiceGridObj.AddComponent<RectTransform>();
            cgRT.anchorMin = new Vector2(0.5f, 0.5f);
            cgRT.anchorMax = new Vector2(0.5f, 0.5f);
            cgRT.anchoredPosition = new Vector2(0f, -22f);
            cgRT.sizeDelta = new Vector2(896f, 100f);
            GridLayoutGroup cgLayout = choiceGridObj.AddComponent<GridLayoutGroup>();
            cgLayout.cellSize = new Vector2(442f, 44f);
            cgLayout.spacing = new Vector2(12f, 10f);
            cgLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            cgLayout.constraintCount = 2;

            // Bottom Action Bar: All Topics | Take/Return Pass | End Talk
            Button btnBackTopics = CreateButton(dlgPanel.transform, "Btn_BackTopics", "<- All Topics", new Vector2(-310f, -162f), new Vector2(210f, 42f));
            Button btnPassAction = CreateButton(dlgPanel.transform, "Btn_PassAction", "Take Entry Pass", new Vector2(0f, -162f), new Vector2(250f, 42f));
            Button btnCloseDlg = CreateButton(dlgPanel.transform, "Btn_CloseDlg", "End Talk (ESC)", new Vector2(310f, -162f), new Vector2(210f, 42f));
            TMP_Text passBtnTxt = btnPassAction.GetComponentInChildren<TMP_Text>();

            DialogueUI dlgUI = canvasObj.AddComponent<DialogueUI>();
            AudioSource dlgAudio = dlgPanel.AddComponent<AudioSource>();
            SerializedObject dlSO = new SerializedObject(dlgUI);
            dlSO.FindProperty("panelRoot").objectReferenceValue = dlgPanel;
            dlSO.FindProperty("npcNameText").objectReferenceValue = npcName;
            dlSO.FindProperty("topicBreadcrumbText").objectReferenceValue = breadcrumbTxt;
            dlSO.FindProperty("previousClaimText").objectReferenceValue = prevClaimTxt;
            dlSO.FindProperty("dialogueText").objectReferenceValue = dlgBody;
            dlSO.FindProperty("choiceButtonsContainer").objectReferenceValue = choiceGridObj.transform;
            dlSO.FindProperty("backToTopicsButton").objectReferenceValue = btnBackTopics;
            dlSO.FindProperty("passActionButton").objectReferenceValue = btnPassAction;
            dlSO.FindProperty("passActionButtonText").objectReferenceValue = passBtnTxt;
            dlSO.FindProperty("closeButton").objectReferenceValue = btnCloseDlg;
            dlSO.FindProperty("playerController").objectReferenceValue = playerController;
            dlSO.FindProperty("audioSource").objectReferenceValue = dlgAudio;
            dlSO.FindProperty("uiClickClip").objectReferenceValue = audioPack.flashlightClick;
            dlSO.ApplyModifiedPropertiesWithoutUndo();

            // 7. Ending Panel (Spacious Card Layout with Divider & Stats Inset Box)
            GameObject endPanel = CreatePanel(canvasObj.transform, "EndingPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 560f), new Color(0.05f, 0.06f, 0.09f, 0.98f));
            CreatePanel(endPanel.transform, "TopAccentBar", new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(880f, 8f), new Color(0.85f, 0.68f, 0.2f, 0.9f));
            TMP_Text endTitle = CreateTMP(endPanel.transform, "EndingTitle", "SHIFT COMPLETE", new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(800f, 64f), 32, TextAlignmentOptions.Center);
            endTitle.fontStyle = FontStyles.Bold;
            CreatePanel(endPanel.transform, "HeaderDivider", new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(760f, 2f), new Color(1f, 1f, 1f, 0.15f));
            TMP_Text endDesc = CreateTMP(endPanel.transform, "EndingDesc", "", new Vector2(0.5f, 0.5f), new Vector2(0f, 95f), new Vector2(760f, 115f), 20, TextAlignmentOptions.Center);
            CreatePanel(endPanel.transform, "StatsInsetBg", new Vector2(0.5f, 0.5f), new Vector2(0f, -55f), new Vector2(740f, 155f), new Color(0.02f, 0.025f, 0.04f, 0.85f));
            TMP_Text endStats = CreateTMP(endPanel.transform, "EndingStats", "", new Vector2(0.5f, 0.5f), new Vector2(0f, -55f), new Vector2(720f, 145f), 19, TextAlignmentOptions.Center);
            Button restartBtn = CreateButton(endPanel.transform, "RestartBtn", "Restart Shift", new Vector2(-130f, -210f), new Vector2(230f, 50f));
            restartBtn.GetComponent<Image>().color = new Color(0.18f, 0.48f, 0.32f, 1f);
            Button endMainMenuBtn = CreateButton(endPanel.transform, "MainMenuBtn", "Main Menu", new Vector2(130f, -210f), new Vector2(230f, 50f));
            SerializedObject emSO = new SerializedObject(endingManager);
            emSO.FindProperty("gameManager").objectReferenceValue = gameManager;
            emSO.FindProperty("playerController").objectReferenceValue = playerController;
            emSO.FindProperty("endingPanelRoot").objectReferenceValue = endPanel;
            emSO.FindProperty("endingTitleText").objectReferenceValue = endTitle;
            emSO.FindProperty("endingDescriptionText").objectReferenceValue = endDesc;
            emSO.FindProperty("statsSummaryText").objectReferenceValue = endStats;
            emSO.FindProperty("restartButton").objectReferenceValue = restartBtn;
            emSO.FindProperty("mainMenuButton").objectReferenceValue = endMainMenuBtn;
            emSO.ApplyModifiedPropertiesWithoutUndo();

            // 7b. Hidden Developer Admin Panel (Toggle secretly with Shift + F1 / F8; no HUD hint shown) & Settings Hint (P / ESC)
            TMP_Text settingsHintTxt = CreateTMP(canvasObj.transform, "SettingsHintText", "[P / ESC] Settings", new Vector2(1f, 0f), new Vector2(-120f, 32f), new Vector2(240f, 28f), 16, TextAlignmentOptions.Right);

            GameObject adminPanel = CreatePanel(canvasObj.transform, "AdminPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 580f), new Color(0.06f, 0.08f, 0.11f, 0.96f));
            CreateTMP(adminPanel.transform, "AdminHeader", "NIGHT STAND - DEVELOPER ADMIN PANEL (SHIFT + F1)", new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(820f, 40f), 22, TextAlignmentOptions.Center);
            TMP_Text adminStatus = CreateTMP(adminPanel.transform, "AdminLiveStatus", "Loading...", new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(820f, 80f), 16, TextAlignmentOptions.TopLeft);

            GameObject gridObj = new GameObject("AdminButtonsGrid");
            gridObj.transform.SetParent(adminPanel.transform, false);
            RectTransform gridRT = gridObj.AddComponent<RectTransform>();
            gridRT.anchorMin = new Vector2(0.5f, 0.5f);
            gridRT.anchorMax = new Vector2(0.5f, 0.5f);
            gridRT.anchoredPosition = new Vector2(0f, -25f);
            gridRT.sizeDelta = new Vector2(820f, 340f);
            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(195f, 44f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;

            Button adminCloseBtn = CreateButton(adminPanel.transform, "Btn_CloseAdmin", "Close (Shift + F1)", new Vector2(0f, -250f), new Vector2(210f, 42f));

            AdminPanelUI adminUI = canvasObj.AddComponent<AdminPanelUI>();
            SerializedObject adSO = new SerializedObject(adminUI);
            adSO.FindProperty("panelRoot").objectReferenceValue = adminPanel;
            adSO.FindProperty("liveStatusText").objectReferenceValue = adminStatus;
            adSO.FindProperty("buttonContainer").objectReferenceValue = gridObj.transform;
            adSO.FindProperty("closeButton").objectReferenceValue = adminCloseBtn;
            adSO.FindProperty("playerController").objectReferenceValue = playerController;
            adSO.FindProperty("timeWaveManager").objectReferenceValue = timeWaveManager;
            adSO.FindProperty("vehicleSpawner").objectReferenceValue = vehicleSpawner;
            adSO.FindProperty("equipmentManager").objectReferenceValue = equipmentManager;
            adSO.FindProperty("aiPartnerManager").objectReferenceValue = aiPartnerManager;
            adSO.ApplyModifiedPropertiesWithoutUndo();

            // 7c. Safe Keypad UI (4-Digit Code: 4829)
            GameObject safePanel = CreatePanel(canvasObj.transform, "SafeKeypadPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380f, 500f), new Color(0.08f, 0.1f, 0.13f, 0.96f));
            CreateTMP(safePanel.transform, "SafeHeader", "BOOTH SAFE KEYPAD", new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(340f, 36f), 22, TextAlignmentOptions.Center);
            TMP_Text safeCodeTxt = CreateTMP(safePanel.transform, "SafeCodeDisplay", "_ _ _ _", new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(300f, 45f), 32, TextAlignmentOptions.Center);
            TMP_Text safeStatusTxt = CreateTMP(safePanel.transform, "SafeStatusText", "ENTER 4-DIGIT CODE", new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(340f, 28f), 15, TextAlignmentOptions.Center);

            GameObject safeGridObj = new GameObject("SafeKeypadGrid");
            safeGridObj.transform.SetParent(safePanel.transform, false);
            RectTransform safeGridRT = safeGridObj.AddComponent<RectTransform>();
            safeGridRT.anchorMin = new Vector2(0.5f, 0.5f);
            safeGridRT.anchorMax = new Vector2(0.5f, 0.5f);
            safeGridRT.anchoredPosition = new Vector2(0f, -20f);
            safeGridRT.sizeDelta = new Vector2(280f, 260f);
            GridLayoutGroup safeGrid = safeGridObj.AddComponent<GridLayoutGroup>();
            safeGrid.cellSize = new Vector2(82f, 54f);
            safeGrid.spacing = new Vector2(10f, 10f);
            safeGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            safeGrid.constraintCount = 3;

            Button safeCloseBtn = CreateButton(safePanel.transform, "Btn_CloseSafe", "Close (ESC)", new Vector2(0f, -210f), new Vector2(160f, 40f));
            SafeKeypadUI safeUI = canvasObj.AddComponent<SafeKeypadUI>();
            SerializedObject skSO = new SerializedObject(safeUI);
            skSO.FindProperty("panelRoot").objectReferenceValue = safePanel;
            skSO.FindProperty("displayCodeText").objectReferenceValue = safeCodeTxt;
            skSO.FindProperty("statusMessageText").objectReferenceValue = safeStatusTxt;
            skSO.FindProperty("keypadGridContainer").objectReferenceValue = safeGridObj.transform;
            skSO.FindProperty("closeButton").objectReferenceValue = safeCloseBtn;
            skSO.FindProperty("playerController").objectReferenceValue = playerController;
            skSO.ApplyModifiedPropertiesWithoutUndo();

            // 7c-2. Live 3D Title / Start Game Screen (MainMenuUI + Cinematic Title Camera)
            GameObject titleCamObj = new GameObject("TitleMenuCamera");
            titleCamObj.transform.position = new Vector3(3.6f, 2.45f, -9.4f);
            titleCamObj.transform.LookAt(new Vector3(-1.4f, 1.85f, 6.5f));
            Camera titleCam = titleCamObj.AddComponent<Camera>();
            titleCam.fieldOfView = 56f;
            titleCam.nearClipPlane = 0.1f;
            UniversalAdditionalCameraData titleUrpCam = titleCamObj.GetComponent<UniversalAdditionalCameraData>()
                                                        ?? titleCamObj.AddComponent<UniversalAdditionalCameraData>();
            titleUrpCam.renderPostProcessing = true;
            titleUrpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            GameObject titleScreenRoot = CreateFullScreenOverlay(canvasObj.transform, "TitleScreenPanel", new Color(0.01f, 0.015f, 0.03f, 0.24f));

            // Left Atmospheric Title Sidebar (Vertical stretch so it fills 16:9, 16:10, and itch.io embeds seamlessly)
            GameObject leftMenuCol = CreatePanel(titleScreenRoot.transform, "LeftTitleSidebar", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(570f, 0f), new Color(0.03f, 0.045f, 0.075f, 0.92f));
            RectTransform leftColRT = leftMenuCol.GetComponent<RectTransform>();
            leftColRT.anchorMin = new Vector2(0f, 0f);
            leftColRT.anchorMax = new Vector2(0f, 1f);
            leftColRT.pivot = new Vector2(0f, 0.5f);
            leftColRT.anchoredPosition = Vector2.zero;
            leftColRT.sizeDelta = new Vector2(570f, 0f);

            GameObject rightAccent = CreatePanel(leftMenuCol.transform, "SidebarRightAccent", new Vector2(1f, 0.5f), new Vector2(-2f, 0f), new Vector2(4f, 0f), new Color(1f, 0.80f, 0.25f, 0.88f));
            RectTransform rightAccRT = rightAccent.GetComponent<RectTransform>();
            rightAccRT.anchorMin = new Vector2(1f, 0f);
            rightAccRT.anchorMax = new Vector2(1f, 1f);
            rightAccRT.pivot = new Vector2(0.5f, 0.5f);
            rightAccRT.anchoredPosition = new Vector2(-2f, 0f);
            rightAccRT.sizeDelta = new Vector2(4f, 0f);

            TMP_Text divBadge = CreateTMP(leftMenuCol.transform, "DivisionBadge", "VILLAGE SECURITY DIVISION // SHIFT 18:00 - 06:00", new Vector2(0.5f, 1f), new Vector2(0f, -155f), new Vector2(470f, 28f), 14, TextAlignmentOptions.Left);
            divBadge.color = new Color(0.45f, 0.86f, 1f, 0.95f);
            divBadge.fontStyle = FontStyles.Bold;

            TMP_Text mainTitle = CreateTMP(leftMenuCol.transform, "GameTitleText", "NIGHT STAND", new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(470f, 82f), 64, TextAlignmentOptions.Left);
            mainTitle.fontStyle = FontStyles.Bold;
            mainTitle.color = new Color(1f, 0.96f, 0.88f, 1f);

            TMP_Text subTitle = CreateTMP(leftMenuCol.transform, "GameSubtitleText", "ANOMALY CHECKPOINT SIMULATION", new Vector2(0.5f, 1f), new Vector2(0f, -268f), new Vector2(470f, 32f), 18, TextAlignmentOptions.Left);
            subTitle.color = new Color(1f, 0.80f, 0.28f, 0.95f);
            subTitle.fontStyle = FontStyles.Bold;

            CreatePanel(leftMenuCol.transform, "TitleDivider", new Vector2(0.5f, 1f), new Vector2(0f, -296f), new Vector2(470f, 2f), new Color(1f, 1f, 1f, 0.15f));

            TMP_Text tagline = CreateTMP(
                leftMenuCol.transform,
                "TitleTagline",
                "Inspect incoming vehicles, cross-check the Resident List,\ninvestigate 360° back-stamps, and eliminate Anomalies before dawn.",
                new Vector2(0.5f, 1f),
                new Vector2(0f, -342f),
                new Vector2(470f, 64f),
                16,
                TextAlignmentOptions.TopLeft
            );
            tagline.color = new Color(0.78f, 0.84f, 0.92f, 0.92f);

            Button btnStartShift = CreateButton(leftMenuCol.transform, "Btn_StartNightShift", "START NIGHT SHIFT", new Vector2(-45f, 35f), new Vector2(380f, 56f));
            btnStartShift.GetComponent<Image>().color = new Color(0.16f, 0.52f, 0.34f, 1f);
            TMP_Text startLbl = btnStartShift.GetComponentInChildren<TMP_Text>();
            if (startLbl != null) { startLbl.fontSize = 21f; startLbl.fontStyle = FontStyles.Bold; }

            Button btnHowToPlay = CreateButton(leftMenuCol.transform, "Btn_HowToPlay", "HOW TO PLAY / MANUAL", new Vector2(-45f, -35f), new Vector2(380f, 50f));
            btnHowToPlay.GetComponent<Image>().color = new Color(0.16f, 0.22f, 0.30f, 1f);

            Button btnTitleSettings = CreateButton(leftMenuCol.transform, "Btn_TitleSettings", "SETTINGS", new Vector2(-45f, -100f), new Vector2(380f, 50f));
            btnTitleSettings.GetComponent<Image>().color = new Color(0.16f, 0.22f, 0.30f, 1f);

            Button btnTitleQuit = CreateButton(leftMenuCol.transform, "Btn_TitleQuit", "QUIT GAME", new Vector2(-45f, -165f), new Vector2(380f, 50f));
            btnTitleQuit.GetComponent<Image>().color = new Color(0.46f, 0.15f, 0.16f, 1f);

            TMP_Text footerTxt = CreateTMP(leftMenuCol.transform, "TitleFooterText", "Shift Hours: 18:00 - 06:00 (9 Mins)  |  Report to Booth at 17:30", new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(470f, 32f), 14, TextAlignmentOptions.Left);
            footerTxt.color = new Color(0.58f, 0.65f, 0.75f, 0.85f);

            // Right-Side Guard Field Manual Card (Toggled by HOW TO PLAY button)
            GameObject manualPanel = CreatePanel(titleScreenRoot.transform, "GuardManualPanel", new Vector2(0.5f, 0.5f), new Vector2(250f, 0f), new Vector2(760f, 620f), new Color(0.05f, 0.07f, 0.11f, 0.97f));
            CreatePanel(manualPanel.transform, "ManualTopAccent", new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(760f, 8f), new Color(1f, 0.80f, 0.25f, 0.95f));
            TMP_Text manHeader = CreateTMP(manualPanel.transform, "ManualHeader", "GUARD FIELD MANUAL & CHECKPOINT PROTOCOL", new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(700f, 42f), 23, TextAlignmentOptions.Center);
            manHeader.fontStyle = FontStyles.Bold;
            CreatePanel(manualPanel.transform, "ManualDivider", new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(690f, 2f), new Color(1f, 1f, 1f, 0.14f));

            string manualContent =
                "<b><color=#FFD166>1. SHIFT CLOCK-IN & CLOCK-OUT</color></b>\n" +
                "• Arrive at 17:30. At 18:00, press <b>[E]</b> twice at the <b>Terminal Box</b> to insert & retrieve your ID Card.\n" +
                "• Survive until 06:00 AM (Waves 1–3) and Clock Out at the Terminal Box to complete your shift.\n\n" +
                "<b><color=#66D9FF>2. CONTROLS & 360° CLUE INSPECTION</color></b>\n" +
                "• <b>[WASD + Shift]</b> Move / Sprint   |   <b>[E / Left Click]</b> Interact, Pick Up Doc, Talk to Driver\n" +
                "• <b>[1 / 2 / 3]</b> Equip Flashlight, Key, or Eliminator   |   <b>[Q]</b> Put Held Document Back on Desk\n" +
                "• <b>[G]</b> Quick Flourish   |   <b>[F]</b> 360° Clue Inspect (Check back-stamps for Fake Intel & Safe Code!)\n" +
                "• <b>[ESC / P]</b> Pause & Settings Menu\n\n" +
                "<b><color=#FF7B7B>3. THREE CHECKPOINT DECISIONS (CRITICAL)</color></b>\n" +
                "• <b>ALLOW (Green Button):</b> Valid Village Residents (Return their Entry Pass at window first!).\n" +
                "• <b>DENY (Red Button):</b> Innocent humans with expired/typo/unregistered passes. <i>NEVER shoot humans!</i>\n" +
                "• <b>ELIMINATE (Slot 3 Tool):</b> Anomalies (Fake Plate, Blood, Slime, Red Headlights, Stowaway, Doppelganger).";

            TMP_Text manBody = CreateTMP(manualPanel.transform, "ManualBodyText", manualContent, new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(690f, 440f), 17, TextAlignmentOptions.TopLeft);
            manBody.lineSpacing = 6f;
            Button btnCloseManual = CreateButton(manualPanel.transform, "Btn_CloseManual", "Got It (Close Manual)", new Vector2(0f, -262f), new Vector2(240f, 44f));
            manualPanel.SetActive(false);

            // 7d. Pause & Settings Menu Panel (Toggle with ESC or P)
            GameObject settingsPanel = CreatePanel(canvasObj.transform, "SettingsMenuPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 650f), new Color(0.05f, 0.065f, 0.095f, 0.98f));
            CreatePanel(settingsPanel.transform, "SettingsTopAccent", new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(840f, 8f), new Color(0.28f, 0.72f, 0.95f, 0.95f));
            TMP_Text setHeader = CreateTMP(settingsPanel.transform, "SettingsHeader", "GAME SETTINGS & PAUSE (ESC / P)", new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(780f, 40f), 25, TextAlignmentOptions.Center);
            setHeader.fontStyle = FontStyles.Bold;
            CreatePanel(settingsPanel.transform, "SettingsHeaderDivider", new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(760f, 2f), new Color(1f, 1f, 1f, 0.14f));

            GameObject rowsContainerObj = new GameObject("SettingsRowsContainer");
            rowsContainerObj.transform.SetParent(settingsPanel.transform, false);
            RectTransform rowsRT = rowsContainerObj.AddComponent<RectTransform>();
            rowsRT.anchorMin = new Vector2(0.5f, 0.5f);
            rowsRT.anchorMax = new Vector2(0.5f, 0.5f);
            rowsRT.anchoredPosition = new Vector2(0f, -6f);
            rowsRT.sizeDelta = new Vector2(780f, 470f);
            VerticalLayoutGroup vlg = rowsContainerObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 7f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            Button btnResume = CreateButton(settingsPanel.transform, "Btn_ResumeShift", "Resume Shift", new Vector2(-285f, -282f), new Vector2(175f, 44f));
            btnResume.GetComponent<Image>().color = new Color(0.16f, 0.48f, 0.3f, 1f);
            Button btnResetDefaults = CreateButton(settingsPanel.transform, "Btn_ResetDefaults", "Reset Defaults", new Vector2(-95f, -282f), new Vector2(175f, 44f));
            Button btnRestartShift = CreateButton(settingsPanel.transform, "Btn_RestartShift", "Restart Shift", new Vector2(95f, -282f), new Vector2(175f, 44f));
            btnRestartShift.GetComponent<Image>().color = new Color(0.52f, 0.36f, 0.14f, 1f);
            Button btnQuitGame = CreateButton(settingsPanel.transform, "Btn_QuitGame", "Quit Game", new Vector2(285f, -282f), new Vector2(175f, 44f));
            btnQuitGame.GetComponent<Image>().color = new Color(0.52f, 0.16f, 0.16f, 1f);

            AudioSource settingsUiAudio = settingsPanel.AddComponent<AudioSource>();
            settingsUiAudio.spatialBlend = 0f;
            SettingsMenuUI settingsUI = canvasObj.AddComponent<SettingsMenuUI>();
            SerializedObject stUiSO = new SerializedObject(settingsUI);
            stUiSO.FindProperty("panelRoot").objectReferenceValue = settingsPanel;
            stUiSO.FindProperty("settingsRowsContainer").objectReferenceValue = rowsContainerObj.transform;
            stUiSO.FindProperty("resumeButton").objectReferenceValue = btnResume;
            stUiSO.FindProperty("resetDefaultsButton").objectReferenceValue = btnResetDefaults;
            stUiSO.FindProperty("restartShiftButton").objectReferenceValue = btnRestartShift;
            stUiSO.FindProperty("quitGameButton").objectReferenceValue = btnQuitGame;
            stUiSO.FindProperty("settingsManager").objectReferenceValue = settingsManager;
            stUiSO.FindProperty("playerController").objectReferenceValue = playerController;
            stUiSO.FindProperty("itemInspector").objectReferenceValue = itemInspector;
            stUiSO.FindProperty("adminPanelUI").objectReferenceValue = adminUI;
            stUiSO.FindProperty("uiAudioSource").objectReferenceValue = settingsUiAudio;
            stUiSO.FindProperty("uiClickClip").objectReferenceValue = audioPack.flashlightClick;
            stUiSO.ApplyModifiedPropertiesWithoutUndo();

            // Wire MainMenuUI component on Canvas
            AudioSource mainMenuAudio = titleScreenRoot.AddComponent<AudioSource>();
            mainMenuAudio.spatialBlend = 0f;
            MainMenuUI mainMenuUI = canvasObj.AddComponent<MainMenuUI>();
            SerializedObject mmSO = new SerializedObject(mainMenuUI);
            mmSO.FindProperty("titleScreenRoot").objectReferenceValue = titleScreenRoot;
            mmSO.FindProperty("leftMenuColumn").objectReferenceValue = leftMenuCol;
            mmSO.FindProperty("manualPanelRoot").objectReferenceValue = manualPanel;
            mmSO.FindProperty("startShiftButton").objectReferenceValue = btnStartShift;
            mmSO.FindProperty("howToPlayButton").objectReferenceValue = btnHowToPlay;
            mmSO.FindProperty("closeManualButton").objectReferenceValue = btnCloseManual;
            mmSO.FindProperty("settingsButton").objectReferenceValue = btnTitleSettings;
            mmSO.FindProperty("quitButton").objectReferenceValue = btnTitleQuit;
            mmSO.FindProperty("titleCamera").objectReferenceValue = titleCam;
            if (playerController != null && playerController.PlayerCamera != null)
            {
                mmSO.FindProperty("playerMainCamera").objectReferenceValue = playerController.PlayerCamera.GetComponent<Camera>();
            }
            mmSO.FindProperty("playerController").objectReferenceValue = playerController;
            mmSO.FindProperty("timeWaveManager").objectReferenceValue = timeWaveManager;
            mmSO.FindProperty("aiPartnerManager").objectReferenceValue = aiPartnerManager;
            mmSO.FindProperty("settingsMenuUI").objectReferenceValue = settingsUI;
            mmSO.FindProperty("uiAudioSource").objectReferenceValue = mainMenuAudio;
            mmSO.FindProperty("buttonClickClip").objectReferenceValue = audioPack.flashlightClick;
            mmSO.FindProperty("startShiftClip").objectReferenceValue = audioPack.terminalBeep;

            GameObject[] hudObjs =
            {
                crossRing,
                crossObj,
                promptText.gameObject,
                clockCard,
                hotbarSlotCards[0],
                hotbarSlotCards[1],
                hotbarSlotCards[2],
                equipText.gameObject,
                inspectHint.gameObject,
                questBackdrop,
                mainQText.gameObject,
                sideQText.gameObject,
                settingsHintTxt.gameObject
            };
            SerializedProperty hudArrProp = mmSO.FindProperty("gameplayHudObjects");
            hudArrProp.ClearArray();
            for (int i = 0; i < hudObjs.Length; i++)
            {
                hudArrProp.InsertArrayElementAtIndex(i);
                hudArrProp.GetArrayElementAtIndex(i).objectReferenceValue = hudObjs[i];
            }
            mmSO.ApplyModifiedPropertiesWithoutUndo();

            // 8. Horror Flash & Screen Fader (Last in Canvas Hierarchy)
            GameObject flashObj = CreateFullScreenOverlay(canvasObj.transform, "HorrorFlashOverlay", new Color(0.65f, 0f, 0f, 1f));
            CanvasGroup flashCG = flashObj.AddComponent<CanvasGroup>();
            SerializedObject jsSO = new SerializedObject(jumpscareManager);
            jsSO.FindProperty("horrorFlashCanvasGroup").objectReferenceValue = flashCG;
            jsSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject faderObj = CreateFullScreenOverlay(canvasObj.transform, "ScreenFaderOverlay", Color.black);
            CanvasGroup faderCG = faderObj.AddComponent<CanvasGroup>();
            ScreenFaderUI fader = faderObj.AddComponent<ScreenFaderUI>();
            SerializedObject fdSO = new SerializedObject(fader);
            fdSO.FindProperty("fadeCanvasGroup").objectReferenceValue = faderCG;
            fdSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateGlowingWaypointVisual(
            string name,
            Transform parent,
            Vector3 localPos,
            float scaleMultiplier,
            bool spinAroundY,
            bool includePointLight = false)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localScale = Vector3.one * scaleMultiplier;

            // กรอบสี่เหลี่ยมข้าวหลามตัดเรืองแสง 4 เส้น (Diamond Frame)
            GameObject frameHolder = new GameObject("DiamondFrame");
            frameHolder.transform.SetParent(root.transform, false);
            frameHolder.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            float half = 0.14f;
            float thickness = 0.025f;
            float length = 0.28f;
            CreateBox("Bar_Top", frameHolder.transform, new Vector3(0f, half, 0f), new Vector3(length, thickness, thickness), matWaypoint, withCollider: false);
            CreateBox("Bar_Bottom", frameHolder.transform, new Vector3(0f, -half, 0f), new Vector3(length, thickness, thickness), matWaypoint, withCollider: false);
            CreateBox("Bar_Left", frameHolder.transform, new Vector3(-half, 0f, 0f), new Vector3(thickness, length, thickness), matWaypoint, withCollider: false);
            CreateBox("Bar_Right", frameHolder.transform, new Vector3(half, 0f, 0f), new Vector3(thickness, length, thickness), matWaypoint, withCollider: false);

            // แกนเพชรเรืองแสงตรงกลาง (Inner Core)
            GameObject core = CreateBox("InnerDiamond", frameHolder.transform, Vector3.zero, new Vector3(0.09f, 0.09f, 0.09f), matWaypoint, withCollider: false);
            core.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

            // เปิด PointLight เฉพาะจุดสำคัญในป้อม (เช่น Terminal) ไม่สร้างไฟซ้ำ 4 ดวงบนตัวรถเพื่อลดภาระ Per-Object Light Culling
            if (includePointLight)
            {
                GameObject lightObj = new GameObject("WaypointLight");
                lightObj.transform.SetParent(root.transform, false);
                Light wpLight = lightObj.AddComponent<Light>();
                wpLight.type = LightType.Point;
                wpLight.color = new Color(1f, 0.85f, 0.15f);
                wpLight.intensity = 2.4f;
                wpLight.range = 2.4f;
            }

            // เอฟเฟกต์ลอยขึ้น-ลงและหมุนเบาๆ
            WaypointBeaconEffect beacon = root.AddComponent<WaypointBeaconEffect>();
            SerializedObject bSO = new SerializedObject(beacon);
            bSO.FindProperty("spinAroundY").boolValue = spinAroundY;
            bSO.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }

        private static void CreateDetailedStreetLamp(
            string name,
            Transform parent,
            Vector3 baseWorldPos,
            float overhangDirX,
            float spotIntensity,
            float spotRange,
            bool castShadows,
            bool enableHorrorFlicker = false,
            float flickerSeed = 0f)
        {
            GameObject lampRoot = new GameObject(name);
            lampRoot.transform.SetParent(parent, false);
            lampRoot.transform.localPosition = baseWorldPos;

            // Concrete Pedestal + Tapered Metal Pole + Support Arm + Hood + Glowing Bulb
            CreateBox("PedestalBase", lampRoot.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.48f, 0.5f, 0.48f), matCurb);
            CreateBox("PedestalCollar", lampRoot.transform, new Vector3(0f, 0.56f, 0f), new Vector3(0.32f, 0.14f, 0.32f), matMetal, withCollider: false);
            CreatePrimitiveChild("LowerPole", PrimitiveType.Cylinder, lampRoot.transform, new Vector3(0f, 2.1f, 0f), new Vector3(0.18f, 1.5f, 0.18f), matMetal);
            CreatePrimitiveChild("UpperPole", PrimitiveType.Cylinder, lampRoot.transform, new Vector3(0f, 4.65f, 0f), new Vector3(0.13f, 1.35f, 0.13f), matMetal);

            float dir = Mathf.Sign(overhangDirX);
            CreateBox("OverhangArm", lampRoot.transform, new Vector3(dir * 0.72f, 5.92f, 0f), new Vector3(1.55f, 0.09f, 0.09f), matMetal, withCollider: false);

            GameObject strut = CreateBox("SupportStrut", lampRoot.transform, new Vector3(dir * 0.38f, 5.58f, 0f), new Vector3(0.85f, 0.06f, 0.06f), matMetal, withCollider: false);
            strut.transform.localRotation = Quaternion.Euler(0f, 0f, dir * 36f);

            CreateBox("LampHood", lampRoot.transform, new Vector3(dir * 1.42f, 5.88f, 0f), new Vector3(0.56f, 0.12f, 0.34f), matBlack, withCollider: false);
            GameObject bulbObj = CreateBox("GlowingBulb", lampRoot.transform, new Vector3(dir * 1.42f, 5.80f, 0f), new Vector3(0.42f, 0.07f, 0.24f), matWarmLampGlow, withCollider: false);

            // Downward Warm Sodium SpotLight angled slightly toward road center
            GameObject spotObj = new GameObject("Lamp_SpotLight");
            spotObj.transform.SetParent(lampRoot.transform, false);
            spotObj.transform.localPosition = new Vector3(dir * 1.42f, 5.72f, 0f);
            spotObj.transform.localRotation = Quaternion.Euler(78f, dir > 0f ? 90f : -90f, 0f);

            Light spot = spotObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(0.97f, 0.88f, 0.72f);
            spot.intensity = spotIntensity * StreetLampBrightnessMultiplier;
            spot.range = spotRange + 6.5f;
            spot.spotAngle = 98f;
            spot.innerSpotAngle = 50f;
            spot.shadows = castShadows ? LightShadows.Soft : LightShadows.None;

            // ม่านลำแสงสลัวทอดตัวลงมาจากโคมเสาไฟถนนในสายหมอกยามดึก
            CreateVolumetricBeamChild(
                "LampVolumetricShaft",
                spotObj.transform,
                new Vector3(0f, 0f, 0.05f),
                Quaternion.identity,
                new Vector3(5.2f, 5.2f, 5.7f),
                matVolumetricWarm
            );

            if (enableHorrorFlicker)
            {
                StreetLampFlicker flicker = lampRoot.AddComponent<StreetLampFlicker>();
                SerializedObject flkSO = new SerializedObject(flicker);
                flkSO.FindProperty("targetLight").objectReferenceValue = spot;
                flkSO.FindProperty("bulbRenderer").objectReferenceValue = bulbObj.GetComponent<Renderer>();
                flkSO.FindProperty("noiseSeedOffset").floatValue = flickerSeed;
                flkSO.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CreateVillageHouse(string name, Transform parent, Vector3 pos, float yawDeg, bool litUpperWindow)
        {
            GameObject house = new GameObject(name);
            house.transform.SetParent(parent, false);
            house.transform.localPosition = pos;
            house.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Two-story body + Foundation plinth (aligned cleanly in house local space)
            CreateBox("MainStructure", house.transform, new Vector3(0f, 2.6f, 0f), new Vector3(6.2f, 5.2f, 5.6f), matHouseWall, withCollider: false);
            CreateBox("FoundationPlinth", house.transform, new Vector3(0f, 0.14f, 0f), new Vector3(6.44f, 0.28f, 5.84f), matCurb, withCollider: false);

            // Solid Attic Gable Fillers & Eave Cornice (eliminates hollow gap between wall top and pitched roof)
            CreateBox("RoofEaveCornice", house.transform, new Vector3(0f, 5.18f, 0f), new Vector3(6.36f, 0.08f, 5.80f), matBoothWall, withCollider: false);
            CreateBox("GableWall_Tier1", house.transform, new Vector3(0f, 5.46f, 0f), new Vector3(4.2f, 0.50f, 5.56f), matHouseWall, withCollider: false);
            CreateBox("GableWall_Tier2", house.transform, new Vector3(0f, 5.95f, 0f), new Vector3(2.2f, 0.46f, 5.56f), matHouseWall, withCollider: false);
            CreateBox("GableWall_Peak", house.transform, new Vector3(0f, 6.33f, 0f), new Vector3(0.9f, 0.32f, 5.56f), matHouseWall, withCollider: false);

            // Symmetrical Pitched Gable Roof Slopes + Center Ridge Beam Cap + Chimney
            GameObject roofL = CreateBox("RoofSlope_L", house.transform, new Vector3(-1.76f, 5.92f, 0f), new Vector3(3.92f, 0.22f, 6.32f), matHouseRoof, withCollider: false);
            roofL.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
            GameObject roofR = CreateBox("RoofSlope_R", house.transform, new Vector3(1.76f, 5.92f, 0f), new Vector3(3.92f, 0.22f, 6.32f), matHouseRoof, withCollider: false);
            roofR.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
            CreateBox("RoofRidgeCap", house.transform, new Vector3(0f, 6.74f, 0f), new Vector3(0.38f, 0.22f, 6.36f), matHouseRoof, withCollider: false);
            CreateBox("Chimney", house.transform, new Vector3(1.75f, 6.35f, -1.2f), new Vector3(0.65f, 1.65f, 0.65f), matBoothWall, withCollider: false);

            // Front Door & Warm Lit Windows facing -Z toward checkpoint
            CreateBox("FrontDoor", house.transform, new Vector3(0f, 1.05f, -2.81f), new Vector3(0.95f, 2.05f, 0.06f), matDesk, withCollider: false);
            CreateBox("Window_GroundL", house.transform, new Vector3(-1.8f, 1.55f, -2.82f), new Vector3(1.1f, 1.1f, 0.05f), matWarmLampGlow, withCollider: false);
            CreateBox("Window_GroundR", house.transform, new Vector3(1.8f, 1.55f, -2.82f), new Vector3(1.1f, 1.1f, 0.05f), matBlack, withCollider: false);
            CreateBox("Window_UpperL", house.transform, new Vector3(-1.55f, 3.75f, -2.82f), new Vector3(1.1f, 1.0f, 0.05f), litUpperWindow ? matWarmLampGlow : matBlack, withCollider: false);
            CreateBox("Window_UpperR", house.transform, new Vector3(1.55f, 3.75f, -2.82f), new Vector3(1.1f, 1.0f, 0.05f), matWarmLampGlow, withCollider: false);
        }

        private static void CreateRollingGroundMist(
            string name,
            Transform parent,
            Vector3 pos,
            Vector3 boxScale,
            int maxParticles,
            float rateOverTime,
            float minSize,
            float maxSize,
            float alpha,
            Vector3 driftVelocity)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;

            ParticleSystem ps = obj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(11f, 18f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.24f);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.74f, 0.85f, 0.96f, alpha);
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = rateOverTime;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxScale;

            var velOverLife = ps.velocityOverLifetime;
            velOverLife.enabled = true;
            velOverLife.space = ParticleSystemSimulationSpace.World;
            velOverLife.x = new ParticleSystem.MinMaxCurve(driftVelocity.x * 0.6f, driftVelocity.x * 1.4f);
            velOverLife.y = new ParticleSystem.MinMaxCurve(-0.02f, driftVelocity.y + 0.03f);
            velOverLife.z = new ParticleSystem.MinMaxCurve(driftVelocity.z * 0.5f, driftVelocity.z * 1.5f);

            var rotOverLife = ps.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.z = new ParticleSystem.MinMaxCurve(-0.10f, 0.10f);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.22f),
                    new GradientAlphaKey(1f, 0.78f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            colorOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var psRend = obj.GetComponent<ParticleSystemRenderer>();
            if (psRend != null)
            {
                psRend.sharedMaterial = matRollingFogCloud != null ? matRollingFogCloud : matParticleSoftGlow;
                psRend.maxParticleSize = 0.55f;
            }
        }

        private static void CreateNightMistParticles(string name, Transform parent, Vector3 pos, Vector3 boxScale, int maxCount, float startSize)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;

            ParticleSystem ps = obj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.6f, startSize * 1.4f);
            main.startColor = new Color(0.85f, 0.88f, 0.95f, 0.22f);
            main.maxParticles = maxCount;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 12f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxScale;

            var psRend = obj.GetComponent<ParticleSystemRenderer>();
            if (psRend != null && matParticleSoftGlow != null)
            {
                psRend.sharedMaterial = matParticleSoftGlow;
            }
        }

        private static void CreateLampMothSwarm(string name, Transform parent, Vector3 pos)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;

            ParticleSystem ps = obj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.045f);
            main.startColor = new Color(1f, 0.88f, 0.58f, 0.65f);
            main.maxParticles = 18;

            var emission = ps.emission;
            emission.rateOverTime = 5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.65f;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.45f;
            noise.frequency = 1.8f;

            var psRend = obj.GetComponent<ParticleSystemRenderer>();
            if (psRend != null && matParticleSoftGlow != null)
            {
                psRend.sharedMaterial = matParticleSoftGlow;
            }
        }

        private static void CreateCoffeeMugAndProps(Transform booth, Vector3 localPos)
        {
            GameObject propGroup = new GameObject("Desk_CoffeeAndPenProps");
            propGroup.transform.SetParent(booth, false);
            propGroup.transform.localPosition = localPos;

            CreatePrimitiveChild("CoffeeMug", PrimitiveType.Cylinder, propGroup.transform, Vector3.zero, new Vector3(0.085f, 0.055f, 0.085f), matWhite);
            CreatePrimitiveChild("CoffeeLiquid", PrimitiveType.Cylinder, propGroup.transform, new Vector3(0f, 0.052f, 0f), new Vector3(0.072f, 0.005f, 0.072f), matTreeTrunk);
            CreateBox("MugHandle", propGroup.transform, new Vector3(0f, 0f, -0.052f), new Vector3(0.015f, 0.065f, 0.032f), matWhite, withCollider: false);
            CreatePrimitiveChild("PenCup", PrimitiveType.Cylinder, propGroup.transform, new Vector3(-0.14f, 0.01f, 0.08f), new Vector3(0.065f, 0.065f, 0.065f), matMetal);
            CreateBox("Pen_1", propGroup.transform, new Vector3(-0.14f, 0.08f, 0.07f), new Vector3(0.012f, 0.09f, 0.012f), matRed, withCollider: false);
            CreateBox("Pen_2", propGroup.transform, new Vector3(-0.13f, 0.08f, 0.09f), new Vector3(0.012f, 0.09f, 0.012f), matCoolSignGlow, withCollider: false);
        }

        private static void CreateGuardSwivelChair(Transform booth, Vector3 localPos)
        {
            GameObject chair = new GameObject("Booth_GuardSwivelChair");
            chair.transform.SetParent(booth, false);
            chair.transform.localPosition = localPos;
            chair.transform.localRotation = Quaternion.Euler(0f, 115f, 0f);

            CreateBox("BaseCross_1", chair.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.52f, 0.04f, 0.06f), matBlack, withCollider: false);
            CreateBox("BaseCross_2", chair.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.06f, 0.04f, 0.52f), matBlack, withCollider: false);
            CreatePrimitiveChild("GasCylinder", PrimitiveType.Cylinder, chair.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.07f, 0.20f, 0.07f), matChrome);
            CreateBox("SeatCushion", chair.transform, new Vector3(0f, 0.46f, 0f), new Vector3(0.48f, 0.08f, 0.48f), matFabricChair, withCollider: false);
            GameObject backrest = CreateBox("Backrest", chair.transform, new Vector3(0f, 0.78f, -0.22f), new Vector3(0.44f, 0.52f, 0.07f), matFabricChair, withCollider: false);
            backrest.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
        }

        private static void CreateWallFireExtinguisher(Transform booth, Vector3 localPos)
        {
            GameObject ext = new GameObject("Booth_FireExtinguisher");
            ext.transform.SetParent(booth, false);
            ext.transform.localPosition = localPos;

            CreatePrimitiveChild("Tank", PrimitiveType.Cylinder, ext.transform, Vector3.zero, new Vector3(0.16f, 0.26f, 0.16f), matRed);
            CreatePrimitiveChild("NeckValve", PrimitiveType.Cylinder, ext.transform, new Vector3(0f, 0.29f, 0f), new Vector3(0.06f, 0.05f, 0.06f), matChrome);
            CreateBox("HandleLever", ext.transform, new Vector3(0f, 0.34f, 0.04f), new Vector3(0.03f, 0.02f, 0.11f), matBlack, withCollider: false);
            CreateBox("Hose", ext.transform, new Vector3(0f, 0.10f, 0.09f), new Vector3(0.025f, 0.32f, 0.025f), matBlack, withCollider: false);
        }

        private static GameObject CreatePrimitiveChildReturn(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = localScale;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        private static void CreateWallLantern(string name, Transform parent, Vector3 localPos, float intensity, float range)
        {
            GameObject lantern = new GameObject(name);
            lantern.transform.SetParent(parent, false);
            lantern.transform.localPosition = localPos;

            CreateBox("LanternBracket", lantern.transform, new Vector3(0f, 0.14f, 0.08f), new Vector3(0.1f, 0.08f, 0.22f), matBlack, withCollider: false);
            CreateBox("LanternRoof", lantern.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.32f, 0.06f, 0.32f), matBlack, withCollider: false);
            CreateBox("LanternCore", lantern.transform, Vector3.zero, new Vector3(0.22f, 0.28f, 0.22f), matWarmLampGlow, withCollider: false);
            CreateBox("LanternBase", lantern.transform, new Vector3(0f, -0.16f, 0f), new Vector3(0.26f, 0.05f, 0.26f), matBlack, withCollider: false);

            GameObject ptObj = new GameObject("Lantern_PointLight");
            ptObj.transform.SetParent(lantern.transform, false);
            ptObj.transform.localPosition = new Vector3(0f, -0.05f, -0.08f);
            Light pt = ptObj.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1f, 0.76f, 0.42f);
            pt.intensity = intensity;
            pt.range = range;
        }

        private static void CreateDeskLamp(Transform parent, Vector3 localPos)
        {
            GameObject lamp = new GameObject("Booth_DeskLamp");
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = localPos;

            CreatePrimitiveChild("Base", PrimitiveType.Cylinder, lamp.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.18f, 0.02f, 0.18f), matBlack);
            GameObject stem = CreateBox("Neck", lamp.transform, new Vector3(0f, 0.18f, 0.04f), new Vector3(0.03f, 0.32f, 0.03f), matMetal, withCollider: false);
            stem.transform.localRotation = Quaternion.Euler(16f, 0f, 0f);
            CreateBox("Shade", lamp.transform, new Vector3(0f, 0.34f, 0.14f), new Vector3(0.16f, 0.08f, 0.22f), matMetal, withCollider: false);
            CreateBox("Bulb", lamp.transform, new Vector3(0f, 0.30f, 0.15f), new Vector3(0.11f, 0.03f, 0.14f), matWarmLampGlow, withCollider: false);

            GameObject dlObj = new GameObject("DeskLamp_SpotLight");
            dlObj.transform.SetParent(lamp.transform, false);
            dlObj.transform.localPosition = new Vector3(0f, 0.29f, 0.16f);
            dlObj.transform.localRotation = Quaternion.Euler(68f, 0f, 0f);
            Light dl = dlObj.AddComponent<Light>();
            dl.type = LightType.Spot;
            dl.color = new Color(1f, 0.86f, 0.62f);
            dl.intensity = 2.4f;
            dl.range = 2.6f;
            dl.spotAngle = 68f;
        }

        private static void CreatePerimeterFenceSection(string name, Transform parent, float centerX, float z, float width)
        {
            GameObject sec = new GameObject(name);
            sec.transform.SetParent(parent, false);
            sec.transform.localPosition = new Vector3(centerX, 0f, z);

            CreateBox("LowWall", sec.transform, new Vector3(0f, 0.55f, 0f), new Vector3(width, 1.1f, 0.45f), matBoothWall);
            CreateBox("WallCoping", sec.transform, new Vector3(0f, 1.14f, 0f), new Vector3(width + 0.1f, 0.1f, 0.55f), matCurb, withCollider: false);
            CreateBox("TopIronRail", sec.transform, new Vector3(0f, 2.35f, 0f), new Vector3(width, 0.07f, 0.07f), matBlack, withCollider: false);

            int barCount = Mathf.RoundToInt(width / 0.85f);
            float startX = -width * 0.5f + 0.45f;
            for (int i = 0; i < barCount; i++)
            {
                float bx = startX + i * 0.85f;
                if (bx <= width * 0.5f - 0.25f)
                {
                    CreateBox($"Picket_{i}", sec.transform, new Vector3(bx, 1.82f, 0f), new Vector3(0.05f, 1.25f, 0.05f), matBlack, withCollider: false);
                }
            }
        }

        private static void CreateSafetyBollard(string name, Transform parent, Vector3 localPos)
        {
            GameObject bol = new GameObject(name);
            bol.transform.SetParent(parent, false);
            bol.transform.localPosition = localPos;

            CreatePrimitiveChild("Post", PrimitiveType.Cylinder, bol.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.22f, 0.42f, 0.22f), matRoadLine);
            CreatePrimitiveChild("DarkBand", PrimitiveType.Cylinder, bol.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.23f, 0.08f, 0.23f), matBlack);
            CreatePrimitiveChild("GlowCap", PrimitiveType.Cylinder, bol.transform, new Vector3(0f, 0.83f, 0f), new Vector3(0.18f, 0.04f, 0.18f), matWarmLampGlow);
        }

        private static void CreateTrafficCone(string name, Transform parent, Vector3 localPos)
        {
            GameObject cone = new GameObject(name);
            cone.transform.SetParent(parent, false);
            cone.transform.localPosition = localPos;

            CreateBox("Base", cone.transform, new Vector3(0f, 0.025f, 0f), new Vector3(0.38f, 0.05f, 0.38f), matBlack, withCollider: false);
            CreatePrimitiveChild("LowerTier", PrimitiveType.Cylinder, cone.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.26f, 0.12f, 0.26f), matConeOrange);
            CreatePrimitiveChild("ReflectiveStripe", PrimitiveType.Cylinder, cone.transform, new Vector3(0f, 0.32f, 0f), new Vector3(0.19f, 0.06f, 0.19f), matWhite);
            CreatePrimitiveChild("UpperTip", PrimitiveType.Cylinder, cone.transform, new Vector3(0f, 0.46f, 0f), new Vector3(0.12f, 0.09f, 0.12f), matConeOrange);
        }

        private static void CreateStylizedPineTree(string name, Transform parent, Vector3 localPos, float uniformScale)
        {
            GameObject tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = localPos;
            tree.transform.localScale = Vector3.one * uniformScale;

            CreatePrimitiveChild("Trunk", PrimitiveType.Cylinder, tree.transform, new Vector3(0f, 1.1f, 0f), new Vector3(0.38f, 1.1f, 0.38f), matTreeTrunk);
            GameObject tier1 = CreateBox("Canopy_Low", tree.transform, new Vector3(0f, 2.35f, 0f), new Vector3(2.1f, 1.25f, 2.1f), matTreeFoliage, withCollider: false);
            tier1.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
            GameObject tier2 = CreateBox("Canopy_Mid", tree.transform, new Vector3(0f, 3.45f, 0f), new Vector3(1.55f, 1.15f, 1.55f), matTreeFoliage, withCollider: false);
            tier2.transform.localRotation = Quaternion.Euler(0f, 52f, 0f);
            GameObject tier3 = CreateBox("Canopy_Top", tree.transform, new Vector3(0f, 4.4f, 0f), new Vector3(0.95f, 1.0f, 0.95f), matTreeFoliage, withCollider: false);
            tier3.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
        }

        private static void CreateHeadlightUnit(string name, Transform parent, Vector3 localPos, Material lensMat, Color beamColor, float intensity)
        {
            GameObject unit = new GameObject(name);
            unit.transform.SetParent(parent, false);
            unit.transform.localPosition = localPos;

            CreatePrimitiveChild("Lens", PrimitiveType.Sphere, unit.transform, Vector3.zero, new Vector3(0.24f, 0.22f, 0.1f), lensMat);

            GameObject beamObj = new GameObject("HeadlightBeam");
            beamObj.transform.SetParent(unit.transform, false);
            beamObj.transform.localPosition = new Vector3(0f, 0f, 0.06f);
            beamObj.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);

            Light spot = beamObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = beamColor;
            spot.intensity = intensity;
            spot.range = 18.0f;
            spot.spotAngle = 46f;
            spot.innerSpotAngle = 15f;
            spot.shadows = LightShadows.None;

            // ลำแสงไฟหน้ารถพุ่งแหวกหมอกเข้ามาแต่ไกล (สีขาวนวลสำหรับรถปกติ / สีแดงหลอนสำหรับรถสิงสู่)
            bool isRedBeam = beamColor.r > 0.85f && beamColor.g < 0.3f;
            CreateVolumetricBeamChild(
                "HeadlightVolumetricBeam",
                beamObj.transform,
                new Vector3(0f, 0f, 0.04f),
                Quaternion.identity,
                new Vector3(2.9f, 2.3f, 7.6f),
                isRedBeam ? matVolumetricRed : matVolumetricWarm
            );
        }

        private static void CreateWorldSignText(
            string name,
            Transform parent,
            string text,
            Vector3 localPos,
            Quaternion localRot,
            float fontSize,
            Color color,
            Vector2 rectSize)
        {
            GameObject txtObj = new GameObject(name);
            txtObj.transform.SetParent(parent, false);
            txtObj.transform.localPosition = localPos;
            txtObj.transform.localRotation = localRot;

            TextMeshPro tmp = txtObj.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.rectTransform.sizeDelta = rectSize;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool withCollider = true)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = pos;
            box.transform.localRotation = Quaternion.identity;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = mat;
            if (!withCollider)
            {
                Object.DestroyImmediate(box.GetComponent<Collider>());
            }
            return box;
        }

        private static void CreatePrimitiveChild(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localRotation = Quaternion.identity;
            obj.transform.localScale = localScale;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
        }

        private static Transform CreateMarkerTransform(string name, Transform parent, Vector3 pos)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent);
            obj.transform.position = pos;
            return obj.transform;
        }

        private static T CreateOrLoadSO<T>(string fileName) where T : ScriptableObject
        {
            string path = $"{ScriptableObjectsFolder}/{fileName}";
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return existing;
            }

            T instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, path);
            return instance;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos, Vector2 size, Color color)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            Image img = panel.AddComponent<Image>();
            img.color = color;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return panel;
        }

        private static GameObject CreateFullScreenOverlay(Transform parent, string name, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return obj;
        }

        private static TMP_Text CreateTMP(Transform parent, string name, string text, Vector2 anchor, Vector2 anchoredPos, Vector2 size, float fontSize, TextAlignmentOptions align)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = Color.white;
            RectTransform rt = tmp.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            Image img = btnObj.AddComponent<Image>();
            img.color = new Color(0.24f, 0.28f, 0.34f, 1f);
            RectTransform rt = img.rectTransform;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Button btn = btnObj.AddComponent<Button>();
            CreateTMP(btnObj.transform, "Label", label, new Vector2(0.5f, 0.5f), Vector2.zero, size, 18, TextAlignmentOptions.Center);
            return btn;
        }
    }
}
