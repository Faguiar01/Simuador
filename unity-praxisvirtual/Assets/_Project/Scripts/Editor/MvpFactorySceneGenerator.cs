using System;
using System.IO;
using System.Linq;
using PraxisVirtual.Unity;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UObject = UnityEngine.Object;

namespace PraxisVirtual.Editor
{
    /// <summary>
    /// Construtor 1-clique do Galpão Industrial Realista 68m x 44m (Unity 6 URP PBR):
    /// Menu: PraxisVirtual -> 2. Gerar Galpão Realista 68x44m (1 Clique)
    /// - Converte automaticamente materiais HDRP -> URP PBR (zero rosa!)
    /// - Ativa MSAA 4x, 4 Shadow Cascades, Soft Shadows, SSAO, ACES Filmic, Bloom e Reflection Probes
    /// - Popula a planta com prefabs reais (WarehousePack + UnityWarehouse): racks, paletes, caixas,
    ///   docas seccionais, luminárias High-Bay LED, Forklift, Reachlift, AGV Palletrobot e Workers animados!
    /// - Mantém 100% da lógica DES/OEE/PhysX/5S/NR-06/JOTA/.simlab v3 intacta.
    /// </summary>
    public static class MvpFactorySceneGenerator
    {
        private const string WpPref = "Assets/WarehousePack/Prefabs/URP";
        private const string UwBgPref = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Background/Prefabs";
        private const string UwBgTex = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Background/Textures";
        private const string UwMovPref = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Movable/Prefabs";
        private const string UwMovTex = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Movable/Textures";
        private const string UwAnimDir = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/AnimationSample/Models";
        private const string UfBgPref = "Assets/UnityFactorySceneHDRP/Scene_Factory/Background/Prefabs";
        private const string UfMovPref = "Assets/UnityFactorySceneHDRP/Scene_Factory/Movable/Prefabs";

        [MenuItem("PraxisVirtual/2. Gerar Galpão Realista 68x44m (1 Clique)")]
        public static void GenerateRealisticFactoryScene()
        {
            // 1. Converte todos os materiais HDRP de UnityWarehouseSceneHDRP para URP Lit PBR
            HdrpToUrpMaterialConverter.ConvertAllWarehouseMaterials();

            // 2. Configura URP High-Visual Pipeline + SSAO + Post-Processing ACES + Skybox
            EnsureUrpHighVisualPipeline();
            VolumeProfile postProfile = EnsurePostProcessingProfile();

            // 3. Garante animações em loop e cria AnimatorControllers do Worker
            EnsureWorkerClipsLoop();
            var acPlayer = BuildPlayerAnimatorController();
            var acIdle = BuildSingleClipController("AC_WorkerIdle", $"{UwAnimDir}/Standing2.fbx");
            var acTablet1 = BuildSingleClipController("AC_WorkerTablet1", $"{UwAnimDir}/UsingTablet1.fbx");
            var acTablet2 = BuildSingleClipController("AC_WorkerTablet2", $"{UwAnimDir}/UsingTablet2.fbx");

            // 4. Remove cena anterior gerada (preservando Main Camera se já existir)
            var existing = GameObject.Find("=== PRAXISVIRTUAL_MVP ===");
            if (existing != null) UObject.DestroyImmediate(existing);
            var strayParcel = GameObject.Find("ShippedParcel");
            if (strayParcel != null) UObject.DestroyImmediate(strayParcel);

            var root = new GameObject("=== PRAXISVIRTUAL_MVP ===");

            // 5. Cria materiais arquitetônicos PBR usando texturas reais de UnityWarehouseSceneHDRP
            var mats = CreateArchitecturalPbrMaterials();
            var pal = CreateDetailPalette(mats);

            // 6. Cria prefabs reais de peças OK / NOK para as esteiras PhysX (usa Product.prefab real do Unity Factory!)
            string realProdPath = AssetDatabase.LoadAssetAtPath<GameObject>($"{UfMovPref}/Product.prefab") != null
                ? $"{UfMovPref}/Product.prefab"
                : $"{WpPref}/ShippedParcel.prefab";
            GameObject okPartPrefab = CreateRealPartPrefab("Assets/_Project/Prefabs/Part_OK.prefab", realProdPath, mats.PartOkFallback, false);
            GameObject nokPartPrefab = CreateRealPartPrefab("Assets/_Project/Prefabs/Part_NOK.prefab", realProdPath, mats.PartNokMat, true);

            // 7. Post-Processing Volume Global + Sol (Claraboias) + Reflection Probes
            CreateLightingAndPostProcess(root.transform, postProfile);

            // 8. SimulationManager (criado antes do Galpão para alimentar o Painel 4K do Escritório PCP no 2º andar!)
            var simMgrGo = new GameObject("SimulationManager");
            simMgrGo.transform.SetParent(root.transform);
            var runner = simMgrGo.AddComponent<SimulationRunner>();
            var jota = simMgrGo.AddComponent<JotaRadioClient>();
            jota.runner = runner;
            var modal = simMgrGo.AddComponent<MissionStationModal>();
            modal.jotaClient = jota;
            var hud = simMgrGo.AddComponent<MvpIndustrialHud>();
            hud.runner = runner;
            var audioEngine = simMgrGo.AddComponent<IndustrialAudioEngine>();
            audioEngine.runner = runner;

            // 9. Galpão Real UnityWarehouse (Building.prefab + Escada Caminhável + Escritório PCP 2º Andar) alinhado 68x44m + Divisórias & Portão B1
            GameObject gateB1 = BuildArchitecturalHall(root.transform, runner, mats, pal);

            // 10. 3 Linhas de Produção Industriais Detalhadas + PhysX + IHM 4K Vivo + Operadores Animados
            audioEngine.conveyorAudioAnchors = BuildProductionLines(root.transform, runner, mats, pal, okPartPrefab, nokPartPrefab, acIdle);

            // 11. Almoxarifado S3, Docas S6, Qualidade B2, Oficina LOTO S5 & Veículos Reais (Forklift, Reachlift, Pallet Jacks)
            PopulateWarehouseSectors(root.transform, mats, acIdle);

            // 12. AGV Autônomo (Palletrobot.prefab) em Rota Milk Run Contínua!
            audioEngine.agvAudioAnchor = BuildMilkRunAgv(root.transform, runner, mats);

            // 13. Estação Vestiário NR-06 [E] + Sala Fechada CCO 4.0 + Estações Blocos 2 a 5 + Máquinas & Infraestrutura NBR 6493!
            BuildVestiarioStation(root.transform, gateB1, mats);
            BuildOfficeAndBlock2To5Stations(root.transform, runner, mats, pal);
            IndustrialFactoryDetailsBuilder.BuildIndustrialMachinesAndInfrastructure(root.transform, runner, pal);

            // 14. 8 Desvios 5S / NR-23 com Props Reais (Antes -> Depois)
            BuildObstacles5S(root.transform, mats);

            // 15. 4 Chefias JOTA com Workers Reais Rigged + Uniformes Diferenciados + Tablets
            BuildChefiasNpcs(root.transform, jota, acIdle, acTablet1, acTablet2);

            // 16. Avatar do Aprendiz (Worker.prefab Animado Idle/Walk!) + Câmera URP SMAA + Espaguete
            GameObject playerGo = BuildAnimatedPlayer(root.transform, runner, hud, acPlayer, mats);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = playerGo;
            Debug.Log("[PraxisVirtual] Galpão Realista 68x44m (URP PBR + SSAO + ACES + Assets Reais + Workers Animados) gerado com sucesso! Aperte PLAY (▶)!");
        }

        // =========================================================================
        // 1. URP PIPELINE + SSAO + POST-PROCESSING + REFLECTION PROBES
        // =========================================================================

        private static void EnsureUrpHighVisualPipeline()
        {
            const string settingsDir = "Assets/_Project/Settings";
            const string rpPath = settingsDir + "/PraxisVirtual_URP.asset";
            const string rendPath = settingsDir + "/PraxisVirtual_URP_Renderer.asset";
            Directory.CreateDirectory(settingsDir);

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendPath);
            }

            // Garante Screen Space Ambient Occlusion (SSAO) para sombras de contato fotográficas!
            EnsureSsaoFeature(rendererData);

            var rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPath);
            if (rpAsset == null)
            {
                rpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(rpAsset, rpPath);
            }

            // Configura alta fidelidade mantendo 60+ FPS em PCs de laboratório escolar
            rpAsset.shadowDistance = 85f;
            rpAsset.shadowCascadeCount = 4;
            rpAsset.msaaSampleCount = 4;
            rpAsset.supportsHDR = true;
            rpAsset.supportsCameraDepthTexture = true;

            var rpSo = new SerializedObject(rpAsset);
            SetProp(rpSo, "m_SoftShadowsSupported", true);
            SetProp(rpSo, "m_SoftShadowQuality", 2);
            SetProp(rpSo, "m_MainLightShadowmapResolution", 2048);
            SetProp(rpSo, "m_AdditionalLightsPerObjectLimit", 8);
            SetProp(rpSo, "m_ReflectionProbeBlending", true);
            SetProp(rpSo, "m_ReflectionProbeBoxProjection", true);
            SetProp(rpSo, "m_ColorGradingMode", 1); // HighDynamicRange
            rpSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rpAsset);

            GraphicsSettings.defaultRenderPipeline = rpAsset;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = rpAsset;
            }

            // Skybox Procedural realista + luz ambiente Trilight equilibrada
            var skyMat = EnsureProceduralSkybox();
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.70f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.49f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.28f, 0.32f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.80f, 0.85f);
            RenderSettings.fogDensity = 0.0038f;
            DynamicGI.UpdateEnvironment();
        }

        private static void EnsureSsaoFeature(UniversalRendererData rendererData)
        {
            if (rendererData.rendererFeatures != null && rendererData.rendererFeatures.Any(f => f is ScreenSpaceAmbientOcclusion))
                return;

            var ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            ssao.name = "ScreenSpaceAmbientOcclusion";
            AssetDatabase.AddObjectToAsset(ssao, rendererData);

            var ssaoSo = new SerializedObject(ssao);
            var settings = ssaoSo.FindProperty("m_Settings");
            if (settings != null)
            {
                SetRelFloat(settings, "Intensity", 0.85f);
                SetRelFloat(settings, "Radius", 0.35f);
                SetRelFloat(settings, "DirectLightingStrength", 0.25f);
                SetRelBool(settings, "AfterOpaque", false);
            }
            ssaoSo.ApplyModifiedPropertiesWithoutUndo();

            var rdSo = new SerializedObject(rendererData);
            var feats = rdSo.FindProperty("m_RendererFeatures");
            var featMap = rdSo.FindProperty("m_RendererFeatureMap");
            if (feats != null)
            {
                int idx = feats.arraySize;
                feats.InsertArrayElementAtIndex(idx);
                feats.GetArrayElementAtIndex(idx).objectReferenceValue = ssao;
            }
            if (featMap != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out _, out long localId))
            {
                int idx = featMap.arraySize;
                featMap.InsertArrayElementAtIndex(idx);
                featMap.GetArrayElementAtIndex(idx).longValue = localId;
            }
            rdSo.ApplyModifiedPropertiesWithoutUndo();
            rendererData.SetDirty();
            EditorUtility.SetDirty(rendererData);
        }

        private static VolumeProfile EnsurePostProcessingProfile()
        {
            const string path = "Assets/_Project/Settings/PraxisVirtual_PostProcess.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            if (!profile.TryGet<Tonemapping>(out var tone))
            {
                tone = profile.Add<Tonemapping>(true);
                if (!AssetDatabase.IsSubAsset(tone)) AssetDatabase.AddObjectToAsset(tone, profile);
            }
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
                if (!AssetDatabase.IsSubAsset(bloom)) AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.05f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.26f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;

            if (!profile.TryGet<ColorAdjustments>(out var ca))
            {
                ca = profile.Add<ColorAdjustments>(true);
                if (!AssetDatabase.IsSubAsset(ca)) AssetDatabase.AddObjectToAsset(ca, profile);
            }
            ca.postExposure.overrideState = true;
            ca.postExposure.value = 0.10f;
            ca.contrast.overrideState = true;
            ca.contrast.value = 10f;
            ca.saturation.overrideState = true;
            ca.saturation.value = 6f;

            if (!profile.TryGet<Vignette>(out var vig))
            {
                vig = profile.Add<Vignette>(true);
                if (!AssetDatabase.IsSubAsset(vig)) AssetDatabase.AddObjectToAsset(vig, profile);
            }
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.14f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.45f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static Material EnsureProceduralSkybox()
        {
            const string path = "Assets/_Project/Materials/Mat_IndustrialSky.mat";
            Directory.CreateDirectory("Assets/_Project/Materials");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null) return null;
            if (mat == null)
            {
                mat = new Material(skyShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = skyShader;

            mat.SetFloat("_SunSize", 0.04f);
            mat.SetFloat("_AtmosphereThickness", 0.85f);
            mat.SetColor("_SkyTint", new Color(0.45f, 0.58f, 0.74f));
            mat.SetColor("_GroundColor", new Color(0.28f, 0.30f, 0.34f));
            mat.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateLightingAndPostProcess(Transform root, VolumeProfile postProfile)
        {
            var lightGroup = new GameObject("Iluminacao_PostProcess_Reflexos");
            lightGroup.transform.SetParent(root);

            // Global Post-Processing Volume (ACES + Bloom + Contraste + Vignette)
            var volGo = new GameObject("Global_Volume_ACES");
            volGo.transform.SetParent(lightGroup.transform);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = postProfile;

            // Sol principal entrando em ângulo pelas claraboias (sombras macias estilo Visual Components / FlexSim!)
            var sunGo = new GameObject("Directional_Sun_Skylights");
            sunGo.transform.SetParent(lightGroup.transform);
            sunGo.transform.rotation = Quaternion.Euler(54f, -36f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.98f, 0.94f);
            sun.intensity = 1.55f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.54f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.35f;
            RenderSettings.sun = sun;

            // Luz de preenchimento fria equilibrada (rebatimento indireto do galpão)
            var fillGo = new GameObject("Directional_BounceFill");
            fillGo.transform.SetParent(lightGroup.transform);
            fillGo.transform.rotation = Quaternion.Euler(35f, 145f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.84f, 0.90f, 0.98f);
            fill.intensity = 0.56f;
            fill.shadows = LightShadows.None;

            // Malha de 70 Light Probes cobrindo os 68x44m (iluminação indireta suave em avatares, empilhadeira e máquinas!)
            var lpGo = new GameObject("LightProbeGroup_Galpao_68x44");
            lpGo.transform.SetParent(lightGroup.transform);
            var lpg = lpGo.AddComponent<LightProbeGroup>();
            var lpList = new System.Collections.Generic.List<Vector3>(70);
            for (int ix = 0; ix < 7; ix++)
            {
                float px = Mathf.Lerp(-28f, 28f, ix / 6f);
                for (int iz = 0; iz < 5; iz++)
                {
                    float pz = Mathf.Lerp(-17f, 18f, iz / 4f);
                    lpList.Add(new Vector3(px, 1.5f, pz));
                    lpList.Add(new Vector3(px, 4.4f, pz));
                }
            }
            lpg.probePositions = lpList.ToArray();

            // 3 Reflection Probes Box-Projected para reflexos reais no piso epóxi!
            float[] probeXs = { -22f, 0f, 22f };
            for (int i = 0; i < probeXs.Length; i++)
            {
                var pGo = new GameObject($"ReflectionProbe_Bay_{i + 1}");
                pGo.transform.SetParent(lightGroup.transform);
                pGo.transform.position = new Vector3(probeXs[i], 3.2f, 0.5f);
                var rp = pGo.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Realtime;
                rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
                rp.resolution = 256;
                rp.boxProjection = true;
                rp.size = new Vector3(26f, 10.5f, 45f);
                rp.intensity = 0.90f;
                rp.blendDistance = 2.0f;
            }
        }

        // =========================================================================
        // 2. MATERIAIS ARQUITETÔNICOS PBR COM TEXTURAS REAIS
        // =========================================================================

        private sealed class ArchMaterials
        {
            public Material FloorEpoxy;
            public Material WallConcrete;
            public Material WallCorrugated;
            public Material RoofDeck;
            public Material SteelColumn;
            public Material SkylightGlass;
            public Material OfficeWall;
            public Material OfficeGlass;
            public Material ConveyorBelt;
            public Material ConveyorFrame;
            public Material ControlPanel;
            public Material ExitSign;
            public Material SafetyYellow;
            public Material SafetyGreen;
            public Material SafetyRed;
            public Material SafetyOrange;
            public Material SafetyBlue;
            public Material SafetyCyan;
            public Material SafetyViolet;
            public Material OilSpill;
            public Material EpiVest;
            public Material PartOkFallback;
            public Material PartNokMat;
            public Material HazardWhiteboard;
            public Material OkWhiteboard;
            public Material DeskWood;
            public Material MonitorDark;
            public Material ScreenGlow;
            public Material LockerSteel;
        }

        private static ArchMaterials CreateArchitecturalPbrMaterials()
        {
            var m = new ArchMaterials();

            // Piso epóxi cinza-azulado brilhante com textura + normal real do UnityWarehouse!
            m.FloorEpoxy = MakePbrMat("Mat_Real_FloorEpoxy", new Color(0.76f, 0.82f, 0.85f), 0.08f, 0.72f,
                $"{UwBgTex}/Floor.tga", $"{UwBgTex}/Floor_Normal.tga", new Vector2(14f, 9f), 0.30f);

            // Parede inferior concreto armado + painel superior metálico trapezoidal
            m.WallConcrete = MakePbrMat("Mat_Real_WallConcrete", new Color(0.84f, 0.85f, 0.86f), 0.02f, 0.22f,
                $"{UwBgTex}/WallConcrete.tga", null, new Vector2(18f, 1f));
            m.WallCorrugated = MakePbrMat("Mat_Real_WallCorrugated", new Color(0.88f, 0.90f, 0.92f), 0.32f, 0.44f,
                $"{UwBgTex}/WallPanel_001.tga", null, new Vector2(22f, 2f));
            m.RoofDeck = MakePbrMat("Mat_Real_RoofDeck", new Color(0.74f, 0.78f, 0.82f), 0.35f, 0.38f,
                null, $"{UwBgTex}/Ceiling_N.tga", new Vector2(16f, 10f), 0.45f);
            m.SteelColumn = MakePbrMat("Mat_Real_SteelColumn", new Color(0.38f, 0.43f, 0.48f), 0.68f, 0.56f,
                $"{UwBgTex}/SteelFrame.tga", $"{UwBgTex}/SteelFrame_Link_N.tga", new Vector2(1f, 3f), 0.5f);

            // Claraboia luminosa (emite luz solar suave no Bloom!)
            m.SkylightGlass = MakeUrpSolid("Mat_Real_Skylight", new Color(0.92f, 0.97f, 1.0f), 0.0f, 0.90f, true, 1.45f);

            // Divisórias de escritório / vestiário e vidro transparente real
            m.OfficeWall = MakePbrMat("Mat_Real_OfficeWall", new Color(0.86f, 0.88f, 0.90f), 0.05f, 0.32f,
                $"{UwBgTex}/Prefab_Wall.tga", $"{UwBgTex}/Prefab_Wall_Normal.tga", new Vector2(4f, 1f), 0.4f);
            m.OfficeGlass = MakeTransparentGlass("Mat_Real_OfficeGlass", new Color(0.72f, 0.86f, 0.95f, 0.26f));

            // Correia de borracha estriada (textura gerada 128x128 para rolar UV visivelmente!)
            Texture2D beltTex = EnsureConveyorRubberTexture();
            m.ConveyorBelt = MakeUrpSolid("Mat_Real_ConveyorBelt", Color.white, 0.05f, 0.28f);
            m.ConveyorBelt.SetTexture("_BaseMap", beltTex);
            m.ConveyorBelt.SetTextureScale("_BaseMap", new Vector2(1f, 7f));
            EditorUtility.SetDirty(m.ConveyorBelt);

            m.ConveyorFrame = MakeUrpSolid("Mat_Real_ConveyorFrame", new Color(0.18f, 0.24f, 0.31f), 0.72f, 0.58f);
            m.ControlPanel = MakePbrMat("Mat_Real_ControlPanel", Color.white, 0.35f, 0.50f,
                $"{UwBgTex}/Controll_BoxA.tga", $"{UwBgTex}/Controll_BoxA_N.tga", Vector2.one, 0.6f);
            m.ExitSign = MakePbrMat("Mat_Real_ExitSign", Color.white, 0.05f, 0.45f,
                $"{UwBgTex}/Exit.tga", null, Vector2.one);
            m.ExitSign.EnableKeyword("_EMISSION");
            m.ExitSign.SetColor("_EmissionColor", new Color(0.15f, 0.95f, 0.35f) * 1.4f);
            EditorUtility.SetDirty(m.ExitSign);

            // Cores industriais PBR calibradas (zero neon artificial!)
            m.SafetyYellow = MakeUrpSolid("Mat_SafetyYellow", new Color(0.92f, 0.70f, 0.06f), 0.15f, 0.52f);
            m.SafetyGreen = MakeUrpSolid("Mat_SafetyGreen", new Color(0.10f, 0.58f, 0.32f), 0.15f, 0.48f);
            m.SafetyRed = MakeUrpSolid("Mat_SafetyRed", new Color(0.78f, 0.14f, 0.14f), 0.20f, 0.46f);
            m.SafetyOrange = MakeUrpSolid("Mat_SafetyOrange", new Color(0.88f, 0.40f, 0.08f), 0.22f, 0.48f);
            m.SafetyBlue = MakeUrpSolid("Mat_IndustrialBlue", new Color(0.12f, 0.36f, 0.72f), 0.30f, 0.52f);
            m.SafetyCyan = MakeUrpSolid("Mat_SectorCyan", new Color(0.10f, 0.58f, 0.74f), 0.12f, 0.55f);
            m.SafetyViolet = MakeUrpSolid("Mat_SectorViolet", new Color(0.42f, 0.26f, 0.68f), 0.12f, 0.48f);
            m.OilSpill = MakeUrpSolid("Mat_OilSpill", new Color(0.05f, 0.05f, 0.06f), 0.20f, 0.94f);
            m.EpiVest = MakeUrpSolid("Mat_EpiVest", new Color(0.76f, 0.94f, 0.22f), 0.05f, 0.42f, true, 0.35f);
            m.PartOkFallback = MakeUrpSolid("Mat_PartOK", new Color(0.76f, 0.56f, 0.34f), 0.05f, 0.25f);
            m.PartNokMat = MakeUrpSolid("Mat_PartNOK", new Color(0.86f, 0.14f, 0.14f), 0.15f, 0.45f, true, 0.65f);
            m.HazardWhiteboard = MakeUrpSolid("Mat_BoardAlert", new Color(0.82f, 0.22f, 0.18f), 0.05f, 0.65f);
            m.OkWhiteboard = MakeUrpSolid("Mat_BoardOk", new Color(0.14f, 0.68f, 0.38f), 0.05f, 0.65f);
            m.DeskWood = MakeUrpSolid("Mat_OfficeDeskWood", new Color(0.56f, 0.42f, 0.28f), 0.04f, 0.36f);
            m.MonitorDark = MakeUrpSolid("Mat_MonitorDark", new Color(0.06f, 0.09f, 0.13f), 0.25f, 0.78f);
            m.ScreenGlow = MakeUrpSolid("Mat_ScreenGlow", new Color(0.12f, 0.56f, 0.86f), 0.05f, 0.82f, true, 0.9f);
            m.LockerSteel = MakeUrpSolid("Mat_LockerSteel", new Color(0.36f, 0.44f, 0.52f), 0.45f, 0.48f);

            return m;
        }

        private static IndustrialFactoryDetailsBuilder.DetailPalette CreateDetailPalette(ArchMaterials m)
        {
            return new IndustrialFactoryDetailsBuilder.DetailPalette
            {
                Steel = m.SteelColumn,
                DarkFrame = m.ConveyorFrame,
                OfficeWall = m.OfficeWall,
                OfficeGlass = m.OfficeGlass,
                OfficeFloor = MakeUrpSolid("Mat_OfficeTileFloor", new Color(0.24f, 0.27f, 0.31f), 0.08f, 0.52f),
                CeilingWhite = MakeUrpSolid("Mat_OfficeCeiling", new Color(0.90f, 0.92f, 0.94f), 0.02f, 0.25f),
                DeskWood = m.DeskWood,
                MonitorDark = m.MonitorDark,
                ScreenGlow = m.ScreenGlow,
                LockerSteel = m.LockerSteel,
                MachineBlue = MakeUrpSolid("Mat_MachineBlue", new Color(0.10f, 0.34f, 0.58f), 0.48f, 0.56f),
                RobotOrange = MakeUrpSolid("Mat_RobotKukaOrange", new Color(0.94f, 0.36f, 0.04f), 0.38f, 0.62f),
                Yellow = m.SafetyYellow,
                Red = m.SafetyRed,
                Green = m.SafetyGreen,
                Blue = m.SafetyBlue,
                Cyan = m.SafetyCyan,
                PipeBlue = MakeUrpSolid("Mat_PipeAirBlue", new Color(0.08f, 0.46f, 0.86f), 0.42f, 0.55f),
                PipeRed = MakeUrpSolid("Mat_PipeFireRed", new Color(0.82f, 0.12f, 0.12f), 0.40f, 0.52f),
                AcrylicClear = MakeTransparentGlass("Mat_AcrylicGuard", new Color(0.80f, 0.92f, 0.98f, 0.22f)),
                SkylightEmissive = m.SkylightGlass
            };
        }

        private static Texture2D EnsureConveyorRubberTexture()
        {
            const string texPath = "Assets/_Project/Materials/Tex_ConveyorRubber.png";
            Directory.CreateDirectory("Assets/_Project/Materials");
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (existing != null) return existing;

            var tex = new Texture2D(128, 128, TextureFormat.RGB24, true);
            for (int y = 0; y < 128; y++)
            {
                bool rib = (y % 16) < 4;
                bool edge = false;
                for (int x = 0; x < 128; x++)
                {
                    edge = x < 6 || x > 121;
                    float v = edge ? 0.22f : (rib ? 0.17f : 0.09f);
                    float grain = (((x * 37 + y * 91) % 13) - 6) * 0.003f;
                    Color c = edge ? new Color(0.32f, 0.34f, 0.36f) : new Color(v + grain, v + grain, v + 0.01f + grain);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            UObject.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        // =========================================================================
        // 3. ESTRUTURA ARQUITETÔNICA REALISTA 68m x 44m
        // =========================================================================

        private static GameObject BuildArchitecturalHall(Transform root, SimulationRunner runner, ArchMaterials m, IndustrialFactoryDetailsBuilder.DetailPalette pal)
        {
            var env = new GameObject("Galpao_Arquitetura_68x44m");
            env.transform.SetParent(root);

            // Tenta usar o Building.prefab REAL do pacote Unity Warehouse (escadas caminháveis, escritório PCP 2º andar, eletrocalhas, docas e claraboias reais!)
            bool usedRealBuilding = IndustrialFactoryDetailsBuilder.TryBuildRealWarehouseShell(env.transform, runner, pal);

            if (!usedRealBuilding)
            {
                // Fallback arquitetônico limpo caso o pacote UnityWarehouse não esteja instalado
                CreateBox("Piso_Epoxi_68x44", env.transform, new Vector3(0f, -0.25f, 0.5f), new Vector3(68f, 0.5f, 44f), m.FloorEpoxy);
                BuildLayeredWall(env.transform, "Parede_Norte", new Vector3(0f, 0f, -21.5f), 68.4f, 0f, m);
                BuildLayeredWall(env.transform, "Parede_Sul",   new Vector3(0f, 0f,  22.5f), 68.4f, 0f, m);
                BuildLayeredWall(env.transform, "Parede_Oeste", new Vector3(-34f, 0f, 0.5f), 44.4f, 90f, m);
                BuildLayeredWall(env.transform, "Parede_Leste", new Vector3( 34f, 0f, 0.5f), 44.4f, 90f, m);

                var roofGrp = new GameObject("Cobertura_Claraboias");
                roofGrp.transform.SetParent(env.transform);
                float[] roofStripsZ = { -16.5f, -5.5f, 5.5f, 16.5f };
                foreach (float rz in roofStripsZ)
                {
                    var panel = CreateBox($"Teto_Telha_{rz}", roofGrp.transform, new Vector3(0f, 9.35f, rz), new Vector3(68.4f, 0.16f, 6.8f), m.RoofDeck, false);
                    panel.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
                }
                float[] skyStripsZ = { -11f, 0f, 11f };
                foreach (float sz in skyStripsZ)
                {
                    var sky = CreateBox($"Claraboia_Solar_{sz}", roofGrp.transform, new Vector3(0f, 9.42f, sz), new Vector3(66f, 0.08f, 3.8f), m.SkylightGlass, false);
                    sky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }

                var structGrp = new GameObject("Estrutura_Aco_Luminarias");
                structGrp.transform.SetParent(env.transform);
                for (float tx = -28f; tx <= 28f; tx += 8f)
                {
                    CreateBox($"Trelica_Top_{tx}", structGrp.transform, new Vector3(tx, 9.1f, 0.5f), new Vector3(0.28f, 0.25f, 43.6f), m.SteelColumn, false);
                    CreateBox($"Trelica_Bot_{tx}", structGrp.transform, new Vector3(tx, 8.2f, 0.5f), new Vector3(0.24f, 0.20f, 43.6f), m.SteelColumn, false);
                    BuildSteelColumn(structGrp.transform, new Vector3(tx, 0f, -21.1f), m);
                    BuildSteelColumn(structGrp.transform, new Vector3(tx, 0f,  22.1f), m);
                }

                var docksGrp = new GameObject("Docas_Seccionais_Leste");
                docksGrp.transform.SetParent(env.transform);
                float[] dockZs = { -10f, -2f, 6f, 14f };
                for (int i = 0; i < dockZs.Length; i++)
                {
                    float dz = dockZs[i];
                    SpawnPrefab($"{WpPref}/SectionalOverheadDoor.prefab", $"Porta_Doca_0{i + 1}", docksGrp.transform,
                        new Vector3(33.75f, 0f, dz), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
                    SpawnPrefab($"{WpPref}/DockBumper.prefab", $"Bumper_Esq_0{i + 1}", docksGrp.transform,
                        new Vector3(33.7f, 0.65f, dz - 1.65f), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
                    SpawnPrefab($"{WpPref}/DockBumper.prefab", $"Bumper_Dir_0{i + 1}", docksGrp.transform,
                        new Vector3(33.7f, 0.65f, dz + 1.65f), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
                }
            }
            // Placas de Saída de Emergência iluminadas (Exit.tga)
            CreateBox("Placa_EXIT_Norte", env.transform, new Vector3(-14f, 3.4f, -21.2f), new Vector3(0.9f, 0.35f, 0.08f), m.ExitSign, false);
            CreateBox("Placa_EXIT_Leste", env.transform, new Vector3(33.6f, 4.2f, 2f), new Vector3(0.08f, 0.35f, 0.9f), m.ExitSign, false);

            // Faixas demarcatórias amarelas de segurança e áreas operacionais sutis (sem blocos berrantes!)
            BuildFloorMarkings(env.transform, m);

            // Divisórias de Escritório/Vestiário em Painel Modular + Vidro Transparente + Portão Bloco 1 EPI!
            var vestWalls = new GameObject("Divisorias_Vestiario_Qualidade");
            vestWalls.transform.SetParent(env.transform);
            BuildGlassPartition(vestWalls.transform, "Div_Vest_Leste", new Vector3(-8.0f, 0f, -9.0f), 7.0f, 90f, m);
            BuildGlassPartition(vestWalls.transform, "Div_Vest_Sul_Esq", new Vector3(-17.85f, 0f, -5.5f), 4.3f, 0f, m);
            BuildGlassPartition(vestWalls.transform, "Div_Vest_Sul_Dir", new Vector3(-10.15f, 0f, -5.5f), 4.3f, 0f, m);
            // Divisória entre Sala Qualidade B2 e Almoxarifado S3
            BuildGlassPartition(vestWalls.transform, "Div_Qual_Almox", new Vector3(5.8f, 0f, -9.0f), 7.0f, 90f, m);

            // Portão Bloco 1 (Barreira física vermelha/amarela que abre ao equipar EPIs no Vestiário!)
            var gateB1 = new GameObject("Portao_Bloco1_EPI");
            gateB1.transform.SetParent(vestWalls.transform);
            gateB1.transform.position = new Vector3(-14.0f, 0f, -5.5f);
            var gateCollider = gateB1.AddComponent<BoxCollider>();
            gateCollider.center = new Vector3(0f, 1.4f, 0f);
            gateCollider.size = new Vector3(3.4f, 2.8f, 0.35f);
            CreateBox("Poste_Esq", gateB1.transform, new Vector3(-1.6f, 0.8f, 0f), new Vector3(0.14f, 1.6f, 0.14f), m.SafetyYellow, false);
            CreateBox("Poste_Dir", gateB1.transform, new Vector3( 1.6f, 0.8f, 0f), new Vector3(0.14f, 1.6f, 0.14f), m.SafetyYellow, false);
            CreateBox("Cancela_Sup", gateB1.transform, new Vector3(0f, 1.25f, 0f), new Vector3(3.2f, 0.16f, 0.08f), m.SafetyRed, false);
            CreateBox("Cancela_Inf", gateB1.transform, new Vector3(0f, 0.72f, 0f), new Vector3(3.2f, 0.14f, 0.08f), m.SafetyYellow, false);

            return gateB1;
        }

        private static void BuildLayeredWall(Transform parent, string name, Vector3 pos, float length, float rotY, ArchMaterials m)
        {
            var w = new GameObject(name);
            w.transform.SetParent(parent, false);
            w.transform.localPosition = pos;
            w.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            // Muro base concreto 2.4m (com colisor)
            CreateBox("Base_Concreto", w.transform, new Vector3(0f, 1.2f, 0f), new Vector3(length, 2.4f, 0.42f), m.WallConcrete, true);
            // Fechamento metálico trapezoidal superior até 9.3m
            CreateBox("Painel_Metalico", w.transform, new Vector3(0f, 5.85f, 0f), new Vector3(length, 6.9f, 0.34f), m.WallCorrugated, true);
            // Rodapé / faixa de proteção amarela discreta
            CreateBox("Faixa_Seguranca", w.transform, new Vector3(0f, 1.05f, 0.22f), new Vector3(length, 0.12f, 0.02f), m.SafetyYellow, false);
            CreateBox("Faixa_Seguranca_Verso", w.transform, new Vector3(0f, 1.05f, -0.22f), new Vector3(length, 0.12f, 0.02f), m.SafetyYellow, false);
        }

        private static void BuildSteelColumn(Transform parent, Vector3 pos, ArchMaterials m)
        {
            var col = new GameObject($"Pilar_Aco_{pos.x}_{pos.z}");
            col.transform.SetParent(parent, false);
            col.transform.localPosition = pos;
            CreateBox("HBeam", col.transform, new Vector3(0f, 4.6f, 0f), new Vector3(0.42f, 9.2f, 0.42f), m.SteelColumn, true);
            CreateBox("Protetor_Base", col.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.54f, 1.1f, 0.54f), m.SafetyYellow, false);
        }

        private static void BuildGlassPartition(Transform parent, string name, Vector3 pos, float length, float rotY, ArchMaterials m)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            CreateBox("Base_Painel", g.transform, new Vector3(0f, 0.55f, 0f), new Vector3(length, 1.1f, 0.14f), m.OfficeWall, true);
            CreateBox("Vidro_Industrial", g.transform, new Vector3(0f, 1.95f, 0f), new Vector3(length, 1.7f, 0.05f), m.OfficeGlass, true);
            CreateBox("Perfil_Sup", g.transform, new Vector3(0f, 2.85f, 0f), new Vector3(length, 0.12f, 0.16f), m.SteelColumn, false);
        }

        private static void BuildFloorMarkings(Transform parent, ArchMaterials m)
        {
            var grp = new GameObject("Sinalizacao_Piso_5S");
            grp.transform.SetParent(parent);

            // Corredor principal Leste-Oeste (faixas amarelas paralelas acima do piso real do Building.prefab)
            CreateBox("Faixa_Norte_A", grp.transform, new Vector3(0f, 0.015f, -4.5f), new Vector3(58f, 0.01f, 0.14f), m.SafetyYellow, false);
            CreateBox("Faixa_Norte_B", grp.transform, new Vector3(0f, 0.015f, -2.0f), new Vector3(58f, 0.01f, 0.14f), m.SafetyYellow, false);
            CreateBox("Faixa_Sul_A",   grp.transform, new Vector3(0f, 0.015f, 10.5f), new Vector3(58f, 0.01f, 0.14f), m.SafetyYellow, false);
            CreateBox("Faixa_Sul_B",   grp.transform, new Vector3(0f, 0.015f, 13.0f), new Vector3(58f, 0.01f, 0.14f), m.SafetyYellow, false);

            // Perímetro discreto dos setores (molduras limpas em vez de tapetes berrantes!)
            BuildFloorFrame(grp.transform, "Borda_S1_Vestiario",    new Vector3(-14f, 0.015f, -9f), 11.4f, 6.4f, m.SafetyCyan);
            BuildFloorFrame(grp.transform, "Borda_S2_Qualidade",    new Vector3(-1f,  0.015f, -9f), 12.6f, 6.4f, m.SafetyViolet);
            BuildFloorFrame(grp.transform, "Borda_S3_Almoxarifado", new Vector3(13f,  0.015f, -9f), 13.0f, 6.4f, m.SafetyGreen);
            BuildFloorFrame(grp.transform, "Borda_S5_OficinaLOTO",  new Vector3(-26.5f, 0.015f, 4.5f), 11.5f, 26f, m.SafetyOrange);
            BuildFloorFrame(grp.transform, "Borda_S6_DocasCONAMA",  new Vector3( 26.5f, 0.015f, 4.5f), 11.5f, 26f, m.SafetyGreen);
        }

        private static void BuildFloorFrame(Transform parent, string name, Vector3 center, float w, float d, Material mat)
        {
            var f = new GameObject(name);
            f.transform.SetParent(parent, false);
            f.transform.localPosition = center;
            float t = 0.12f;
            CreateBox("N", f.transform, new Vector3(0f, 0f, -d * 0.5f), new Vector3(w, 0.01f, t), mat, false);
            CreateBox("S", f.transform, new Vector3(0f, 0f,  d * 0.5f), new Vector3(w, 0.01f, t), mat, false);
            CreateBox("W", f.transform, new Vector3(-w * 0.5f, 0f, 0f), new Vector3(t, 0.01f, d), mat, false);
            CreateBox("E", f.transform, new Vector3( w * 0.5f, 0f, 0f), new Vector3(t, 0.01f, d), mat, false);
        }

        // =========================================================================
        // 4. LINHAS DE PRODUÇÃO INDUSTRIAIS DETALHADAS + OPERADORES ANIMADOS
        // =========================================================================

        private static Transform[] BuildProductionLines(Transform root, SimulationRunner runner, ArchMaterials m,
            IndustrialFactoryDetailsBuilder.DetailPalette pal, GameObject okPrefab, GameObject nokPrefab, RuntimeAnimatorController acIdle)
        {
            var linesParent = new GameObject("Linhas_Producao_PhysX");
            linesParent.transform.SetParent(root);

            (string id, float x, string opName)[] lineDefs =
            {
                ("Linha_A", -11.5f, "Operador_LinhaA_Marcia"),
                ("Linha_B",   0.0f, "Operador_LinhaB_Tiago"),
                ("Linha_C",  11.5f, "Operador_LinhaC_Lucas")
            };
            var anchors = new Transform[lineDefs.Length];
            int idx = 0;

            foreach (var (lid, lx, opName) in lineDefs)
            {
                var lineGo = new GameObject(lid);
                lineGo.transform.SetParent(linesParent.transform);
                lineGo.transform.position = new Vector3(lx, 0f, 3.5f);
                anchors[idx++] = lineGo.transform;

                // Moldura de piso da célula produtiva
                BuildFloorFrame(lineGo.transform, "Celula_Piso", new Vector3(0f, 0.008f, 0f), 6.2f, 10.6f, m.SafetyYellow);

                // Chassi metálico da esteira (longarinas, pés com sapatas, roletes de entrada/saída)
                CreateBox("Longarina_Esq", lineGo.transform, new Vector3(-0.74f, 0.90f, 0f), new Vector3(0.10f, 0.22f, 8.8f), m.ConveyorFrame, false);
                CreateBox("Longarina_Dir", lineGo.transform, new Vector3( 0.74f, 0.90f, 0f), new Vector3(0.10f, 0.22f, 8.8f), m.ConveyorFrame, false);
                for (float lz = -4.0f; lz <= 4.0f; lz += 2.0f)
                {
                    CreateBox($"Pe_Esq_{lz}", lineGo.transform, new Vector3(-0.70f, 0.44f, lz), new Vector3(0.08f, 0.88f, 0.08f), m.SteelColumn, false);
                    CreateBox($"Pe_Dir_{lz}", lineGo.transform, new Vector3( 0.70f, 0.44f, lz), new Vector3(0.08f, 0.88f, 0.08f), m.SteelColumn, false);
                    CreateBox($"Travessa_{lz}", lineGo.transform, new Vector3(0f, 0.26f, lz), new Vector3(1.42f, 0.06f, 0.06f), m.SteelColumn, false);
                }

                // Correia com Rigidbody + ConveyorBeltPhysX + textura estriada que rola ao vivo!
                var beltGo = CreateBox("Correia_PhysX", lineGo.transform, new Vector3(0f, 0.92f, 0f), new Vector3(1.36f, 0.12f, 8.6f), m.ConveyorBelt);
                var rb = beltGo.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                var conv = beltGo.AddComponent<ConveyorBeltPhysX>();
                conv.lineId = lid;
                conv.runner = runner;
                conv.beltRenderer = beltGo.GetComponent<Renderer>();
                conv.okPartPrefab = okPrefab;
                conv.nokPartPrefab = nokPrefab;

                var sp = new GameObject("SpawnPoint");
                sp.transform.SetParent(lineGo.transform, false);
                sp.transform.localPosition = new Vector3(0f, 1.35f, -3.7f);
                conv.spawnPoint = sp.transform;

                // Painel Elétrico/CLP Fotorrealista Real do Unity Factory (Controller_1 / 2 / 3) ao lado da linha!
                string ctrlPref = lid == "Linha_A" ? $"{UfBgPref}/Controller_1.prefab"
                                : (lid == "Linha_B" ? $"{UfBgPref}/Controller_2.prefab" : $"{UfBgPref}/Controller_3.prefab");
                var realCtrl = IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab(ctrlPref, $"Painel_CLP_Real_{lid}",
                    lineGo.transform, new Vector3(1.55f, 0f, -3.15f), 0f, 1.25f, true);
                if (realCtrl == null)
                {
                    CreateBox("Gabinete_CLP", lineGo.transform, new Vector3(1.55f, 0.95f, -3.2f), new Vector3(0.65f, 1.75f, 0.45f), m.ControlPanel, true);
                    CreateBox("Pedestal_CLP", lineGo.transform, new Vector3(1.55f, 0.06f, -3.2f), new Vector3(0.72f, 0.12f, 0.52f), m.SafetyYellow, false);
                }

                // Bancada de Trabalho Real (PackingTable.prefab) + Estante Flow-Rack (BoltlessShelvingUnit.prefab)
                SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Apoio", lineGo.transform,
                    new Vector3(2.05f, 0f, 1.2f), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
                SpawnPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", "FlowRack_Buffer", lineGo.transform,
                    new Vector3(-1.85f, 0f, -3.4f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);

                // 6 Caixas KLT Reais (StackingTote.prefab) no Buffer de Entrada controladas pelo DES!
                var slots = new GameObject[6];
                for (int b = 0; b < 6; b++)
                {
                    Vector3 bPos = new Vector3(-1.85f, 0.42f + (b / 2) * 0.44f, -3.7f + (b % 2) * 0.55f);
                    var tote = SpawnPrefab($"{WpPref}/StackingTote.prefab", $"BufTote_{b}", lineGo.transform, bPos, Quaternion.identity, Vector3.one * 0.9f);
                    slots[b] = tote != null ? tote : CreateBox($"BufBox_{b}", lineGo.transform, bPos, new Vector3(0.36f, 0.26f, 0.36f), m.SafetyBlue, false);
                }
                conv.inputBufferVisualSlots = slots;

                // Palete real na saída da esteira com empilhamento progressivo de até 6 caixas sincronizadas ao motor DES!
                SpawnPrefab($"{WpPref}/EuroPallet.prefab", "Palete_Saida", lineGo.transform,
                    new Vector3(0f, 0f, 4.9f), Quaternion.identity, Vector3.one);
                var outSlots = new GameObject[6];
                for (int ob = 0; ob < 6; ob++)
                {
                    int col = ob % 2;
                    int row = (ob / 2) % 3;
                    Vector3 opPos = new Vector3((col == 0 ? -0.24f : 0.24f), 0.16f + (row / 2) * 0.34f, 4.72f + (row % 2) * 0.36f);
                    var boxOut = SpawnPrefab($"{WpPref}/AssembledCardboardBox.prefab", $"Saida_Box_{ob}", lineGo.transform, opPos, Quaternion.identity, Vector3.one * 0.72f);
                    if (boxOut == null) boxOut = CreateBox($"Saida_Box_{ob}", lineGo.transform, opPos, new Vector3(0.36f, 0.30f, 0.36f), m.DeskWood, false);
                    boxOut.SetActive(false);
                    outSlots[ob] = boxOut;
                }
                conv.outputPalletVisualSlots = outSlots;

                // Torre Andon Industrial de 3 cores com lentes reais
                CreateBox("Torre_Andon_Poste", lineGo.transform, new Vector3(1.55f, 2.35f, -3.2f), new Vector3(0.08f, 1.25f, 0.08f), m.SteelColumn, false);
                CreateBox("Lente_Verde",   lineGo.transform, new Vector3(1.55f, 2.75f, -3.2f), new Vector3(0.18f, 0.16f, 0.18f), m.SafetyGreen, false);
                CreateBox("Lente_Amarela", lineGo.transform, new Vector3(1.55f, 2.95f, -3.2f), new Vector3(0.18f, 0.16f, 0.18f), m.SafetyYellow, false);
                CreateBox("Lente_Vermelha",lineGo.transform, new Vector3(1.55f, 3.15f, -3.2f), new Vector3(0.18f, 0.16f, 0.18f), m.SafetyRed, false);
                conv.andonGreenLight = CreateAndonLight(lineGo.transform, new Vector3(1.55f, 2.75f, -3.2f), Color.green, true);
                conv.andonAmberLight = CreateAndonLight(lineGo.transform, new Vector3(1.55f, 2.95f, -3.2f), new Color(1f, 0.65f, 0f), false);
                conv.andonRedLight   = CreateAndonLight(lineGo.transform, new Vector3(1.55f, 3.15f, -3.2f), Color.red, false);

                // Operador de Linha Real com Uniforme Branco de Fábrica (UnityFactory Worker.prefab!) trabalhando na estação
                SpawnStyledWorker(opName, lineGo.transform, new Vector3(-1.45f, 0f, 0.8f), Quaternion.Euler(0f, 88f, 0f),
                    new Color(0.92f, 0.95f, 0.98f), new Color(0.95f, 0.80f, 0.12f), acIdle, false, true);

                // Monitor IHM 4K Vivo da Linha (Canvas World-Space nítido: OP, OEE, Ciclo, Buffer e OK/NOK!)
                IndustrialFactoryDetailsBuilder.BuildCanvasIhmMonitor(lineGo.transform, $"IHM_4K_{lid}", new Vector3(1.55f, 1.62f, -3.52f), 0f, 1.32f, 0.80f, runner, lid, pal);

                // Caixa vermelha de rejeito Poka-Yoke ao lado direito da esteira
                CreateBox("Caixa_Rejeito_PokaYoke", lineGo.transform, new Vector3(1.45f, 0.28f, -1.6f), new Vector3(0.75f, 0.52f, 0.95f), m.SafetyRed, true);
            }
            return anchors;
        }

        // =========================================================================
        // 5. ALMOXARIFADO, DOCAS, QUALIDADE, OFICINA LOTO & VEÍCULOS REAIS
        // =========================================================================

        private static void PopulateWarehouseSectors(Transform root, ArchMaterials m, RuntimeAnimatorController acIdle)
        {
            var props = new GameObject("Setores_Assets_Industriais");
            props.transform.SetParent(root);

            // --- A) ALMOXARIFADO S3 (Nordeste) — Corredores de Porta-Paletes reais (WarehousePack) cheios de carga! ---
            BuildPalletRackRun(props.transform, "RackRun_Almox_Norte", new Vector3(8.0f, 0f, -15.5f), 0f, 5);
            BuildPalletRackRun(props.transform, "RackRun_Almox_Centro", new Vector3(8.0f, 0f, -9.8f), 0f, 4);

            // --- B) ESTOQUE SUL — Estantes pesadas reais do UnityWarehouse (Shelf.prefab) + Porta-Paletes ---
            BuildPalletRackRun(props.transform, "RackRun_Sul_Oeste", new Vector3(-16.0f, 0f, 18.8f), 0f, 5);
            BuildPalletRackRun(props.transform, "RackRun_Sul_Leste", new Vector3( 4.0f, 0f, 18.8f), 0f, 5);

            // --- C) DOCAS & EXPEDIÇÃO S6 (Leste) — Empilhadeira Dirigível (NR-11), Reachlift, Paleteiras, Paletes e Caixas ---
            var flGo = SpawnVehicleClean($"{UwMovPref}/Forklift.prefab", "Empilhadeira_Forklift_Doca", props.transform,
                new Vector3(24.5f, 0f, 4.2f), Quaternion.Euler(0f, -112f, 0f));
            if (flGo != null)
            {
                var drive = flGo.AddComponent<ForkliftDrivable>();
                var flInt = flGo.AddComponent<MvpInteractable>();
                flInt.kind = InteractableKind.ForkliftDrive;
                flInt.itemId = "Veiculo_Forklift_NR11";
                flInt.displayLabel = "Dirigir Empilhadeira (NR-11 · Requer EPI)";
                flInt.interactRadius = 3.5f;
                flInt.forklift = drive;
            }

            var rlGo = SpawnVehicleClean($"{UwMovPref}/Reachlift.prefab", "Empilhadeira_Retratil_Almox", props.transform,
                new Vector3(23.8f, 0f, -11.5f), Quaternion.Euler(0f, -165f, 0f));
            if (rlGo != null)
            {
                var rlInt = rlGo.AddComponent<MvpInteractable>();
                rlInt.kind = InteractableKind.ReachliftChecklist;
                rlInt.itemId = "Veiculo_Reachlift_NR11";
                rlInt.displayLabel = "Empilhadeira Retrátil · Checklist Pré-Operacional NR-11";
                rlInt.interactRadius = 3.5f;
            }

            // Paleteiras manuais (HandPalletJack) e carrinhos (Trolley)
            SpawnPrefab($"{WpPref}/HandPalletJack.prefab", "Paleteira_Doca_01", props.transform,
                new Vector3(28.0f, 0f, -2.5f), Quaternion.Euler(0f, -75f, 0f), Vector3.one);
            SpawnPrefab($"{UwBgPref}/Trolley.prefab", "Carrinho_Expedicao_01", props.transform,
                new Vector3(27.2f, 0f, 8.8f), Quaternion.Euler(0f, 15f, 0f), Vector3.one);

            // Pilhas de paletes prontos para embarque na Doca Leste (os 3 mais acessíveis são engatáveis pela Empilhadeira NR-11 com [G]!)
            float[] stageZs = { -9.5f, -5.0f, 0.5f, 12.5f, 15.5f };
            for (int i = 0; i < stageZs.Length; i++)
            {
                var palDoc = BuildLoadedPallet(props.transform, $"Palete_Doca_{i + 1}", new Vector3(29.2f, 0f, stageZs[i]), i);
                if (i >= 1 && i <= 3 && palDoc != null)
                {
                    palDoc.AddComponent<ForkliftCarryablePallet>();
                }
            }

            // Operador Logístico (Paulo) próximo às docas
            SpawnStyledWorker("Operador_Logistica_Paulo", props.transform, new Vector3(26.2f, 0f, -1.8f),
                Quaternion.Euler(0f, -95f, 0f), new Color(0.45f, 0.62f, 0.52f), new Color(0.95f, 0.80f, 0.12f), acIdle, false);

            // --- D) SALA DE QUALIDADE B2 (Norte-Centro) — Bancadas de inspeção, caixas plásticas KLT e prateleiras ---
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Qualidade_01", props.transform,
                new Vector3(-3.0f, 0f, -10.5f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Qualidade_02", props.transform,
                new Vector3(1.2f, 0f, -10.5f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", "Estante_Amostras_B2", props.transform,
                new Vector3(-5.8f, 0f, -11.6f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{UwBgPref}/PlasticBox_A.prefab", "Caixa_Quarentena_A", props.transform,
                new Vector3(-3.0f, 0.88f, -10.5f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{UwBgPref}/PlasticBox_B.prefab", "Caixa_Quarentena_B", props.transform,
                new Vector3(1.2f, 0.88f, -10.5f), Quaternion.identity, Vector3.one);

            // --- E) OFICINA / PAINEL LOTO & MANUTENÇÃO S5 (Oeste) ---
            CreateBox("Painel_Eletrico_380V_LOTO", props.transform, new Vector3(-32.4f, 1.35f, 3.0f), new Vector3(0.85f, 2.5f, 2.2f), m.ControlPanel, true);
            CreateBox("Painel_Eletrico_Aux",       props.transform, new Vector3(-32.4f, 1.35f, 6.2f), new Vector3(0.85f, 2.5f, 1.8f), m.ControlPanel, true);
            SpawnPrefab($"{WpPref}/BlankAFrameSign.prefab", "Placa_Alerta_NR10", props.transform,
                new Vector3(-29.8f, 0f, 3.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Manutencao_01", props.transform,
                new Vector3(-26.5f, 0f, -3.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            SpawnPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", "Estante_Ferramentas_S5", props.transform,
                new Vector3(-32.2f, 0f, -6.5f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            BuildLoadedPallet(props.transform, "Palete_Pecas_Manutencao", new Vector3(-26.5f, 0f, 12.0f), 2);
        }

        private static void BuildPalletRackRun(Transform parent, string name, Vector3 startPos, float rotY, int bays)
        {
            var run = new GameObject(name);
            run.transform.SetParent(parent, false);
            run.transform.localPosition = startPos;
            run.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            const float bayPitch = 2.72f;
            for (int i = 0; i < bays; i++)
            {
                string prefPath = i == 0 ? $"{WpPref}/PalletRack_StartBay.prefab" : $"{WpPref}/PalletRack_AddOnBay.prefab";
                Vector3 bayPos = new Vector3(i * bayPitch, 0f, 0f);
                SpawnPrefab(prefPath, $"Bay_{i + 1}", run.transform, bayPos, Quaternion.identity, Vector3.one);

                // Protetor amarelo no pé do porta-palete
                if (i == 0 || i == bays - 1)
                {
                    SpawnPrefab($"{WpPref}/RackUprightPostProtector.prefab", $"Protetor_{i}", run.transform,
                        bayPos + new Vector3(0f, 0f, 0.55f), Quaternion.identity, Vector3.one);
                }

                // Paletes + Caixas nos níveis do rack (nível térreo + 1º nível!)
                BuildLoadedPallet(run.transform, $"Carga_T_{i}", bayPos + new Vector3(0.75f, 0f, 0f), i);
                BuildLoadedPallet(run.transform, $"Carga_T2_{i}", bayPos + new Vector3(1.95f, 0f, 0f), i + 1);
                BuildLoadedPallet(run.transform, $"Carga_L1_{i}", bayPos + new Vector3(1.35f, 1.55f, 0f), i + 2);
            }
        }

        private static GameObject BuildLoadedPallet(Transform parent, string name, Vector3 localPos, int variant)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            SpawnPrefab($"{WpPref}/EuroPallet.prefab", "EuroPallet", g.transform, Vector3.zero, Quaternion.identity, Vector3.one);

            string[] boxes =
            {
                $"{UwBgPref}/Cardboard_A1.prefab",
                $"{UwBgPref}/Cardboard_B1.prefab",
                $"{WpPref}/AssembledCardboardBox.prefab",
                $"{WpPref}/StackingTote.prefab"
            };
            string b1 = boxes[variant % boxes.Length];
            string b2 = boxes[(variant + 1) % boxes.Length];
            SpawnPrefab(b1, "Carga_A", g.transform, new Vector3(-0.22f, 0.15f, 0f), Quaternion.Euler(0f, (variant * 13) % 20 - 10, 0f), Vector3.one);
            SpawnPrefab(b2, "Carga_B", g.transform, new Vector3( 0.24f, 0.15f, 0.05f), Quaternion.Euler(0f, (variant * 7) % 15, 0f), Vector3.one);
            return g;
        }

        private static Transform BuildMilkRunAgv(Transform root, SimulationRunner runner, ArchMaterials m)
        {
            var agvGo = SpawnVehicleClean($"{UwMovPref}/Palletrobot.prefab", "AGV_MilkRun_Autonomo", root,
                new Vector3(17.5f, 0f, -4.2f), Quaternion.Euler(0f, -90f, 0f));
            if (agvGo == null)
            {
                agvGo = CreateBox("AGV_MilkRun_Fallback", root, new Vector3(17.5f, 0.25f, -4.2f), new Vector3(1.2f, 0.45f, 1.6f), m.SafetyYellow, false);
            }

            // Palete + caixas KLT transportadas em cima do robô AGV!
            SpawnPrefab($"{WpPref}/EuroPallet.prefab", "AGV_Palete", agvGo.transform, new Vector3(0f, 0.36f, 0f), Quaternion.identity, Vector3.one * 0.85f);
            SpawnPrefab($"{WpPref}/StackingTote.prefab", "AGV_Tote_1", agvGo.transform, new Vector3(-0.2f, 0.50f, 0f), Quaternion.identity, Vector3.one * 0.85f);
            SpawnPrefab($"{WpPref}/StackingTote.prefab", "AGV_Tote_2", agvGo.transform, new Vector3( 0.2f, 0.50f, 0f), Quaternion.identity, Vector3.one * 0.85f);

            var beaconGo = new GameObject("AGV_Beacon");
            beaconGo.transform.SetParent(agvGo.transform, false);
            beaconGo.transform.localPosition = new Vector3(0f, 0.9f, 0.5f);
            var bLight = beaconGo.AddComponent<Light>();
            bLight.type = LightType.Point;
            bLight.color = new Color(1f, 0.65f, 0.05f);
            bLight.intensity = 1.6f;
            bLight.range = 4.5f;

            var patrol = agvGo.AddComponent<AgvMilkRunPatrol>();
            patrol.runner = runner;
            patrol.beaconLight = bLight;
            patrol.cruiseSpeed = 1.9f;
            // Rota exclusivamente nos corredores amarelos livres de obstáculos (nunca cruza empilhadeira nem linhas!)
            patrol.waypoints = new[]
            {
                new Vector3( 17.5f, 0f, -4.2f),
                new Vector3(-17.5f, 0f, -4.2f),
                new Vector3(-17.5f, 0f, 12.8f),
                new Vector3( 17.5f, 0f, 12.8f)
            };
            return agvGo.transform;
        }

        // =========================================================================
        // 6. VESTIÁRIO NR-06, 8 DESVIOS 5S REAIS & 4 CHEFIAS RIGGED
        // =========================================================================

        private static void BuildVestiarioStation(Transform root, GameObject gateB1, ArchMaterials m)
        {
            var vestGo = new GameObject("Estacao_Vestiario_NR06");
            vestGo.transform.SetParent(root);
            vestGo.transform.position = new Vector3(-16.8f, 0f, -8.6f);

            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_EPI_NR06", vestGo.transform, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            // Estante de EPIs alinhada com a fileira de armários na parede Oeste (sem bloquear portas nem colidir com a mesa!)
            SpawnPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", "Armario_EPIs", vestGo.transform, new Vector3(-2.7f, 0f, -4.6f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            SpawnPrefab($"{WpPref}/StackingTote.prefab", "Caixa_EPI_CA", vestGo.transform, new Vector3(0f, 0.88f, 0f), Quaternion.identity, Vector3.one);
            // Ponto luminoso convidativo no Vestiário
            var l = CreateAndonLight(vestGo.transform, new Vector3(0f, 2.2f, 0f), new Color(0.20f, 0.85f, 1.0f), true);
            l.intensity = 3.2f;
            l.range = 6.0f;

            var vestInt = vestGo.AddComponent<MvpInteractable>();
            vestInt.kind = InteractableKind.VestiarioNr06;
            vestInt.itemId = "Trigger_Vestiario";
            vestInt.displayLabel = "Bancada Vestiário · Equipar EPIs (NR-06)";
            vestInt.interactRadius = 3.5f;
            vestInt.gateToUnlock = gateB1;

            var ring = vestGo.AddComponent<DiegeticStationMarker>();
            ring.ringRadius = 1.25f;
        }

        private static void BuildOfficeAndBlock2To5Stations(Transform root, SimulationRunner runner, ArchMaterials m, IndustrialFactoryDetailsBuilder.DetailPalette pal)
        {
            var grp = new GameObject("Escritorio_CCO_e_Estacoes_B2_B5");
            grp.transform.SetParent(root);

            // --- A) ARMÁRIOS DE AÇO + BANCO LIVRE NO VESTIÁRIO NR-06 (sem encostar na estante/mesa!) ---
            for (int i = 0; i < 4; i++)
            {
                Vector3 lp = new Vector3(-19.6f, 0f, -11.4f + i * 1.15f);
                CreateBox($"Armario_Vestiario_{i + 1}", grp.transform, lp + Vector3.up * 1.0f, new Vector3(0.55f, 2.0f, 0.98f), m.LockerSteel, true);
                CreateBox($"Porta_Armario_{i + 1}", grp.transform, lp + new Vector3(0.28f, 1.0f, 0f), new Vector3(0.03f, 1.88f, 0.88f), m.SteelColumn, false);
            }
            CreateBox("Banco_Vestiario_Assento", grp.transform, new Vector3(-16.2f, 0.44f, -12.2f), new Vector3(2.4f, 0.08f, 0.44f), m.DeskWood, true);
            CreateBox("Banco_Vestiario_PeEsq",   grp.transform, new Vector3(-17.15f, 0.20f, -12.2f), new Vector3(0.10f, 0.40f, 0.38f), m.SteelColumn, false);
            CreateBox("Banco_Vestiario_PeDir",   grp.transform, new Vector3(-15.25f, 0.20f, -12.2f), new Vector3(0.10f, 0.40f, 0.38f), m.SteelColumn, false);

            // --- B) SALA FECHADA E ENVIDRAÇADA DO ESCRITÓRIO CCO 4.0 + SCADA 4K SEM PILAR SOBREPOSTO! ---
            IndustrialFactoryDetailsBuilder.BuildEnclosedCcoOffice(grp.transform, runner, pal, out GameObject stSmart40, out GameObject stAudit);
            AttachMission(stSmart40, InteractableKind.B5Smart40Terminal, "B5_SMART40", "Bloco 5 · Terminal CLP Smart 4.0 & Copiloto IA (PraxisOS)", m, new Vector3(0f, 1.35f, 0f));
            AttachMission(stAudit, InteractableKind.B5Auditoria, "B5_AUDIT", "Bloco 5 · Auditoria Integrada MSEP (9/9) & Exportar .simlab", m, new Vector3(0f, 1.35f, 0f));

            // --- C) BLOCO 2 — SALA DE QUALIDADE (Conferência 6 Lotes + Poka-Yoke) ---
            var stB2Conf = CreateMissionNode(grp.transform, "Estacao_B2_Conferencia", new Vector3(-3.0f, 0f, -10.5f));
            AttachMission(stB2Conf, InteractableKind.B2Conferencia, "B2_CONF_OP", "Bloco 2 · Conferência de 6 Lotes contra OP (Qualidade)", m, new Vector3(0f, 1.4f, 0f));

            var stB2Poka = CreateMissionNode(grp.transform, "Estacao_B2_PokaYoke", new Vector3(1.2f, 0f, -10.5f));
            AttachMission(stB2Poka, InteractableKind.B2PokaYoke, "B2_POKAYOKE", "Bloco 2 · Implantar Poka-Yoke nas Esteiras", m, new Vector3(0f, 1.4f, 0f));

            // --- D) BLOCO 3 — ERGONOMIA NR-17 (Linha B) com ativos PBR reais (palete baixo vs mesa pantográfica + paleteira!) ---
            var stB3Ergo = CreateMissionNode(grp.transform, "Estacao_B3_Ergonomia", new Vector3(2.3f, 0f, 5.2f));
            var ergoAntes = new GameObject("Posto_Baixo_Antes_NR17");
            ergoAntes.transform.SetParent(stB3Ergo.transform, false);
            SpawnPrefab($"{WpPref}/EuroPallet.prefab", "Palete_Chao_NR17", ergoAntes.transform, Vector3.zero, Quaternion.identity, Vector3.one);
            SpawnPrefab($"{UwBgPref}/Cardboard_A1.prefab", "Carga_Baixa_1", ergoAntes.transform, new Vector3(-0.18f, 0.15f, 0f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{WpPref}/StackingTote.prefab", "Carga_Baixa_2", ergoAntes.transform, new Vector3(0.28f, 0.15f, 0.08f), Quaternion.identity, Vector3.one);

            var ergoDepois = new GameObject("Mesa_Pantografica_NR17_OK");
            ergoDepois.transform.SetParent(stB3Ergo.transform, false);
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Cintura_NR17", ergoDepois.transform, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            CreateBox("Tesoura_Pantografica_A", ergoDepois.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.65f, 0.08f, 0.95f), m.SafetyYellow, false);
            SpawnPrefab($"{WpPref}/StackingTote.prefab", "Caixa_Cintura_OK", ergoDepois.transform, new Vector3(0f, 0.88f, 0f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{WpPref}/HandPalletJack.prefab", "Paleteira_Aux_NR17", ergoDepois.transform, new Vector3(1.15f, 0f, 0.2f), Quaternion.Euler(0f, -80f, 0f), Vector3.one);
            ergoDepois.SetActive(false);

            var intErgo = AttachMission(stB3Ergo, InteractableKind.B3Ergonomia, "B3_ERGO", "Bloco 3 · Adequação Ergonômica NR-17 (Linha B)", m, new Vector3(0f, 1.35f, 0f));
            intErgo.problemVisual = ergoAntes;
            intErgo.fixedVisual = ergoDepois;

            // --- E) BLOCO 4 — SETUP RÁPIDO SMED (Linha B · Lab. Plásticos) com ativos reais + Quadro Sombra 4K! ---
            var stB4Smed = CreateMissionNode(grp.transform, "Estacao_B4_SMED", new Vector3(2.3f, 0f, 1.4f));
            var smedAntes = new GameObject("Setup_Desorganizado_Antes");
            smedAntes.transform.SetParent(stB4Smed.transform, false);
            SpawnPrefab($"{UwBgPref}/Trolley.prefab", "Carrinho_Molde_Antes", smedAntes.transform, Vector3.zero, Quaternion.Euler(0f, 22f, 0f), Vector3.one);
            SpawnPrefab($"{WpPref}/StackingTote.prefab", "Ferramentas_Soltas_SMED", smedAntes.transform, new Vector3(0.65f, 0f, 0.35f), Quaternion.Euler(0f, -25f, 0f), Vector3.one);

            var smedDepois = new GameObject("Estacao_Preset_SMED_OK");
            smedDepois.transform.SetParent(stB4Smed.transform, false);
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Preset_Externo", smedDepois.transform, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(smedDepois.transform, "Quadro_Sombra_SMED_4K",
                new Vector3(0.45f, 1.45f, 0f), 90f, "QUADRO SOMBRA SMED · SETUP ≤ 55 s\nENGATES RÁPIDOS · PRESET EXTERNO · NR-12", new Color(0.08f, 0.52f, 0.34f), 1.45f, 0.56f, false, pal);
            smedDepois.SetActive(false);

            var intSmed = AttachMission(stB4Smed, InteractableKind.B4Smed, "B4_MILKRUN_SMED", "Bloco 4 · Setup Rápido SMED (Lab. Plásticos · Linha B)", m, new Vector3(0f, 1.4f, 0f));
            intSmed.problemVisual = smedAntes;
            intSmed.fixedVisual = smedDepois;

            // --- F) BLOCO 4 — QUADRO KANBAN / FIFO (Almoxarifado S3) ---
            var stB4Kanban = CreateMissionNode(grp.transform, "Estacao_B4_Kanban", new Vector3(12.0f, 0f, -6.5f));
            CreateBox("Poste_Kanban", stB4Kanban.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.10f, 1.9f, 0.10f), m.SteelColumn, false);
            CreateBox("Painel_Kanban_Base", stB4Kanban.transform, new Vector3(0f, 1.55f, 0f), new Vector3(1.55f, 0.95f, 0.08f), m.MonitorDark, true);
            CreateBox("Faixa_K_Verde", stB4Kanban.transform, new Vector3(-0.45f, 1.55f, -0.05f), new Vector3(0.42f, 0.72f, 0.02f), m.SafetyGreen, false);
            CreateBox("Faixa_K_Amar",  stB4Kanban.transform, new Vector3( 0.00f, 1.55f, -0.05f), new Vector3(0.42f, 0.72f, 0.02f), m.SafetyYellow, false);
            CreateBox("Faixa_K_Verm",  stB4Kanban.transform, new Vector3( 0.45f, 1.55f, -0.05f), new Vector3(0.42f, 0.72f, 0.02f), m.SafetyRed, false);
            AttachMission(stB4Kanban, InteractableKind.B4Kanban, "B4_KANBAN", "Bloco 4 · Configurar Kanban / FIFO & Lei de Little", m, new Vector3(0f, 2.2f, 0f));

            // --- G) BLOCO 3/5 — PAINEL ELÉTRICO 380V LOTO (Oficina Oeste S5) ---
            var stB5Loto = CreateMissionNode(grp.transform, "Estacao_B5_LOTO_380V", new Vector3(-31.0f, 0f, 3.0f));
            var lotoAlert = CreateBox("Sinalizador_Energizado_380V", stB5Loto.transform, new Vector3(-0.8f, 2.75f, 0f), new Vector3(0.35f, 0.35f, 0.35f), m.SafetyRed, false);
            var lotoSafe = CreateBox("Sinalizador_LOTO_EnergiaZero", stB5Loto.transform, new Vector3(-0.8f, 2.75f, 0f), new Vector3(0.35f, 0.35f, 0.35f), m.SafetyGreen, false);
            lotoSafe.SetActive(false);
            var intLoto = AttachMission(stB5Loto, InteractableKind.B5Loto, "B5_LOTO", "Bloco 3/5 · Painel 380V — Bloqueio LOTO (4 Passos NR-10/12)", m, new Vector3(0f, 1.6f, 0f));
            intLoto.problemVisual = lotoAlert;
            intLoto.fixedVisual = lotoSafe;

            // --- H) BLOCO 4 — ECOPONTO CONAMA 275 (Docas S6) ---
            var stB4Conama = CreateMissionNode(grp.transform, "Estacao_B4_Ecoponto_CONAMA", new Vector3(23.5f, 0f, 9.5f));
            Material[] binMats = { m.SafetyBlue, m.SafetyRed, m.SafetyYellow, m.SafetyGreen, m.SafetyOrange };
            for (int i = 0; i < binMats.Length; i++)
            {
                CreateBox($"Coletor_CONAMA_{i + 1}", stB4Conama.transform, new Vector3((i - 2) * 0.62f, 0.48f, 0f), new Vector3(0.48f, 0.96f, 0.48f), binMats[i], true);
            }
            AttachMission(stB4Conama, InteractableKind.B4Conama, "B4_RESIDUOS", "Bloco 4 · Ecoponto — Triagem CONAMA 275 / NR-25", m, new Vector3(0f, 1.5f, 0f));
        }

        private static GameObject CreateMissionNode(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go;
        }

        private static MvpInteractable AttachMission(GameObject go, InteractableKind kind, string id, string label, ArchMaterials m, Vector3 beaconLocalPos)
        {
            var inter = go.AddComponent<MvpInteractable>();
            inter.kind = kind;
            inter.itemId = id;
            inter.displayLabel = label;
            inter.interactRadius = 3.0f;

            var l = CreateAndonLight(go.transform, beaconLocalPos, new Color(0.18f, 0.82f, 1.0f), true);
            l.intensity = 2.0f;
            l.range = 4.0f;

            var marker = go.AddComponent<DiegeticStationMarker>();
            marker.ringRadius = 1.15f;
            return inter;
        }

        private static void BuildObstacles5S(Transform root, ArchMaterials m)
        {
            var obsParent = new GameObject("Obstaculos_5S_NR23");
            obsParent.transform.SetParent(root);

            (string id, string lbl, float x, float z)[] obsList =
            {
                ("Obs_Hidrante_01",          "Abrigo de Hidrante Obstruído (NR-23)", -18.8f,  2.5f),
                ("Obs_CaixaCorredor_01",     "Caixas na Faixa Amarela (5S Seiton)",   -5.8f, -3.1f),
                ("Obs_OleoPiso_01",          "Mancha de Óleo sem Contenção (SST)",     0.0f,  9.3f),
                ("Obs_DescarteIrregular_01", "Descarte Irregular Misturado (CONAMA)", 15.8f,  8.0f),
                ("Obs_CarrinhoTravado_01",   "Paleteira Travada Corredor Sul (NR-11)",11.5f, 10.2f),
                ("Obs_FerramentaSolta_01",   "Ferramentas Espalhadas Linha A (5S)",  -14.8f,  4.2f),
                ("Obs_FioExposto_01",        "Cabo Solto no Corredor (NR-10)",         5.5f, -3.4f),
                ("Obs_QuadroGestao_01",      "Quadro Gestão à Vista Desatualizado",   -9.5f, -4.6f)
            };

            foreach (var (oid, olbl, ox, oz) in obsList)
            {
                var oGo = new GameObject(oid);
                oGo.transform.SetParent(obsParent.transform);
                oGo.transform.position = new Vector3(ox, 0f, oz);

                var prob = new GameObject("Problema_Antes");
                prob.transform.SetParent(oGo.transform, false);
                var fix = new GameObject("Corrigido_Depois");
                fix.transform.SetParent(oGo.transform, false);

                // Visual realista dedicado por tipo de desvio 5S / NR!
                switch (oid)
                {
                    case "Obs_Hidrante_01":
                        // Abrigo de Hidrante NR-23 montado em pedestal metálico ancorado no chão (zero bloco suspenso no ar!)
                        CreateBox("Base_Hidrante_NR23",     oGo.transform, new Vector3(-0.75f, 0.03f, 0f), new Vector3(0.42f, 0.06f, 0.55f), m.SteelColumn, false);
                        CreateBox("Poste_Hidrante_NR23",    oGo.transform, new Vector3(-0.75f, 0.48f, 0f), new Vector3(0.12f, 0.90f, 0.12f), m.SteelColumn, true);
                        CreateBox("Gabinete_Hidrante_NR23", oGo.transform, new Vector3(-0.75f, 1.25f, 0f), new Vector3(0.30f, 0.84f, 0.68f), m.SafetyRed, true);
                        CreateBox("Visor_Hidrante_NR23",    oGo.transform, new Vector3(-0.59f, 1.28f, 0f), new Vector3(0.02f, 0.42f, 0.46f), m.OfficeGlass, false);
                        SpawnPrefab($"{WpPref}/AssembledCardboardBox.prefab", "Caixa_Bloq1", prob.transform, new Vector3(0.15f, 0f, 0f), Quaternion.Euler(0, 18, 0), Vector3.one);
                        SpawnPrefab($"{WpPref}/ShippedParcel.prefab", "Caixa_Bloq2", prob.transform, new Vector3(0.15f, 0.46f, 0.02f), Quaternion.Euler(0, -14, 0), Vector3.one);
                        BuildFloorFrame(fix.transform, "Area_Livre_NR23", new Vector3(0f, 0.015f, 0f), 1.4f, 1.4f, m.SafetyGreen);
                        break;

                    case "Obs_CaixaCorredor_01":
                        SpawnPrefab($"{UwBgPref}/Cardboard_A1.prefab", "Caixa_A", prob.transform, new Vector3(-0.25f, 0f, 0.1f), Quaternion.Euler(0, 27, 0), Vector3.one);
                        SpawnPrefab($"{UwBgPref}/Cardboard_B2.prefab", "Caixa_B", prob.transform, new Vector3(0.35f, 0f, -0.15f), Quaternion.Euler(0, -35, 0), Vector3.one);
                        SpawnPrefab($"{WpPref}/EuroPallet.prefab", "Palete_Org", fix.transform, new Vector3(0f, 0f, -1.2f), Quaternion.identity, Vector3.one * 0.8f);
                        SpawnPrefab($"{WpPref}/StackingTote.prefab", "Tote_Org", fix.transform, new Vector3(0f, 0.14f, -1.2f), Quaternion.identity, Vector3.one);
                        break;

                    case "Obs_OleoPiso_01":
                        CreateBox("Poca_Oleo", prob.transform, new Vector3(0f, 0.014f, 0f), new Vector3(1.5f, 0.01f, 1.1f), m.OilSpill, false);
                        SpawnPrefab($"{WpPref}/BlankAFrameSign.prefab", "Cavalete_Contido", fix.transform, Vector3.zero, Quaternion.identity, Vector3.one);
                        break;

                    case "Obs_DescarteIrregular_01":
                        // Caixas apoiadas 100% planas sobre o piso (rotação apenas no eixo Y — nunca enterradas!)
                        SpawnPrefab($"{UwBgPref}/Cardboard_C1.prefab", "Sucata_Papel", prob.transform, new Vector3(-0.35f, 0f, 0f), Quaternion.Euler(0f, 28f, 0f), Vector3.one);
                        SpawnPrefab($"{UwBgPref}/PlasticBox_A.prefab", "Sucata_Plast", prob.transform, new Vector3(0.55f, 0f, 0.25f), Quaternion.Euler(0f, -40f, 0f), Vector3.one);
                        CreateBox("Coletor_Azul",  fix.transform, new Vector3(-0.45f, 0.45f, 0f), new Vector3(0.42f, 0.9f, 0.42f), m.SafetyBlue, false);
                        CreateBox("Coletor_Verm",  fix.transform, new Vector3( 0.0f,  0.45f, 0f), new Vector3(0.42f, 0.9f, 0.42f), m.SafetyRed, false);
                        CreateBox("Coletor_Amar",  fix.transform, new Vector3( 0.45f, 0.45f, 0f), new Vector3(0.42f, 0.9f, 0.42f), m.SafetyYellow, false);
                        break;

                    case "Obs_CarrinhoTravado_01":
                        SpawnPrefab($"{WpPref}/HandPalletJack.prefab", "Paleteira_Travada", prob.transform, Vector3.zero, Quaternion.Euler(0, 52, 0), Vector3.one);
                        SpawnPrefab($"{WpPref}/HandPalletJack.prefab", "Paleteira_Baia", fix.transform, new Vector3(0f, 0f, 1.2f), Quaternion.identity, Vector3.one);
                        BuildFloorFrame(fix.transform, "Baia_OK", new Vector3(0f, 0.015f, 1.2f), 1.0f, 1.8f, m.SafetyGreen);
                        break;

                    case "Obs_FerramentaSolta_01":
                        // Caixas KLT desalinhadas sobre o piso (apoiadas planas em Y=0 — nunca enterradas pela metade!)
                        SpawnPrefab($"{WpPref}/StackingTote.prefab", "Caixa_Desorg_1", prob.transform, new Vector3(0f, 0f, 0f), Quaternion.Euler(0f, 32f, 0f), Vector3.one);
                        SpawnPrefab($"{WpPref}/StackingTote.prefab", "Caixa_Desorg_2", prob.transform, new Vector3(0.46f, 0f, 0.24f), Quaternion.Euler(0f, -24f, 0f), Vector3.one);
                        SpawnPrefab($"{WpPref}/StackingTote.prefab", "Caixa_NoPosto", fix.transform, Vector3.zero, Quaternion.identity, Vector3.one);
                        break;

                    case "Obs_FioExposto_01":
                        CreateBox("Cabo_Solto_1", prob.transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.8f, 0.05f, 0.08f), m.OilSpill, false);
                        CreateBox("Cabo_Solto_2", prob.transform, new Vector3(0.1f, 0.03f, 0.25f), new Vector3(1.4f, 0.05f, 0.08f), m.SafetyRed, false);
                        CreateBox("Passa_Cabo_NR10", fix.transform, new Vector3(0f, 0.04f, 0.1f), new Vector3(1.9f, 0.07f, 0.38f), m.SafetyYellow, false);
                        break;

                    default: // Quadro Gestão à Vista
                        CreateBox("Suporte_Quadro", oGo.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.08f, 1.8f, 0.08f), m.SteelColumn, false);
                        CreateBox("Quadro_Vermelho", prob.transform, new Vector3(0f, 1.55f, 0f), new Vector3(1.5f, 1.0f, 0.08f), m.HazardWhiteboard, false);
                        CreateBox("Quadro_Verde_OK", fix.transform,  new Vector3(0f, 1.55f, 0f), new Vector3(1.5f, 1.0f, 0.08f), m.OkWhiteboard, false);
                        break;
                }

                // Luz indicadora sutil no problema (apaga quando corrigido!)
                var alertLight = CreateAndonLight(prob.transform, new Vector3(0f, 1.4f, 0f), new Color(1f, 0.45f, 0.05f), true);
                alertLight.intensity = 1.8f;
                alertLight.range = 3.2f;

                fix.SetActive(false);

                var inter = oGo.AddComponent<MvpInteractable>();
                inter.kind = InteractableKind.Obstacle5S;
                inter.itemId = oid;
                inter.displayLabel = olbl;
                inter.interactRadius = 2.8f;
                inter.problemVisual = prob;
                inter.fixedVisual = fix;
            }
        }

        private static void BuildChefiasNpcs(Transform root, JotaRadioClient jota,
            RuntimeAnimatorController acIdle, RuntimeAnimatorController acTablet1, RuntimeAnimatorController acTablet2)
        {
            var npcParent = new GameObject("Chefias_JOTA");
            npcParent.transform.SetParent(root);

            RuntimeAnimatorController acListen = BuildSingleClipController("AC_WorkerListen", $"{UwAnimDir}/Listening.fbx");
            RuntimeAnimatorController acStand1 = BuildSingleClipController("AC_WorkerStand1", $"{UwAnimDir}/Standing1.fbx");

            (string id, string nome, float x, float z, float rotY, Color uniform, Color helmet, RuntimeAnimatorController ac, bool tablet, bool useWhiteFactoryCoat, bool isFemale)[] npcs =
            {
                ("NPC_Fernanda", "Fernanda (Eng. SST & Meio Ambiente)", -11.4f, -8.6f,  240f, new Color(0.76f, 0.96f, 0.86f), new Color(0.16f, 0.76f, 0.34f), acTablet1, true,  true,  true),
                ("NPC_Carlos",   "Carlos (Supervisor de Produção)",      -4.2f, -3.2f,  175f, new Color(0.24f, 0.50f, 0.88f), new Color(0.14f, 0.38f, 0.86f), acStand1,  false, false, false),
                ("NPC_Helena",   "Helena (Analista PCP & Qualidade)",    -3.4f, -7.9f,  160f, new Color(0.94f, 0.88f, 0.99f), new Color(0.95f, 0.96f, 0.98f), acTablet2, true,  true,  true),
                ("NPC_Roberto",  "Roberto (Líder do 2º Turno)",         -11.5f, 13.6f,    5f, new Color(0.92f, 0.54f, 0.22f), new Color(0.95f, 0.46f, 0.08f), acListen,  false, false, false)
            };

            foreach (var n in npcs)
            {
                var npcGo = SpawnStyledWorker(n.id, npcParent.transform, new Vector3(n.x, 0f, n.z),
                    Quaternion.Euler(0f, n.rotY, 0f), n.uniform, n.helmet, n.ac, n.tablet, n.useWhiteFactoryCoat, n.isFemale);

                var inter = npcGo.AddComponent<MvpInteractable>();
                inter.kind = InteractableKind.ChefiaNpc;
                inter.itemId = n.id;
                inter.displayLabel = $"Falar com {n.nome}";
                inter.interactRadius = 3.0f;
                inter.npcPersona = n.nome;
                inter.jotaClient = jota;
            }
        }

        // =========================================================================
        // 7. AVATAR DO APRENDIZ ANIMADO (Worker.prefab) + CÂMERA SMAA
        // =========================================================================

        private static GameObject BuildAnimatedPlayer(Transform root, SimulationRunner runner, MvpIndustrialHud hud,
            RuntimeAnimatorController acPlayer, ArchMaterials m)
        {
            var playerGo = new GameObject("Player_Avatar");
            playerGo.transform.SetParent(root);
            playerGo.transform.position = new Vector3(-12.0f, 0.05f, -15.5f);

            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.78f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.90f, 0f);
            cc.skinWidth = 0.01f;
            cc.slopeLimit = 65f;
            cc.stepOffset = 0.50f;

            var workerVisual = SpawnStyledWorker("Worker_Player_Model", playerGo.transform, Vector3.zero, Quaternion.identity,
                new Color(0.30f, 0.34f, 0.40f), new Color(0.55f, 0.58f, 0.62f), acPlayer, false);
            var animator = workerVisual != null ? workerVisual.GetComponentInChildren<Animator>() : null;

            // Materiais PBR realistas aplicados quando os EPIs NR-06 são equipados (sem blocos verdes flutuantes no tronco!)
            string playerMatBase = $"{UwMovPref}".Replace("/Prefabs", "/Materials");
            Material epiBodyMat   = CreateTintedWorkerMaterial("Mat_Player_EPI_OK_Body",   $"{playerMatBase}/Worker_Body.mat",   new Color(0.18f, 0.50f, 0.92f));
            Material epiHelmetMat = CreateTintedWorkerMaterial("Mat_Player_EPI_OK_Helmet", $"{playerMatBase}/Worker_Helnet.mat", new Color(0.98f, 0.80f, 0.10f));

            var lineGoSp = new GameObject("Spaghetti_LineRenderer");
            lineGoSp.transform.SetParent(root);
            var lr = lineGoSp.AddComponent<LineRenderer>();
            lr.startWidth = 0.12f;
            lr.endWidth = 0.12f;
            lr.sharedMaterial = m.SafetyCyan;

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.clearFlags = CameraClearFlags.Skybox;
            mainCam.fieldOfView = 55f;
            mainCam.nearClipPlane = 0.15f;
            mainCam.farClipPlane = 160f;
            var camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;

            var ctrl = playerGo.AddComponent<MvpPlayerController>();
            ctrl.runner = runner;
            ctrl.orbitalCamera = mainCam;
            ctrl.epiActiveBodyMat = epiBodyMat;
            ctrl.epiActiveHelmetMat = epiHelmetMat;
            ctrl.spaghettiLine = lr;
            ctrl.characterAnimator = animator;
            hud.player = ctrl;

            return playerGo;
        }

        // =========================================================================
        // 8. HELPERS DE PREFABS, WORKERS ANIMADOS E MATERIAIS
        // =========================================================================

        private static GameObject SpawnStyledWorker(string name, Transform parent, Vector3 localPos, Quaternion localRot,
            Color uniformTint, Color helmetTint, RuntimeAnimatorController ac, bool withTablet, bool useFactoryWhiteWorker = false, bool isFemale = false)
        {
            // Se houver modelo feminino gratuito Mixamo/CC0 em Assets/_Project/Avatars/Female_Worker.prefab, usa automaticamente!
            string customFemale = "Assets/_Project/Avatars/Female_Worker.prefab";
            bool hasCustomFemale = isFemale && AssetDatabase.LoadAssetAtPath<GameObject>(customFemale) != null;
            string workerPath = hasCustomFemale
                ? customFemale
                : ((useFactoryWhiteWorker && AssetDatabase.LoadAssetAtPath<GameObject>($"{UfMovPref}/Worker.prefab") != null)
                    ? $"{UfMovPref}/Worker.prefab"
                    : $"{UwMovPref}/Worker.prefab");
            Vector3 bodyScale = hasCustomFemale
                ? Vector3.one
                : (isFemale ? new Vector3(0.91f, 0.94f, 0.91f) : new Vector3(1.02f, 1.02f, 1.01f));
            var inst = SpawnPrefab(workerPath, name, parent, localPos, localRot, bodyScale);
            if (inst == null)
            {
                inst = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                inst.name = name;
                inst.transform.SetParent(parent, false);
                inst.transform.localPosition = localPos + Vector3.up * 0.9f;
                return inst;
            }

            // Aplica Animator + Avatar humanoide do Worker correspondente
            var anim = inst.GetComponentInChildren<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            string modelPath = workerPath.Replace("/Prefabs/Worker.prefab", "/Models/Worker.fbx");
            var workerAvatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
            if (workerAvatar != null) anim.avatar = workerAvatar;
            anim.runtimeAnimatorController = ac;
            anim.applyRootMotion = false;

            // Tinta PBR diferenciada preservando texturas reais Worker_Body.tga + Normal!
            string safeKey = name.Replace(" ", "_");
            string matBaseDir = workerPath.Replace("/Prefabs/Worker.prefab", "/Materials");
            Material bodyMat = CreateTintedWorkerMaterial($"Mat_{safeKey}_Body", $"{matBaseDir}/Worker_Body.mat", uniformTint);
            Material helmMat = CreateTintedWorkerMaterial($"Mat_{safeKey}_Helmet", $"{matBaseDir}/Worker_Helnet.mat", helmetTint);

            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var shared = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    string mn = shared[i].name.ToLowerInvariant();
                    if (mn.Contains("body") && bodyMat != null) { shared[i] = bodyMat; changed = true; }
                    else if ((mn.Contains("helnet") || mn.Contains("helmet")) && helmMat != null) { shared[i] = helmMat; changed = true; }
                }
                if (changed) r.sharedMaterials = shared;
            }

            if (withTablet)
            {
                SpawnPrefab("Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/AnimationSample/Pefabs/Tablet.prefab",
                    "Tablet_Industrial", inst.transform, new Vector3(0.05f, 1.22f, 0.35f), Quaternion.Euler(25f, 180f, 0f), Vector3.one);
            }

            // Colisor sólido nos NPCs humanos (operadores e chefias) para o aprendiz nunca atravessar outro trabalhador!
            if (name != "Worker_Player_Model" && inst.GetComponent<Collider>() == null)
            {
                var cap = inst.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 0.88f, 0f);
                cap.radius = 0.34f;
                cap.height = 1.76f;
            }

            return inst;
        }

        private static Material CreateTintedWorkerMaterial(string newMatName, string srcMatPath, Color tint)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>(srcMatPath);
            if (src == null) return null;
            string dstPath = $"Assets/_Project/Materials/{newMatName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(dstPath);
            var mat = existing != null ? existing : new Material(src);
            mat.CopyPropertiesFromMaterial(src);
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            mat.shader = urpLit != null ? urpLit : src.shader;
            mat.SetColor("_BaseColor", tint);
            if (existing == null) AssetDatabase.CreateAsset(mat, dstPath);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureWorkerClipsLoop()
        {
            string[] animFiles = { "Standing1.fbx", "Standing2.fbx", "Listening.fbx", "UsingTablet1.fbx", "UsingTablet2.fbx" };
            foreach (string af in animFiles)
            {
                string path = $"{UwAnimDir}/{af}";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;
                var clips = importer.clipAnimations;
                if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
                bool modified = false;
                for (int i = 0; i < clips.Length; i++)
                {
                    if (!clips[i].loopTime)
                    {
                        clips[i].loopTime = true;
                        modified = true;
                    }
                }
                if (modified)
                {
                    importer.clipAnimations = clips;
                    importer.SaveAndReimport();
                }
            }
        }

        private static RuntimeAnimatorController BuildPlayerAnimatorController()
        {
            Directory.CreateDirectory("Assets/_Project/Animations");
            const string path = "Assets/_Project/Animations/AC_PlayerWorker.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);

            var sm = ac.layers[0].stateMachine;
            var idleState = sm.AddState("Idle");
            var walkState = sm.AddState("Walk");
            idleState.motion = LoadFirstClip($"{UwAnimDir}/Standing2.fbx");
            walkState.motion = LoadFirstClip($"{UwAnimDir}/Walking.fbx");
            sm.defaultState = idleState;

            var toWalk = idleState.AddTransition(walkState);
            toWalk.hasExitTime = false;
            toWalk.duration = 0.12f;
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            var toIdle = walkState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.15f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            EditorUtility.SetDirty(ac);
            return ac;
        }

        private static RuntimeAnimatorController BuildSingleClipController(string name, string fbxPath)
        {
            Directory.CreateDirectory("Assets/_Project/Animations");
            string path = $"Assets/_Project/Animations/{name}.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ac.layers[0].stateMachine;
            var st = sm.AddState("Loop");
            st.motion = LoadFirstClip(fbxPath);
            sm.defaultState = st;
            EditorUtility.SetDirty(ac);
            return ac;
        }

        private static AnimationClip LoadFirstClip(string fbxPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(fbxPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase));
        }

        private static GameObject SpawnVehicleClean(string prefabPath, string name, Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = SpawnPrefab(prefabPath, name, parent, pos, rot, Vector3.one);
            if (go == null) return null;

            // Desempacota instância para limpar de vez scripts HDRP ausentes (zero warnings no Console!)
            if (PrefabUtility.IsPartOfPrefabInstance(go))
            {
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            }
            foreach (var l in go.GetComponentsInChildren<Light>(true))
            {
                l.intensity = Mathf.Clamp(l.intensity, 0.5f, 3.0f);
                l.shadows = LightShadows.None;
            }
            IndustrialFactoryDetailsBuilder.AddBoundsBoxCollider(go);
            return go;
        }

        private static GameObject SpawnPrefab(string assetPath, string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            var pref = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (pref == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pref);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = localScale;

            // Garante colisor físico sólido em TODOS os móveis, racks, caixas, paletes, carrinhos e placas no chão!
            string low = assetPath.ToLowerInvariant();
            bool skipCollider = low.Contains("highbaylight") || low.Contains("floorline") || low.Contains("worker") || low.Contains("tablet")
                                || name.StartsWith("AGV_") || name.StartsWith("BufTote") || name.StartsWith("Palete_Saida") || name.StartsWith("Saida_Box");
            if (!skipCollider)
            {
                IndustrialFactoryDetailsBuilder.AddBoundsBoxCollider(inst);
            }
            return inst;
        }

        private static GameObject CreateRealPartPrefab(string outPrefabPath, string sourcePrefabPath, Material overrideMat, bool forceRed)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outPrefabPath) ?? "Assets/_Project/Prefabs");
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePrefabPath);
            GameObject tmp;
            if (src != null)
            {
                tmp = (GameObject)PrefabUtility.InstantiatePrefab(src);
                PrefabUtility.UnpackPrefabInstance(tmp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var t in tmp.GetComponentsInChildren<Transform>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                }
                var rends = tmp.GetComponentsInChildren<Renderer>(false);
                if (rends != null && rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    if (maxDim > 0.01f) tmp.transform.localScale = Vector3.one * (0.44f / maxDim);
                }
                if (forceRed)
                {
                    foreach (var r in tmp.GetComponentsInChildren<Renderer>()) r.sharedMaterial = overrideMat;
                }
                if (tmp.GetComponentInChildren<Collider>() == null)
                {
                    IndustrialFactoryDetailsBuilder.AddBoundsBoxCollider(tmp);
                }
            }
            else
            {
                tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tmp.transform.localScale = new Vector3(0.45f, 0.28f, 0.40f);
                tmp.GetComponent<Renderer>().sharedMaterial = overrideMat;
            }

            var rb = tmp.GetComponent<Rigidbody>();
            if (rb == null) rb = tmp.AddComponent<Rigidbody>();
            rb.mass = 2.0f;
            var prefab = PrefabUtility.SaveAsPrefabAsset(tmp, outPrefabPath);
            UObject.DestroyImmediate(tmp);
            return prefab;
        }

        private static Material MakePbrMat(string matName, Color tint, float metallic, float smoothness,
            string albedoPath, string normalPath, Vector2 tiling, float bumpScale = 0.6f)
        {
            var mat = MakeUrpSolid(matName, tint, metallic, smoothness);
            if (!string.IsNullOrEmpty(albedoPath))
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                if (tex != null)
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetTextureScale("_BaseMap", tiling);
                }
            }
            if (!string.IsNullOrEmpty(normalPath))
            {
                var nTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                if (nTex != null)
                {
                    mat.SetTexture("_BumpMap", nTex);
                    mat.SetTextureScale("_BumpMap", tiling);
                    mat.SetFloat("_BumpScale", bumpScale);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeUrpSolid(string matName, Color color, float metallic = 0.1f, float smoothness = 0.4f, bool emissive = false, float emissiveMul = 1.6f)
        {
            const string matDir = "Assets/_Project/Materials";
            Directory.CreateDirectory(matDir);
            string path = $"{matDir}/{matName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = existing != null ? existing : new Material(shader);
            mat.shader = shader;
            mat.shaderKeywords = Array.Empty<string>();
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * emissiveMul);
            }
            if (existing == null) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeTransparentGlass(string matName, Color color)
        {
            var mat = MakeUrpSolid(matName, color, 0.05f, 0.92f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) UObject.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Light CreateAndonLight(Transform parent, Vector3 localPos, Color col, bool enabled)
        {
            var lGo = new GameObject($"Andon_{col}");
            lGo.transform.SetParent(parent, false);
            lGo.transform.localPosition = localPos;
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = 2.2f;
            l.range = 4.2f;
            l.shadows = LightShadows.None;
            l.enabled = enabled;
            return l;
        }

        private static void SetProp(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
        }

        private static void SetProp(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        private static void SetRelFloat(SerializedProperty parent, string name, float value)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.floatValue = value;
        }

        private static void SetRelBool(SerializedProperty parent, string name, bool value)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.boolValue = value;
        }
    }
}
