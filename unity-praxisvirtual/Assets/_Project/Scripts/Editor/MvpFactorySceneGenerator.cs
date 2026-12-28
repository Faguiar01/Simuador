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
            // 0. Garante leitura do Building.fbx ANTES de instanciar qualquer objeto na cena e limpa malhas recortadas antigas
            IndustrialComplexBuilder.EnsureBuildingMeshReadable();
            IndustrialComplexBuilder.ResetCarvedMeshesFolder();
            VehicleMeshFactory.ResetVehicleMeshesForGeneration();

            // 1. Converte todos os materiais HDRP de UnityWarehouseSceneHDRP para URP Lit PBR
            HdrpToUrpMaterialConverter.ConvertAllWarehouseMaterials();

            // 2. Configura URP High-Visual Pipeline + SSAO + Post-Processing ACES + Skybox
            EnsureUrpHighVisualPipeline();
            VolumeProfile postProfile = EnsurePostProcessingProfile();

            // 3. Garante animações em loop e cria AnimatorControllers do Worker
            EnsureWorkerClipsLoop();
            var acPlayer = BuildPlayerAnimatorController();
            var acIdle = BuildSingleClipController("AC_WorkerIdle", $"{UwAnimDir}/Standing2.fbx");
            var acStand1 = BuildSingleClipController("AC_WorkerStand1", $"{UwAnimDir}/Standing1.fbx");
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
            var npcDlg = simMgrGo.AddComponent<NpcDialogOverlay>();
            npcDlg.jotaClient = jota;
            var senaiBrief = simMgrGo.AddComponent<TrainingBriefingModal>();
            senaiBrief.jotaClient = jota;
            simMgrGo.AddComponent<EpiDispenserModal>();
            simMgrGo.AddComponent<MaintenancePcmModal>();
            simMgrGo.AddComponent<InstrumentationLabModal>();
            simMgrGo.AddComponent<InjectionMachineModal>();
            simMgrGo.AddComponent<ProductionStationsModal>();
            simMgrGo.AddComponent<Audit5SModal>();
            simMgrGo.AddComponent<DiagnosticStopModal>();
            var hud = simMgrGo.AddComponent<MvpIndustrialHud>();
            hud.runner = runner;
            var audioEngine = simMgrGo.AddComponent<IndustrialAudioEngine>();
            audioEngine.runner = runner;

            // 9. Galpão 1 (Produção, Qualidade, Manutenção, PCP 2º Andar) + Passagem Leste aberta para o Galpão 2!
            GameObject gateB1 = BuildArchitecturalHall(root.transform, runner, jota, acIdle, acTablet2, mats, pal, out Bounds hall1Bounds);

            // 10. 3 Linhas de Produção Industriais Detalhadas + PhysX + IHM 4K Vivo + Operadores Animados (Galpão 1)
            audioEngine.conveyorAudioAnchors = BuildProductionLines(root.transform, runner, mats, pal, okPartPrefab, nokPartPrefab, acIdle);

            // 11. Sala de Qualidade B2 + Áreas Produtivas Complementares do Galpão 1 (DDS/Kaizen, Kit Massinha, Metrologia/SMED, Embalagem, Oficina SW) + Manutenção sob Mezanino!
            PopulateWarehouseSectors(root.transform, runner, mats, pal, acIdle, acPlayer, hall1Bounds.max.x);
            IndustrialComplexBuilder.BuildUnderMezzanineMaintenanceDept(root.transform, runner, jota, acIdle, acStand1, pal);

            // 11B. GALPÃO 2 — CENTRO LOGÍSTICO INTEGRADO (4 Ruas 8-vãos 100% cheias, Picking/Kanban HD, Posto WMS, CONAMA, 5 Docas, 2 Empilhadeiras e 4 Caminhões!)
            IndustrialComplexBuilder.BuildLogisticsHall2(root.transform,
                hall1Bounds.max.x, hall1Bounds.min.z, hall1Bounds.max.z,
                runner, jota, acIdle, acTablet2, acPlayer, pal,
                mats.FloorEpoxy, mats.WallConcrete, mats.WallCorrugated, mats.RoofDeck,
                mats.SteelColumn, mats.SkylightGlass, mats.SafetyOrange, mats.SafetyViolet);

            // 11C. ETAPA C — ÁREA EXTERNA, FACHADA SENAI / PRAXIS, PORTARIA PRINCIPAL, ESTACIONAMENTO & PÁTIO DE MANOBRA DE CARRETAS!
            ExteriorCampusBuilder.BuildExteriorCampus(root.transform, hall1Bounds, hall1Bounds.max.x + 68.0f, jota, acIdle, pal);

            // 12. AGV Autônomo (Palletrobot.prefab) em Rota Milk Run conectando Galpão 2 (Picking) <-> Galpão 1 (Linhas A/B/C)!
            audioEngine.agvAudioAnchor = BuildMilkRunAgv(root.transform, runner, mats, hall1Bounds.max.x);

            // 13. Dispenser Automático Realista de EPIs NR-06 [E] + Sala Fechada CCO 4.0 + Estações B2/B3/B4/B5 + Centro de Treinamento SENAI + Máquinas & Infraestrutura!
            BuildVestiarioStation(root.transform, gateB1, pal);
            BuildOfficeAndBlock2To5Stations(root.transform, runner, acIdle, acPlayer, mats, pal);
            SenaiTrainingCenterBuilder.BuildSenaiTrainingCenter(root.transform, runner, jota, acIdle, pal);
            IndustrialFactoryDetailsBuilder.BuildIndustrialMachinesAndInfrastructure(root.transform, runner, pal);

            // 14. 8 Pontos Modelo 5S / NR-23 (ENC 02/04/17) + 4 Chamados de Ronda de Paradas (EXCLUSIVO ENC 03)
            BuildObstacles5S(root.transform, mats);
            BuildDiagnosticStopsE03(root.transform);

            // 15. Chefias de Chão de Fábrica (Fernanda SST, Carlos Produção, Roberto 2º Turno — Helena PCP 2º andar, Marcos Manutenção e Juliana Logística já acoplados!)
            BuildChefiasNpcs(root.transform, jota, acIdle, acStand1, acTablet1, acTablet2);

            // 15B. Torna TODOS os Carrinhos Plataforma (Trolley), Gaiolas (Cart) e Paleteiras Manuais (HandPalletJack) interativos [E]!
            AttachInteractivePushCarts(root.transform);

            // 16. Avatar do Aprendiz (Worker.prefab Animado Idle/Walk!) + Câmera URP SMAA + Espaguete
            GameObject playerGo = BuildAnimatedPlayer(root.transform, runner, hud, acPlayer, mats);

            AssetDatabase.SaveAssets();
            var activeScene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene, "Assets/_Project/Scenes/PraxisVirtual_MVP.unity");
            Selection.activeGameObject = playerGo;
            Debug.Log("[PraxisVirtual] Complexo Industrial de 2 Galpões (Galpão 1 Produção + Galpão 2 Logística + 6 Chefias IA + 4 Caminhões) gerado com sucesso! Aperte PLAY (▶)!");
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

        private static GameObject BuildArchitecturalHall(Transform root, SimulationRunner runner, JotaRadioClient jota,
            RuntimeAnimatorController acIdle, RuntimeAnimatorController acTablet, ArchMaterials m,
            IndustrialFactoryDetailsBuilder.DetailPalette pal, out Bounds hall1Bounds)
        {
            var env = new GameObject("Galpao1_Arquitetura_Producao");
            env.transform.SetParent(root);

            // Tenta usar o Building.prefab REAL do pacote Unity Warehouse (escadas com corrimão sólido, escritório PCP 2º andar com porta única e passagem Leste aberta!)
            bool usedRealBuilding = IndustrialFactoryDetailsBuilder.TryBuildRealWarehouseShell(
                env.transform, runner, jota, acIdle, acTablet, pal, out hall1Bounds);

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

            // Faixas demarcatórias amarelas de segurança e áreas operacionais do Galpão 1 (contínuas até a passagem do Galpão 2!)
            BuildFloorMarkings(env.transform, m, hall1Bounds.max.x);

            // Complexo Setor 1 EXPANDIDO (13,7m x 13,9m — aproveitando toda a faixa ociosa até a parede Norte Z = -19.4!):
            // - Sala 1A (Leste: X -18.0..-13.5, Z -14.2..-5.5): Recepção & Integração SST (Eng. Fernanda + Bebedouro + Poltronas)
            // - Sala 1B (Oeste/Norte: X -27.2..-18.0, Z -14.2..-9.4 + Banheiros/Chuveiros Z -19.4..-14.2): Vestiário Industrial 100% FECHADO!
            // - Sala 1C (Saída: X -27.2..-18.0, Z -9.4..-5.5): Estação Moderna de EPIs NR-06 com Vitrine Iluminada -> Portão Bloco 1!
            var vestWalls = new GameObject("Divisorias_Vestiario_Qualidade");
            vestWalls.transform.SetParent(env.transform);

            // Envelope externo fechado até a parede Norte (Z = -19.4) e Oeste (X = -27.2)
            CreateBox("Vest_Parede_Oeste",  vestWalls.transform, new Vector3(-27.20f, 1.6f, -12.45f), new Vector3(0.18f, 3.2f, 14.0f), m.OfficeWall, true);
            CreateBox("Vest_Parede_Norte",  vestWalls.transform, new Vector3(-20.35f, 1.6f, -19.40f), new Vector3(13.8f, 3.2f, 0.18f), m.OfficeWall, true);
            CreateBox("Vest_Parede_LesteN", vestWalls.transform, new Vector3(-13.50f, 1.6f, -16.80f), new Vector3(0.18f, 3.2f,  5.3f), m.OfficeWall, true);
            CreateBox("Vest_Forro_Teto",    vestWalls.transform, new Vector3(-20.35f, 3.22f, -12.45f), new Vector3(13.85f, 0.12f, 14.05f), m.OfficeWall, true);

            // 4 Luminárias LED no forro + 2 Pontos de Luz internos bem distribuídos (respeitando orçamento URP!)
            CreateBox("Vest_Luminaria_1A",  vestWalls.transform, new Vector3(-15.75f, 3.14f, -9.85f),  new Vector3(1.6f, 0.04f, 0.55f), m.SkylightGlass, false);
            CreateBox("Vest_Luminaria_1B",  vestWalls.transform, new Vector3(-22.60f, 3.14f, -11.80f), new Vector3(2.0f, 0.04f, 0.55f), m.SkylightGlass, false);
            CreateBox("Vest_Luminaria_1C",  vestWalls.transform, new Vector3(-22.60f, 3.14f, -7.45f),  new Vector3(2.0f, 0.04f, 0.55f), m.SkylightGlass, false);
            CreateBox("Vest_Luminaria_WC",  vestWalls.transform, new Vector3(-20.35f, 3.14f, -16.80f), new Vector3(3.2f, 0.04f, 0.55f), m.SkylightGlass, false);

            var l1Go = new GameObject("Luz_Interna_Recepcao_1A");
            l1Go.transform.SetParent(vestWalls.transform);
            l1Go.transform.position = new Vector3(-15.75f, 2.85f, -9.85f);
            var l1 = l1Go.AddComponent<Light>();
            l1.type = LightType.Point; l1.color = new Color(0.97f, 0.98f, 1.0f); l1.intensity = 9.0f; l1.range = 12.0f; l1.shadows = LightShadows.None;

            var l2Go = new GameObject("Luz_Interna_Vestiario_1B_1C");
            l2Go.transform.SetParent(vestWalls.transform);
            l2Go.transform.position = new Vector3(-22.40f, 2.85f, -12.60f);
            var l2 = l2Go.AddComponent<Light>();
            l2.type = LightType.Point; l2.color = new Color(0.96f, 0.98f, 1.0f); l2.intensity = 11.5f; l2.range = 15.5f; l2.shadows = LightShadows.None;

            // Divisórias internas SÓLIDAS (Vestiário & Banheiros 100% privativos — ZERO vidro aberto para o vestiário!)
            // 1) Parede Norte da Recepção (Z=-14.2, X: -18.0..-13.5) + parede separando Banheiros/Chuveiros (Z=-14.2, X: -27.2..-18.0 com portal em X -21.2..-18.8!)
            CreateBox("Parede_Recepcao_Norte_1A", vestWalls.transform, new Vector3(-15.75f, 1.6f, -14.20f), new Vector3(4.55f, 3.2f, 0.16f), m.OfficeWall, true);
            CreateBox("Parede_WC_Sul_Oeste",      vestWalls.transform, new Vector3(-24.20f, 1.6f, -14.20f), new Vector3(6.00f, 3.2f, 0.16f), m.OfficeWall, true);
            CreateBox("Parede_WC_Sul_Leste",      vestWalls.transform, new Vector3(-18.40f, 1.6f, -14.20f), new Vector3(0.80f, 3.2f, 0.16f), m.OfficeWall, true);
            CreateBox("Verga_Portal_WC",          vestWalls.transform, new Vector3(-20.00f, 2.95f, -14.20f), new Vector3(2.45f, 0.50f, 0.16f), m.OfficeWall, false);

            // 2) Parede Leste-Oeste em Z=-9.4 separando Vestiário Fechado (1B) do Hall de Saída / Estação de EPIs (1C), com portal em X -23.8..-21.2!
            CreateBox("Parede_Vest_1B_1C_Oeste", vestWalls.transform, new Vector3(-25.50f, 1.6f, -9.40f), new Vector3(3.40f, 3.2f, 0.16f), m.OfficeWall, true);
            CreateBox("Parede_Vest_1B_1C_Leste", vestWalls.transform, new Vector3(-19.60f, 1.6f, -9.40f), new Vector3(3.20f, 3.2f, 0.16f), m.OfficeWall, true);
            CreateBox("Verga_Portal_1B_1C",      vestWalls.transform, new Vector3(-22.50f, 2.95f, -9.40f), new Vector3(2.65f, 0.50f, 0.16f), m.OfficeWall, false);

            // 3) Parede Norte-Sul em X=-18.0 separando Recepção 1A (Leste) do Vestiário 1B & Hall EPIs 1C (Oeste), com portal em Z -13.2..-10.6!
            CreateBox("Parede_1A_1B_Norte", vestWalls.transform, new Vector3(-18.00f, 1.6f, -13.70f), new Vector3(0.16f, 3.2f, 1.05f), m.OfficeWall, true);
            CreateBox("Parede_1A_1C_Sul",   vestWalls.transform, new Vector3(-18.00f, 1.6f,  -8.05f), new Vector3(0.16f, 3.2f, 5.15f), m.OfficeWall, true);
            CreateBox("Verga_Portal_1A_1B", vestWalls.transform, new Vector3(-18.00f, 2.95f, -11.90f), new Vector3(0.16f, 0.50f, 2.65f), m.OfficeWall, false);

            // Divisória Leste da Recepção SST (X=-13.5) dividida em Norte + Sul deixando vão aberto de 2,80 m (Z=-11.4..-8.6) p/ o Túnel Coberto do Centro SENAI!
            BuildGlassPartition(vestWalls.transform, "Div_Recepcao_Leste_N",  new Vector3(-13.50f, 0f, -12.80f), 2.80f, 90f, m);
            BuildGlassPartition(vestWalls.transform, "Div_Recepcao_Leste_S",  new Vector3(-13.50f, 0f,  -7.05f), 3.10f, 90f, m);
            CreateBox("Verga_Portal_Tunel_SST", vestWalls.transform, new Vector3(-13.50f, 2.98f, -10.00f), new Vector3(0.16f, 0.44f, 2.85f), m.OfficeWall, false);
            BuildGlassPartition(vestWalls.transform, "Div_Recepcao_Sul",      new Vector3(-15.75f, 0f, -5.50f), 4.5f,  0f, m);
            BuildGlassPartition(vestWalls.transform, "Div_EpiHall_Sul_Oeste", new Vector3(-24.45f, 0f, -5.50f), 5.5f,  0f, m);
            CreateBox("Div_EpiHall_Sul_Leste", vestWalls.transform, new Vector3(-18.35f, 1.6f, -5.50f), new Vector3(0.72f, 3.2f, 0.16f), m.OfficeWall, true);
            // (Antiga Div_Qual_Almox em X=5.80 substituída pela parede panorâmica de vidro Oeste do Centro de Treinamento SENAI em X=6.00!)

            // Porta Automática Biométrica NR-06 na saída da Estação de EPIs (X = -20.2, Z = -5.5):
            // Trava em VERMELHO sem EPI NR-06; após retirar EPIs no Dispenser, abre e FECHA automaticamente por sensor de presença!
            GameObject gateB1 = IndustrialComplexBuilder.BuildAutomaticSensorDoor(
                vestWalls.transform, "Portao_Bloco1_EPI", new Vector3(-20.2f, 0f, -5.5f), 0f, 2.95f, pal, requireBasicEpi: true, runner: runner);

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

        private static void BuildFloorMarkings(Transform parent, ArchMaterials m, float hall1MaxX)
        {
            var grp = new GameObject("Sinalizacao_Piso_5S");
            grp.transform.SetParent(parent);

            // Corredores principais Leste-Oeste do Galpão 1 + Anéis Transversais Norte↔Sul conectando 100% todas as faixas amarelas!
            float laneStart = -26.4f;
            float laneLen = Mathf.Max(58f, hall1MaxX - laneStart + 0.5f);
            float laneMid = (laneStart + hall1MaxX + 0.5f) * 0.5f;
            CreateBox("Faixa_Norte_A", grp.transform, new Vector3(laneMid, 0.015f, -4.5f), new Vector3(laneLen, 0.01f, 0.14f), m.SafetyYellow, false);
            CreateBox("Faixa_Norte_B", grp.transform, new Vector3(laneMid, 0.015f, -2.0f), new Vector3(laneLen, 0.01f, 0.14f), m.SafetyYellow, false);
            CreateBox("Faixa_Sul_A",   grp.transform, new Vector3(laneMid, 0.015f, 10.5f), new Vector3(laneLen, 0.01f, 0.14f), m.SafetyYellow, false);
            CreateBox("Faixa_Sul_B",   grp.transform, new Vector3(laneMid, 0.015f, 13.0f), new Vector3(laneLen, 0.01f, 0.14f), m.SafetyYellow, false);

            // Conexões transversais Norte ↔ Sul ligando os corredores (Oeste X=-26.4/-23.9 e Leste X=30.8/33.2) — anel viário fechado!
            CreateBox("Faixa_Lig_Oeste_Ext", grp.transform, new Vector3(-26.4f, 0.015f, 4.25f), new Vector3(0.14f, 0.01f, 17.64f), m.SafetyYellow, false);
            CreateBox("Faixa_Lig_Oeste_Int", grp.transform, new Vector3(-23.9f, 0.015f, 4.25f), new Vector3(0.14f, 0.01f, 12.64f), m.SafetyYellow, false);
            CreateBox("Faixa_Lig_Leste_Int", grp.transform, new Vector3( 30.8f, 0.015f, 4.25f), new Vector3(0.14f, 0.01f, 12.64f), m.SafetyYellow, false);
            CreateBox("Faixa_Lig_Leste_Ext", grp.transform, new Vector3( 33.2f, 0.015f, 4.25f), new Vector3(0.14f, 0.01f, 17.64f), m.SafetyYellow, false);

            // FAIXA EXCLUSIVA DO AGV MILK-RUN (Trilho Ciano dedicado separado da área de pedestres: Norte Z=-2.65, Sul Z=11.15, Oeste X=-25.15!)
            float agvLen = hall1MaxX + 12.2f - (-25.15f);
            float agvMidX = (-25.15f + hall1MaxX + 12.2f) * 0.5f;
            CreateBox("Pista_AGV_Excl_N_A", grp.transform, new Vector3(agvMidX, 0.017f, -3.15f), new Vector3(agvLen, 0.01f, 0.09f), m.SafetyCyan, false);
            CreateBox("Pista_AGV_Excl_N_B", grp.transform, new Vector3(agvMidX, 0.017f, -2.15f), new Vector3(agvLen, 0.01f, 0.09f), m.SafetyCyan, false);
            CreateBox("Pista_AGV_Excl_S_A", grp.transform, new Vector3(agvMidX, 0.017f, 10.65f), new Vector3(agvLen, 0.01f, 0.09f), m.SafetyCyan, false);
            CreateBox("Pista_AGV_Excl_S_B", grp.transform, new Vector3(agvMidX, 0.017f, 11.65f), new Vector3(agvLen, 0.01f, 0.09f), m.SafetyCyan, false);
            CreateBox("Pista_AGV_Excl_O_A", grp.transform, new Vector3(-25.65f, 0.017f,  4.25f), new Vector3(0.09f, 0.01f, 13.8f), m.SafetyCyan, false);
            CreateBox("Pista_AGV_Excl_O_B", grp.transform, new Vector3(-24.65f, 0.017f,  4.25f), new Vector3(0.09f, 0.01f, 13.8f), m.SafetyCyan, false);
            CreateBox("Pista_AGV_Excl_L_A", grp.transform, new Vector3(hall1MaxX + 11.7f, 0.017f, 4.25f), new Vector3(0.09f, 0.01f, 13.8f), m.SafetyCyan, false);
            CreateBox("Pista_AGV_Excl_L_B", grp.transform, new Vector3(hall1MaxX + 12.7f, 0.017f, 4.25f), new Vector3(0.09f, 0.01f, 13.8f), m.SafetyCyan, false);

            // Faixa de Pedestres exclusiva separada em verde no corredor Norte (Z=-4.05) e Sul (Z=12.45)!
            CreateBox("Faixa_Pedestre_Seg_N", grp.transform, new Vector3(laneMid, 0.016f, -4.05f), new Vector3(laneLen, 0.01f, 0.72f), m.SafetyGreen, false);
            CreateBox("Faixa_Pedestre_Seg_S", grp.transform, new Vector3(laneMid, 0.016f, 12.45f), new Vector3(laneLen, 0.01f, 0.72f), m.SafetyGreen, false);

            // Perímetro discreto dos setores do Galpão 1 (Setor 1 SST/Vestiário, Centro SENAI colado à Segurança e Sala Qualidade B2!)
            BuildFloorFrame(grp.transform, "Borda_S1_Vestiario",    new Vector3(-20.35f, 0.015f, -12.45f), 13.4f, 13.5f, m.SafetyCyan);
            // (Setores da Faixa Norte: Qualidade/Metrologia, CCO 4.0 e Lab Smart 4.0 agora são salas envidraçadas fechadas com fachada contínua!)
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
            var spineFlow = linesParent.AddComponent<ProductionSpineFlowController>();

            // Material Inox Escovado Brilhante limpo (sem textura escura!) para roletes livres gravitacionais e arcos fotoelétricos
            Shader rollerLit = Shader.Find("Universal Render Pipeline/Lit");
            if (rollerLit == null) rollerLit = Shader.Find("Standard");
            Material brightRollerInox = new Material(rollerLit);
            brightRollerInox.SetColor("_BaseColor", new Color(0.84f, 0.87f, 0.90f, 1f));
            brightRollerInox.SetFloat("_Metallic", 0.22f);
            brightRollerInox.SetFloat("_Smoothness", 0.50f);

            (string id, float x, float z, float yaw, string opName)[] lineDefs =
            {
                ("Linha_A", -14.5f, 3.8f, 90f, "Operador_LinhaA_Marcia"),
                ("Linha_B",   0.5f, 3.8f, 90f, "Operador_LinhaB_Tiago"),
                ("Linha_C",  15.5f, 3.8f, 90f, "Operador_LinhaC_Lucas")
            };
            var anchors = new Transform[lineDefs.Length];
            int idx = 0;

            foreach (var (lid, lx, lzPos, lyaw, opName) in lineDefs)
            {
                var lineGo = new GameObject(lid);
                lineGo.transform.SetParent(linesParent.transform);
                lineGo.transform.position = new Vector3(lx, 0f, lzPos);
                lineGo.transform.rotation = Quaternion.Euler(0f, lyaw, 0f);
                anchors[idx++] = lineGo.transform;

                // Moldura de piso da célula produtiva
                BuildFloorFrame(lineGo.transform, "Celula_Piso", new Vector3(0f, 0.008f, 0f), 6.2f, 10.6f, m.SafetyYellow);

                // Chassi metálico da esteira (longarinas, guias laterais inox, pés com sapatas, roletes + túneis de entrada/saída!)
                CreateBox("Longarina_Esq", lineGo.transform, new Vector3(-0.74f, 0.90f, 0f), new Vector3(0.10f, 0.22f, 8.8f), m.ConveyorFrame, false);
                CreateBox("Longarina_Dir", lineGo.transform, new Vector3( 0.74f, 0.90f, 0f), new Vector3(0.10f, 0.22f, 8.8f), m.ConveyorFrame, false);
                CreateBox("Guia_Inox_Esq", lineGo.transform, new Vector3(-0.68f, 1.07f, 0f), new Vector3(0.03f, 0.09f, 8.6f), m.SteelColumn, false);
                CreateBox("Guia_Inox_Dir", lineGo.transform, new Vector3( 0.68f, 1.07f, 0f), new Vector3(0.03f, 0.09f, 8.6f), m.SteelColumn, false);

                // Arco Fotoelétrico Aberto na Entrada (Z = -4.42): permite passagem livre e contínua vinda da Injetora ou dos Roletes FIFO!
                CreateBox("Entrada_Poste_Esq", lineGo.transform, new Vector3(-0.76f, 1.24f, -4.40f), new Vector3(0.08f, 0.72f, 0.12f), m.ConveyorFrame, false);
                CreateBox("Entrada_Poste_Dir", lineGo.transform, new Vector3( 0.76f, 1.24f, -4.40f), new Vector3(0.08f, 0.72f, 0.12f), m.ConveyorFrame, false);
                CreateBox("Entrada_Arco_Sup",  lineGo.transform, new Vector3( 0.00f, 1.58f, -4.40f), new Vector3(1.60f, 0.12f, 0.16f), m.SafetyBlue, false);
                CreateBox("Entrada_Sensor_OE", lineGo.transform, new Vector3(-0.68f, 1.18f, -4.34f), new Vector3(0.06f, 0.08f, 0.08f), m.SafetyYellow, false);
                CreateBox("Entrada_Sensor_OD", lineGo.transform, new Vector3( 0.68f, 1.18f, -4.34f), new Vector3(0.06f, 0.08f, 0.08f), m.SafetyYellow, false);
                CreateBox("Entrada_Motor",     lineGo.transform, new Vector3(-0.96f, 0.70f, -4.15f), new Vector3(0.28f, 0.28f, 0.42f), m.SteelColumn, false);
                CreateBox("Entrada_Rolo",      lineGo.transform, new Vector3( 0.00f, 0.92f, -4.35f), new Vector3(1.36f, 0.14f, 0.18f), brightRollerInox, false);

                // Transbordo de Saída aberto conectando fisicamente aos Roletes Gravitacionais FIFO (ou à Célula Robótica na Linha C!)
                CreateBox("Saida_Mesa_Roletes", lineGo.transform, new Vector3(0f, 0.90f, 4.44f), new Vector3(1.44f, 0.12f, 0.34f), m.ConveyorFrame, false);
                CreateBox("Saida_Rolo_Trans",   lineGo.transform, new Vector3(0f, 0.96f, 4.54f), new Vector3(1.32f, 0.07f, 0.09f), brightRollerInox, false);
                CreateBox("Saida_Pe_Esq",       lineGo.transform, new Vector3(-0.68f, 0.44f, 4.52f), new Vector3(0.08f, 0.88f, 0.08f), m.SteelColumn, false);
                CreateBox("Saida_Pe_Dir",       lineGo.transform, new Vector3( 0.68f, 0.44f, 4.52f), new Vector3(0.08f, 0.88f, 0.08f), m.SteelColumn, false);

                for (float lz = -4.0f; lz <= 4.0f; lz += 2.0f)
                {
                    CreateBox($"Pe_Esq_{lz}", lineGo.transform, new Vector3(-0.70f, 0.44f, lz), new Vector3(0.08f, 0.88f, 0.08f), m.SteelColumn, false);
                    CreateBox($"Pe_Dir_{lz}", lineGo.transform, new Vector3( 0.70f, 0.44f, lz), new Vector3(0.08f, 0.88f, 0.08f), m.SteelColumn, false);
                    CreateBox($"Travessa_{lz}", lineGo.transform, new Vector3(0f, 0.26f, lz), new Vector3(1.42f, 0.06f, 0.06f), m.SteelColumn, false);
                }

                // Correia com Rigidbody + ConveyorBeltPhysX + fluxo contínuo de peças pré-populadas!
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
                sp.transform.localPosition = new Vector3(0f, 1.25f, -3.7f);
                conv.spawnPoint = sp.transform;

                // Item #6: Gabinete Elétrico/CLP Industrial ALTO (Controller_1.prefab) em todas as 3 linhas (ZERO pedestal pequeno Controller_2/3!)
                var realCtrl = IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", $"Painel_CLP_Real_{lid}",
                    lineGo.transform, new Vector3(1.55f, 0f, -3.15f), 0f, 1.25f, true);
                if (realCtrl == null)
                {
                    CreateBox("Gabinete_CLP", lineGo.transform, new Vector3(1.55f, 0.95f, -3.2f), new Vector3(0.65f, 1.75f, 0.45f), m.ControlPanel, true);
                    CreateBox("Pedestal_CLP", lineGo.transform, new Vector3(1.55f, 0.06f, -3.2f), new Vector3(0.72f, 0.12f, 0.52f), m.SafetyYellow, false);
                }

                // Bancada de Apoio apenas na Fase 1 e Fase 2 (lado Norte livre); na Fase 3 removida para manter fluxo limpo até o Robô!
                if (lid != "Linha_C")
                {
                    SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Apoio", lineGo.transform,
                        new Vector3(2.05f, 0f, 1.2f), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
                }

                // SUPERMERCADO KANBAN FLOW-RACK (Point-of-Use Lean por fase!):
                // - Fase 1 (Linha A): NÃO usa supermercado de montagem (recebe PA66 da Central de Polímeros + Moldes da Mesa SMED!)
                // - Fase 2 (Linha B): Supermercado Principal Kanban (4 faixas BOM PV-400: Suporte SAE 1020, Parafusos M6, Anel NBR, Conector 24V)
                // - Fase 3 (Linha C): Mini-Supermercado de Fechamento & Embalagem (Tampas, Etiquetas QR e Caixas de Embarque)
                if (lid == "Linha_B" || lid == "Linha_C")
                {
                    bool isMainMarket = lid == "Linha_B";
                    float mLen = isMainMarket ? 4.40f : 2.20f;
                    int lanes = isMainMarket ? 4 : 2;
                    var market = new GameObject(isMainMarket ? "Supermercado_Kanban_LinhaB" : "Supermercado_Kanban_LinhaC");
                    market.transform.SetParent(lineGo.transform, false);
                    // localX = -2.55 -> World Z = 3.80 + 2.55 = 6.35 (atrás do operador Sul, abastecido pelo Corredor Sul / Milk-Run!)
                    market.transform.localPosition = new Vector3(-2.55f, 0f, isMainMarket ? 0.15f : -0.60f);

                    BuildFloorFrame(market.transform, "Faixa_Supermercado", new Vector3(0f, 0.008f, 0f), 1.25f, mLen + 0.35f, m.SafetyCyan);

                    // Colisor sólido completo do Flow-Rack Kanban (impede avatar/operador de entrar dentro da estante!)
                    var marketCol = market.AddComponent<BoxCollider>();
                    marketCol.center = new Vector3(0f, 0.96f, 0f);
                    marketCol.size   = new Vector3(0.92f, 1.92f, mLen + 0.10f);

                    // Colunas verticais do Flow-Rack Kanban (3 postes na Linha B, 2 na Linha C)
                    int cols = isMainMarket ? 3 : 2;
                    for (int c = 0; c < cols; c++)
                    {
                        float cz = Mathf.Lerp(-mLen * 0.5f, mLen * 0.5f, cols > 1 ? c / (float)(cols - 1) : 0.5f);
                        CreateBox($"Col_Op_{c}",  market.transform, new Vector3( 0.38f, 0.94f, cz), new Vector3(0.06f, 1.88f, 0.06f), m.ConveyorFrame, true);
                        CreateBox($"Col_Cor_{c}", market.transform, new Vector3(-0.38f, 1.02f, cz), new Vector3(0.06f, 2.04f, 0.06f), m.ConveyorFrame, true);
                        CreateBox($"Trav_Inf_{c}",market.transform, new Vector3( 0.00f, 0.18f, cz), new Vector3(0.80f, 0.05f, 0.05f), m.SteelColumn, false);
                        CreateBox($"Trav_Sup_{c}",market.transform, new Vector3( 0.00f, 1.86f, cz), new Vector3(0.80f, 0.05f, 0.05f), m.SteelColumn, false);
                    }

                    // 3 Prateleiras inclinadas por gravidade (caem para +localX = direção do operador!) + roletes internos + faixas Kanban
                    float[] shelfHeights = { 0.56f, 1.04f, 1.52f };
                    var slotList = new System.Collections.Generic.List<GameObject>(lanes * 2);
                    for (int s = 0; s < shelfHeights.Length; s++)
                    {
                        var deck = new GameObject($"Prateleira_Inclinada_{s}");
                        deck.transform.SetParent(market.transform, false);
                        deck.transform.localPosition = new Vector3(0f, shelfHeights[s], 0f);
                        // Rotação em Z (-10°) faz o lado +X (operador) ficar mais baixo que o lado -X (corredor de abastecimento)!
                        deck.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);

                        CreateBox("Base_Trilhos", deck.transform, Vector3.zero, new Vector3(0.82f, 0.04f, mLen), m.ConveyorFrame, false);
                        CreateBox("Batente_Op",   deck.transform, new Vector3( 0.40f, 0.055f, 0f), new Vector3(0.03f, 0.09f, mLen), m.SafetyYellow, false);

                        // Trilhos de roletes cinza/inox + divisórias de pistas Kanban + caixas KLT reais assentadas
                        for (int l = 0; l < lanes; l++)
                        {
                            float lzLane = Mathf.Lerp(-mLen * 0.5f + 0.52f, mLen * 0.5f - 0.52f, lanes > 1 ? l / (float)(lanes - 1) : 0.5f);
                            // Faixa Kanban visual (Verde = OK, Amarelo = Ponto Pedido no lote 2 da Linha B!)
                            Material kanbanMat = (isMainMarket && l == 2 && s == 1) ? m.SafetyYellow : m.SafetyGreen;
                            CreateBox($"Kanban_Strip_{s}_{l}", deck.transform, new Vector3(0.42f, 0.05f, lzLane), new Vector3(0.015f, 0.06f, 0.72f), kanbanMat, false);

                            // 2 Caixas KLT em fila por pista (uma na frente para o operador e uma reserva atrás!)
                            for (int depth = 0; depth < 2; depth++)
                            {
                                float dx = depth == 0 ? 0.17f : -0.19f;
                                var tote = IndustrialComplexBuilder.PlacePropCenteredAt(deck.transform, $"{WpPref}/StackingTote.prefab",
                                    $"KLT_{s}_{l}_{depth}", new Vector3(dx, 0.025f, lzLane), 0.54f);
                                if (tote == null)
                                    tote = CreateBox($"KLT_Box_{s}_{l}_{depth}", deck.transform, new Vector3(dx, 0.12f, lzLane), new Vector3(0.30f, 0.20f, 0.42f), m.SafetyBlue, false);
                                if (s == 1 && depth == 0) slotList.Add(tote);
                            }
                        }
                    }
                    conv.inputBufferVisualSlots = slotList.ToArray();

                    // Letreiro Kanban aéreo voltado ao Corredor Sul (-localX) e ao Operador (+localX)
                    string marketTitle = isMainMarket
                        ? "SUPERMERCADO KANBAN · FASE 2 (LINHA B)\nSAE 1020  |  M6×20  |  ANEL NBR  |  CONECTOR 24V"
                        : "SUPERMERCADO DE EMBALAGEM · FASE 3\nTAMPAS PV-400  |  ETIQUETAS QR  |  CAIXAS";
                    IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(market.transform, "Placa_Supermercado_Sul",
                        new Vector3(-0.38f, 2.34f, 0f), 90f, marketTitle, new Color(0.07f, 0.24f, 0.44f), mLen, 0.56f, false, pal);

                    // Interação [E] para auditar Kanban / reposição Milk-Run do supermercado + círculo azul fora da estante (no corredor Sul!)
                    var mInter = market.AddComponent<MvpInteractable>();
                    mInter.kind = InteractableKind.B2Conferencia;
                    mInter.itemId = isMainMarket ? "Supermercado_Kanban_LinhaB" : "Supermercado_Kanban_LinhaC";
                    mInter.displayLabel = isMainMarket
                        ? "Supermercado Kanban · Linha B (Abastecimento Kits PV-400)"
                        : "Supermercado Embalagem · Linha C (Tampas & Etiquetas QR)";
                    mInter.interactRadius = 3.5f;
                    var mMark = market.AddComponent<DiegeticStationMarker>();
                    mMark.ringRadius = 0.72f;
                    mMark.localOffset = new Vector3(-1.12f, 0.03f, 0f);
                }
                // Paletes intermediários removidos das Linhas A, B e C (WIP circula em fluxo contínuo pelos Roletes FIFO; paletização real acontece na Saída Leste da Célula Robótica NR-12!)
                conv.outputPalletVisualSlots = null;

                // Torre Andon Industrial de 3 cores com lentes HDR emissivas (zero Point Light extra -> respeita limite URP <= 8 luzes/objeto!)
                CreateBox("Torre_Andon_Poste", lineGo.transform, new Vector3(1.55f, 2.35f, -3.2f), new Vector3(0.08f, 1.25f, 0.08f), m.SteelColumn, false);
                var lVerde    = CreateBox("Lente_Verde",    lineGo.transform, new Vector3(1.55f, 2.75f, -3.2f), new Vector3(0.18f, 0.16f, 0.18f), m.SafetyGreen, false);
                var lAmarela  = CreateBox("Lente_Amarela",  lineGo.transform, new Vector3(1.55f, 2.95f, -3.2f), new Vector3(0.18f, 0.16f, 0.18f), m.SafetyYellow, false);
                var lVermelha = CreateBox("Lente_Vermelha", lineGo.transform, new Vector3(1.55f, 3.15f, -3.2f), new Vector3(0.18f, 0.16f, 0.18f), m.SafetyRed, false);
                conv.andonGreenLens = lVerde.GetComponent<Renderer>();
                conv.andonAmberLens = lAmarela.GetComponent<Renderer>();
                conv.andonRedLens   = lVermelha.GetComponent<Renderer>();

                // Operador de Linha Real com Uniforme Azul PRAXIS trabalhando na estação (na Linha B coloca 3 operadores na Célula Ergonômica NR-17!)
                SpawnStyledWorker(opName, lineGo.transform, new Vector3(-1.45f, 0f, 0.8f), Quaternion.Euler(0f, 88f, 0f),
                    new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.80f, 0.12f), acIdle, false, true);
                if (lid == "Linha_B")
                {
                    SpawnStyledWorker("Operadora_LinhaB_Camila", lineGo.transform, new Vector3(1.45f, 0f, -0.8f), Quaternion.Euler(0f, -92f, 0f),
                        new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.80f, 0.12f), acIdle, false, true, true);

                    // Onda 3 (Imagem 3): Estrutura tubular alumínio sobre a Linha B + LED + 6 Bins Coloridos Inclinados (Verde/Azul/Vermelho) + Cadeira Ergonômica NR-17!
                    var ergoRig = new GameObject("Portico_Ergonomico_PokaYoke_LinhaB");
                    ergoRig.transform.SetParent(lineGo.transform, false);
                    for (float pz = -2.8f; pz <= 2.8f; pz += 2.8f)
                    {
                        CreateBox($"Portico_Col_E_{pz:0}", ergoRig.transform, new Vector3(-0.76f, 1.56f, pz), new Vector3(0.06f, 1.32f, 0.06f), m.SteelColumn, false);
                        CreateBox($"Portico_Col_D_{pz:0}", ergoRig.transform, new Vector3( 0.76f, 1.56f, pz), new Vector3(0.06f, 1.32f, 0.06f), m.SteelColumn, false);
                        CreateBox($"Portico_Viga_{pz:0}",  ergoRig.transform, new Vector3( 0.00f, 2.22f, pz), new Vector3(1.58f, 0.06f, 0.06f), m.SteelColumn, false);
                    }
                    CreateBox("Portico_Long_E", ergoRig.transform, new Vector3(-0.76f, 2.22f, 0f), new Vector3(0.06f, 0.06f, 5.65f), m.SteelColumn, false);
                    CreateBox("Portico_Long_D", ergoRig.transform, new Vector3( 0.76f, 2.22f, 0f), new Vector3(0.06f, 0.06f, 5.65f), m.SteelColumn, false);
                    CreateBox("Portico_LED_B",  ergoRig.transform, new Vector3( 0.00f, 2.18f, 0f), new Vector3(0.18f, 0.03f, 5.20f), pal.SkylightEmissive, false);

                    Material[] binMats = { m.SafetyGreen, m.SafetyBlue, m.SafetyRed };
                    for (int bi = 0; bi < 6; bi++)
                    {
                        float bz = -2.25f + bi * 0.90f;
                        var bMat = binMats[bi % binMats.Length];
                        var binL = CreateBox($"Bin_KLT_L_{bi}", ergoRig.transform, new Vector3(-0.56f, 1.56f, bz), new Vector3(0.28f, 0.16f, 0.36f), bMat, false);
                        binL.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
                        var binR = CreateBox($"Bin_KLT_R_{bi}", ergoRig.transform, new Vector3( 0.56f, 1.56f, bz), new Vector3(0.28f, 0.16f, 0.36f), binMats[(bi + 1) % binMats.Length], false);
                        binR.transform.localRotation = Quaternion.Euler(0f, 0f,  18f);
                    }
                    CreateBox("Trilho_Bins_E", ergoRig.transform, new Vector3(-0.62f, 1.44f, 0f), new Vector3(0.08f, 0.05f, 5.5f), m.SteelColumn, false);
                    CreateBox("Trilho_Bins_D", ergoRig.transform, new Vector3( 0.62f, 1.44f, 0f), new Vector3(0.08f, 0.05f, 5.5f), m.SteelColumn, false);
                }

                // Monitor IHM 4K Vivo da Linha (Canvas World-Space nítido: OP, OEE, Ciclo, Buffer e OK/NOK!)
                IndustrialFactoryDetailsBuilder.BuildCanvasIhmMonitor(lineGo.transform, $"IHM_4K_{lid}", new Vector3(1.55f, 1.62f, -3.52f), 0f, 1.32f, 0.80f, runner, lid, pal);

                // Calha Desviadora Inox + Coletor Aberto de Rejeito NOK Poka-Yoke (substitui bloco vermelho sólido!)
                var rej = new GameObject("Calha_Rejeito_PokaYoke");
                rej.transform.SetParent(lineGo.transform, false);
                rej.transform.localPosition = new Vector3(1.32f, 0f, -1.65f);
                var chute = CreateBox("Calha_Inox", rej.transform, new Vector3(-0.34f, 0.72f, 0f), new Vector3(0.62f, 0.04f, 0.52f), m.SteelColumn, false);
                chute.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
                CreateBox("Coletor_Fundo", rej.transform, new Vector3(0.08f, 0.05f, 0f), new Vector3(0.62f, 0.06f, 0.78f), m.SafetyRed, true);
                CreateBox("Coletor_Esq",   rej.transform, new Vector3(-0.21f, 0.30f, 0f), new Vector3(0.05f, 0.48f, 0.78f), m.SafetyRed, false);
                CreateBox("Coletor_Dir",   rej.transform, new Vector3( 0.37f, 0.30f, 0f), new Vector3(0.05f, 0.48f, 0.78f), m.SafetyRed, false);
                CreateBox("Coletor_Frt",   rej.transform, new Vector3(0.08f, 0.30f, -0.37f), new Vector3(0.62f, 0.48f, 0.05f), m.SafetyRed, false);
                CreateBox("Coletor_Trs",   rej.transform, new Vector3(0.08f, 0.30f,  0.37f), new Vector3(0.62f, 0.48f, 0.05f), m.SafetyRed, false);
                IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(rej.transform, "Placa_Rejeito_NOK",
                    new Vector3(0.08f, 0.34f, -0.42f), 0f, "REJEITO NOK\nPOKA-YOKE", new Color(0.76f, 0.14f, 0.14f), 0.56f, 0.24f, false, pal);
            }

            // BUFFERS FIFO 1 & 2 -> ESTEIRAS DE ROLETES LIVRES INCLINADAS (ACUMULADORAS GRAVITACIONAIS)!
            // Conectam fisicamente Fase 1 (Linha A: X = -10.04) -> Fase 2 (Linha B: X = -3.92) e Fase 2 (X = +4.96) -> Fase 3 (X = +11.08),
            // eliminando mão de obra de transferência manual e mantendo fila visual FIFO real!
            float[] fifoXs = { -6.98f, 8.02f };
            for (int f = 0; f < fifoXs.Length; f++)
            {
                var fifo = new GameObject($"Buffer_FIFO_{f + 1}");
                fifo.transform.SetParent(linesParent.transform, false);
                fifo.transform.localPosition = new Vector3(fifoXs[f], 0f, 3.8f);

                const float spanX = 6.16f;
                const float widthZ = 1.24f;
                BuildFloorFrame(fifo.transform, "Borda_FIFO", new Vector3(0f, 0.008f, 0f), spanX + 0.24f, 2.30f, m.SafetyCyan);

                // Calha inclinada (caimento suave de ~0,9° Oeste -> Leste para peças rolarem por gravidade!)
                var inclinedBed = new GameObject($"Leito_Roletes_Inclinado_{f + 1}");
                inclinedBed.transform.SetParent(fifo.transform, false);
                inclinedBed.transform.localPosition = new Vector3(0f, 0.92f, 0f);
                inclinedBed.transform.localRotation = Quaternion.Euler(0f, 0f, -0.88f);

                // Longarinas laterais + guias inox de contenção + faixa amarela de segurança
                CreateBox("Longarina_N", inclinedBed.transform, new Vector3(0f, -0.02f, -widthZ * 0.5f), new Vector3(spanX, 0.14f, 0.08f), m.ConveyorFrame, true);
                CreateBox("Longarina_S", inclinedBed.transform, new Vector3(0f, -0.02f,  widthZ * 0.5f), new Vector3(spanX, 0.14f, 0.08f), m.ConveyorFrame, true);
                CreateBox("Guia_Inox_N", inclinedBed.transform, new Vector3(0f,  0.09f, -widthZ * 0.45f), new Vector3(spanX - 0.10f, 0.06f, 0.03f), brightRollerInox, false);
                CreateBox("Guia_Inox_S", inclinedBed.transform, new Vector3(0f,  0.09f,  widthZ * 0.45f), new Vector3(spanX - 0.10f, 0.06f, 0.03f), brightRollerInox, false);
                CreateBox("Faixa_Am_S",  inclinedBed.transform, new Vector3(0f, -0.02f,  widthZ * 0.54f), new Vector3(spanX - 0.04f, 0.03f, 0.02f), m.SafetyYellow, false);

                // 24 Roletes Cilíndricos Livres em Aço Inox Escovado ao longo de toda a extensão (6,16m)!
                const int rollerCount = 24;
                for (int r = 0; r < rollerCount; r++)
                {
                    float rx = Mathf.Lerp(-spanX * 0.5f + 0.14f, spanX * 0.5f - 0.14f, r / (float)(rollerCount - 1));
                    var rol = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    rol.name = $"Rolete_Livre_{r:00}";
                    rol.transform.SetParent(inclinedBed.transform, false);
                    rol.transform.localPosition = new Vector3(rx, 0.025f, 0f);
                    rol.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    rol.transform.localScale = new Vector3(0.068f, (widthZ - 0.12f) * 0.5f, 0.068f);
                    var rc = rol.GetComponent<Collider>();
                    if (rc != null) UObject.DestroyImmediate(rc);
                    rol.GetComponent<Renderer>().sharedMaterial = brightRollerInox;
                }

                // 4 Pares de pés metálicos ajustados ao desnível da rampa gravitacional
                float[] legXs = { -2.75f, -0.92f, 0.92f, 2.75f };
                for (int l = 0; l < legXs.Length; l++)
                {
                    float tLeg = Mathf.InverseLerp(-3.08f, 3.08f, legXs[l]);
                    float hLeg = Mathf.Lerp(0.92f, 0.82f, tLeg);
                    CreateBox($"Pe_FIFO_N_{l}", fifo.transform, new Vector3(legXs[l], hLeg * 0.5f, -widthZ * 0.48f), new Vector3(0.07f, hLeg, 0.07f), m.SteelColumn, false);
                    CreateBox($"Pe_FIFO_S_{l}", fifo.transform, new Vector3(legXs[l], hLeg * 0.5f,  widthZ * 0.48f), new Vector3(0.07f, hLeg, 0.07f), m.SteelColumn, false);
                    CreateBox($"Trav_FIFO_{l}", fifo.transform, new Vector3(legXs[l], 0.24f, 0f), new Vector3(0.05f, 0.05f, widthZ - 0.12f), m.SteelColumn, false);
                }

                // Barra LED de Lotação FIFO ao vivo + placa de controle visual (MAX 6 UN · ACÚMULO GRAVITACIONAL)
                var ledBar = CreateBox($"LED_Nivel_FIFO_{f + 1}", fifo.transform, new Vector3(0f, 0.80f, widthZ * 0.56f), new Vector3(1.85f, 0.06f, 0.03f), m.SafetyGreen, false);
                if (f == 0) spineFlow.fifo1LedBar = ledBar.GetComponent<Renderer>();
                else        spineFlow.fifo2LedBar = ledBar.GetComponent<Renderer>();

                // Pórtico metálico compacto fixado diretamente na longarina da esteira FIFO (nunca flutua!)
                CreateBox($"Haste_Placa_FIFO_O_{f + 1}", fifo.transform, new Vector3(-1.26f, 1.60f, 0f), new Vector3(0.055f, 1.48f, 0.055f), m.SteelColumn, false);
                CreateBox($"Haste_Placa_FIFO_L_{f + 1}", fifo.transform, new Vector3( 1.26f, 1.60f, 0f), new Vector3(0.055f, 1.48f, 0.055f), m.SteelColumn, false);
                IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(fifo.transform, $"Placa_FIFO_{f + 1}",
                    new Vector3(0f, 2.38f, 0f), 0f, $"BUFFER FIFO {f + 1}\nROLETES GRAVITACIONAIS (MAX 6)",
                    new Color(0.08f, 0.14f, 0.24f), 2.85f, 0.54f, false, pal);
            }

            // Painel Andon Aéreo Central do Miolo Produtivo (Imagem 3 & 4!)
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(linesParent.transform, "Painel_Andon_Central_Miolo",
                new Vector3(0.5f, 5.45f, 3.8f), 0f, "MIOLO CENTRAL · CHÃO PRODUTIVO\nOEE: 85,3%  |  GARGALO REAL: LINHA B  |  FLUXO CONTÍNUO",
                new Color(0.08f, 0.12f, 0.18f), 6.4f, 0.92f, true, pal);
            return anchors;
        }

        // =========================================================================
        // 5. ALMOXARIFADO, DOCAS, QUALIDADE, OFICINA LOTO & VEÍCULOS REAIS
        // =========================================================================

        private static void PopulateWarehouseSectors(Transform root, SimulationRunner runner, ArchMaterials m,
            IndustrialFactoryDetailsBuilder.DetailPalette pal, RuntimeAnimatorController acIdle, RuntimeAnimatorController acWalk, float hall1MaxX)
        {
            var props = new GameObject("Setores_Produtivos_Galpao1");
            props.transform.SetParent(root);

            // 1. SALA DE QUALIDADE / METROLOGIA & QUARENTENA (agora construída como sala envidraçada fechada em BuildOfficeAndBlock2To5Stations!)

            // 1B. Almoxarife MRO atendendo atrás do novo Balcão em L (X: -28.92, ao lado da passagem de pedestre livre!)
            SpawnStyledWorker("Almoxarife_MRO_Paulo", props.transform, new Vector3(-28.92f, 0f, 15.65f),
                Quaternion.Euler(0f, 180f, 0f), new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.78f, 0.12f), acIdle, false, true, false);

            // 1C. Transferência Fase 1 -> Fase 2 automatizada via Buffer FIFO 1 (Esteira de Roletes Gravitacionais Acumuladora — Lean zero mão de obra de transferência!)

            // 2. FAIXA SUL (Oeste -> Leste): TÉCNICOS DA SALA DE INSTRUMENTAÇÃO INDUSTRIAL & CONTROLE DE PROCESSOS (X: -24.2 .. -11.0, Z: +14.2 .. +20.6)
            // (A arquitetura fechada envidraçada, Porta Automática por Sensor, Planta Didática PID e Bancadas de Calibração são montadas em BuildInstrumentationAndProcessControlRoom!)
            SpawnStyledWorker("Instrumentista_Ricardo", props.transform, new Vector3(-18.70f, 0f, 17.25f),
                Quaternion.Euler(0f, 0f, 0f), new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.78f, 0.12f), acIdle, false, true, false);
            SpawnStyledWorker("Instrumentista_Diego", props.transform, new Vector3(-15.45f, 0f, 17.25f),
                Quaternion.Euler(0f, 0f, 0f), new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.78f, 0.12f), acIdle, false, true, false);

            // 3. FAIXA SUL (Centro-Oeste): SALA / LOUNGE ACONCHEGANTE DE DDS & KAIZEN (X: -10.80 .. -2.60, Z: +14.20 .. +19.65)
            //    Compacta e moderna em painel ripado de madeira — libera +5,4m em X [-2.60 .. +2.80] para novos setores futuros!
            IndustrialFactoryDetailsBuilder.BuildCozyDdsKaizenLounge(props.transform, acIdle, pal);

            // 4. FAIXA SUL-LESTE COMPLETA (X: -2.40 .. +38.20):
            //    1) Ferramentaria & Moldes SMED  2) Central de Polímeros PA66 (c/ patrulha!)  3) Lab. Ensaios Materiais  4) Retrabalho, Embalagem & Stretch -> G2!
            SouthEastIndustrialSectorsBuilder.BuildAllSouthEastSectors(props.transform, runner, acIdle, acWalk, pal);

            // 5. ITEM #7 — OPERADOR DE ABASTECIMENTO PATRULHANDO AO VIVO ENTRE GALPÃO 1 E GALPÃO 2!
            var patrolOp = SpawnStyledWorker("Operador_Logistica_Patrulha", props.transform,
                new Vector3(17.5f, 0f, -3.9f), Quaternion.identity,
                new Color(0.18f, 0.56f, 0.42f), new Color(0.95f, 0.78f, 0.10f), acWalk != null ? acWalk : acIdle, true, true, false);
            if (patrolOp != null)
            {
                var wp = patrolOp.AddComponent<NpcPatrolWalker>();
                wp.walkSpeed = 1.45f;
                wp.pauseAtPointSec = 2.6f;
                wp.waypoints = new[]
                {
                    new Vector3(17.5f, 0f, -4.1f),
                    new Vector3(hall1MaxX + 9.0f, 0f, -4.1f),
                    new Vector3(hall1MaxX + 9.0f, 0f, 12.2f),
                    new Vector3(17.5f, 0f, 12.2f)
                };
            }
        }

        private static Transform BuildMilkRunAgv(Transform root, SimulationRunner runner, ArchMaterials m, float hall1MaxX)
        {
            float agvEastX = hall1MaxX + 12.2f; // Entra até o Picking do Galpão 2 atravessando a passagem aberta!
            var agvGo = SpawnVehicleClean($"{UwMovPref}/Palletrobot.prefab", "AGV_MilkRun_Autonomo", root,
                new Vector3(agvEastX, 0f, -3.25f), Quaternion.Euler(0f, -90f, 0f));
            if (agvGo == null)
            {
                agvGo = CreateBox("AGV_MilkRun_Fallback", root, new Vector3(agvEastX, 0.22f, -3.25f), new Vector3(1.2f, 0.44f, 1.6f), m.SafetyYellow, false);
            }

            // Item #23: Mede exatamente o topo real do Palletrobot.prefab para encaixar o palete e as caixas 100% rentes (ZERO flutuação!)
            float robotTopY = 0.21f;
            var agvRends = agvGo.GetComponentsInChildren<Renderer>(false);
            if (agvRends != null && agvRends.Length > 0)
            {
                float maxY = agvRends[0].bounds.max.y;
                for (int i = 1; i < agvRends.Length; i++)
                    if (agvRends[i].bounds.max.y > maxY) maxY = agvRends[i].bounds.max.y;
                robotTopY = Mathf.Clamp(maxY - agvGo.transform.position.y, 0.14f, 0.28f);
            }

            // Palete + caixas KLT apoiados fisicamente sobre o deck do AGV (sem colisor nos itens filhos para nunca interferir)
            var palGo = SpawnPrefab($"{WpPref}/EuroPallet.prefab", "AGV_Palete", agvGo.transform,
                new Vector3(0f, robotTopY - 0.008f, 0f), Quaternion.identity, Vector3.one * 0.85f);
            var t1Go = SpawnPrefab($"{WpPref}/StackingTote.prefab", "AGV_Tote_1", agvGo.transform,
                new Vector3(-0.20f, robotTopY + 0.118f, 0f), Quaternion.identity, Vector3.one * 0.78f);
            var t2Go = SpawnPrefab($"{WpPref}/StackingTote.prefab", "AGV_Tote_2", agvGo.transform,
                new Vector3( 0.20f, robotTopY + 0.118f, 0f), Quaternion.identity, Vector3.one * 0.78f);
            foreach (var childObj in new[] { palGo, t1Go, t2Go })
            {
                if (childObj == null) continue;
                foreach (var c in childObj.GetComponentsInChildren<Collider>(true)) UObject.DestroyImmediate(c);
            }

            // Item #8: Colisor físico SÓLIDO no corpo do AGV para o avatar do aprendiz NUNCA passar por dentro do robô!
            var solidCol = agvGo.AddComponent<BoxCollider>();
            solidCol.center = new Vector3(0f, 0.44f, 0f);
            solidCol.size = new Vector3(1.06f, 0.88f, 1.34f);

            var beaconGo = new GameObject("AGV_Beacon");
            beaconGo.transform.SetParent(agvGo.transform, false);
            beaconGo.transform.localPosition = new Vector3(0f, 0.82f, 0.52f);
            var bLight = beaconGo.AddComponent<Light>();
            bLight.type = LightType.Point;
            bLight.color = new Color(1f, 0.65f, 0.05f);
            bLight.intensity = 1.6f;
            bLight.range = 4.5f;

            var patrol = agvGo.AddComponent<AgvMilkRunPatrol>();
            patrol.runner = runner;
            patrol.beaconLight = bLight;
            patrol.cruiseSpeed = 2.4f;
            // Rota Milk Run REAL trafegando EXCLUSIVAMENTE dentro da Pista Ciano dedicada do AGV (separada da faixa verde de pedestres!)
            patrol.waypoints = new[]
            {
                new Vector3(agvEastX, 0f, -2.65f),
                new Vector3(-25.15f,  0f, -2.65f),
                new Vector3(-25.15f,  0f, 11.15f),
                new Vector3(  0.50f,  0f, 11.15f),
                new Vector3(agvEastX, 0f, 11.15f)
            };
            return agvGo.transform;
        }

        // =========================================================================
        // 6. VESTIÁRIO NR-06 (DISPENSER REALISTA), 8 DESVIOS 5S & CHEFIAS RIGGED
        // =========================================================================

        private static void BuildVestiarioStation(Transform root, GameObject gateB1, IndustrialFactoryDetailsBuilder.DetailPalette pal)
        {
            // Máquina Dispenser Moderna de EPIs + Vitrine Iluminada posicionada NA SAÍDA (Hall 1C, X=-18.45, Z=-7.85, rotY=-90° olhando p/ Oeste -X)!
            IndustrialComplexBuilder.BuildRealisticEpiDispenser(root, new Vector3(-18.45f, 0f, -7.85f), -90f, gateB1, pal);
            // Mobília completa das 3 Zonas do Setor 1: 1A Recepção SST + 1B Vestiário/Banheiros/Chuveiros Fechados + 1C Hall EPIs!
            IndustrialComplexBuilder.BuildSector1ReceptionAndLockerDetails(root, pal);
        }

        private static void BuildOfficeAndBlock2To5Stations(Transform root, SimulationRunner runner,
            RuntimeAnimatorController acIdle, RuntimeAnimatorController acWalk, ArchMaterials m, IndustrialFactoryDetailsBuilder.DetailPalette pal)
        {
            var grp = new GameObject("Escritorio_CCO_e_Estacoes_B2_B5");
            grp.transform.SetParent(root);

            // (Armários numerados 01–06, bancos de troca, Espelho NR-06 e Recepção SST agora são montados por BuildSector1ReceptionAndLockerDetails!)

            // --- B) FAIXA NORTE COMPLETA: QUALIDADE/METROLOGIA + CCO 4.0 (SCADA) + LAB. SMART 4.0 ENVIDRAÇADOS ---
            IndustrialFactoryDetailsBuilder.BuildQualityMetrologyAndQuarantine(grp.transform, runner, acIdle, pal, out GameObject stB2Conf, out GameObject stB2Poka);
            AttachMission(stB2Conf, InteractableKind.B2Conferencia, "B2_CONF_OP", "Bloco 2 · Conferência de 6 Lotes contra OP (Qualidade / Metrologia)", m, new Vector3(0f, 1.35f, 0f));
            AttachMission(stB2Poka, InteractableKind.B2PokaYoke, "B2_POKAYOKE", "Bloco 2 · Implantar Poka-Yoke nas Esteiras (Qualidade)", m, new Vector3(0f, 1.35f, 0f));

            IndustrialFactoryDetailsBuilder.BuildEnclosedCcoOffice(grp.transform, runner, acIdle, acWalk, pal, out GameObject stSmart40, out GameObject stAudit);
            AttachMission(stSmart40, InteractableKind.B5Smart40Terminal, "B5_SMART40", "Bloco 5 · Terminal CLP Smart 4.0 & Copiloto IA (PraxisOS)", m, new Vector3(0f, 1.35f, 0f));
            AttachMission(stAudit, InteractableKind.B5Auditoria, "B5_AUDIT", "Bloco 5 · Auditoria Integrada MSEP (9/9) & Exportar .simlab", m, new Vector3(0f, 1.35f, 0f));

            IndustrialFactoryDetailsBuilder.BuildEnclosedSmart40Lab(grp.transform, runner, acIdle, pal);

            // --- D) BLOCO 3 — ERGONOMIA NR-17 (Fase 2 · Linha B Submontagem) — posicionada LIMPA fora do Supermercado Kanban! ---
            var stB3Ergo = CreateMissionNode(grp.transform, "Estacao_B3_Ergonomia", new Vector3(4.15f, 0f, 5.15f));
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

            var intErgo = AttachMission(stB3Ergo, InteractableKind.B3Ergonomia, "B3_ERGO", "Bloco 3 · Adequação Ergonômica NR-17 (Fase 2 · Linha B)", m, new Vector3(0f, 1.35f, 0f));
            intErgo.problemVisual = ergoAntes;
            intErgo.fixedVisual = ergoDepois;

            // --- E) BLOCO 4 — SETUP RÁPIDO SMED (Fase 1 · Linha A Injeção PA66) com ativos reais + Quadro Sombra 4K! ---
            var stB4Smed = CreateMissionNode(grp.transform, "Estacao_B4_SMED", new Vector3(-17.8f, 0f, 0.6f));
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

            var intSmed = AttachMission(stB4Smed, InteractableKind.B4Smed, "B4_MILKRUN_SMED", "Bloco 4 · Setup Rápido SMED (Fase 1 · Injetora Linha A)", m, new Vector3(0f, 1.4f, 0f));
            intSmed.problemVisual = smedAntes;
            intSmed.fixedVisual = smedDepois;

            // Placa de orientação NR-12 de EPI Obrigatório na Área de Produção / Setup SMED & Robô!
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(grp.transform, "Placa_NR12_EPI_Producao_SMED",
                new Vector3(0.5f, 3.45f, 0.6f), 0f,
                "FLUXO PRODUTIVO PV-400 (INJEÇÃO · SUBMONTAGEM · ROBÔ NR-12)\nEPI OBRIGATÓRIO: LUVAS ANTICORTE NÍVEL 5 (CA 35412)",
                new Color(0.10f, 0.36f, 0.64f), 4.20f, 0.66f, true, pal);
            // (Kanban/FIFO e Ecoponto CONAMA 275 agora moram no Galpão 2 Logística; Painel 380V LOTO agora mora na Subestação Real sob o Mezanino!)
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

            // Anel diegético luminoso no piso substitui Point Light extra (mantém orçamento URP <= 5 luzes/objeto!)
            var marker = go.AddComponent<DiegeticStationMarker>();
            marker.ringRadius = 1.15f;
            return inter;
        }

        private static void BuildObstacles5S(Transform root, ArchMaterials m)
        {
            // FÁBRICA MODELO 5S (Auditoria Positiva dos 5 Sensos — ZERO lixo, bloco ou quadrado verde sobreposto!):
            // O aprendiz percorre Galpão 1 e Galpão 2, posiciona-se no anel luminoso discreto (dourado -> verde)
            // diretamente diante do equipamento real e pressiona [E] para responder a vistoria interativa (Audit5SModal)!
            var obsParent = new GameObject("Auditoria_Modelo_5S_NR23");
            obsParent.transform.SetParent(root);

            (string id, string lbl, float x, float z)[] obsList =
            {
                ("Obs_Hidrante_01",          "Vistoriar 5S · Hidrante, Extintores & Rota de Fuga (NR-23)",        -28.70f,  -7.55f),
                ("Obs_CaixaCorredor_01",     "Vistoriar 5S · Faixa Exclusiva AGV & Corredor Pedestres",            -6.80f,  -4.05f),
                ("Obs_OleoPiso_01",          "Vistoriar 5S · Estação de Limpeza 5S & Piso Sem Vazamentos",        -28.55f, -17.00f),
                ("Obs_DescarteIrregular_01", "Vistoriar 5S · Central Ambiental Coleta Seletiva (CONAMA 275)",      49.50f,  13.95f),
                ("Obs_CarrinhoTravado_01",   "Vistoriar 5S · Supermercado Kanban & Pista Milk-Run",                 0.65f,   9.45f),
                ("Obs_FerramentaSolta_01",   "Vistoriar 5S · Quadro Sombra de Ferramentas (Manut. Mecânica)",     -34.15f,   5.15f),
                ("Obs_FioExposto_01",        "Vistoriar 5S · Eletrocalhas Aéreas & Cabos NR-10 (Manut. Elétrica)",-34.25f,  -1.35f),
                ("Obs_QuadroGestao_01",      "Vistoriar 5S · Lounge DDS, Quadro Kaizen & Gestão à Vista",          -5.85f,  18.65f)
            };

            foreach (var (oid, olbl, ox, oz) in obsList)
            {
                var oGo = new GameObject(oid);
                oGo.transform.SetParent(obsParent.transform);
                oGo.transform.position = new Vector3(ox, 0f, oz);

                var prob = new GameObject("Problema_Antes");
                prob.transform.SetParent(oGo.transform, false);
                prob.SetActive(false);

                var fix = new GameObject("Corrigido_Depois");
                fix.transform.SetParent(oGo.transform, false);

                // Anel circular diegético fino no piso (dourado enquanto pendente -> verde esmeralda após auditado!)
                // Sem quadrados verdes espessos sobrepostos aos quadros vermelhos NR-23 ou faixas de pedestres!
                var marker = oGo.AddComponent<DiegeticStationMarker>();
                marker.ringRadius = 0.66f;
                marker.localOffset = new Vector3(0f, 0.032f, 0f);
                marker.activeColor = new Color(0.98f, 0.72f, 0.14f, 0.90f);
                marker.doneColor   = new Color(0.06f, 0.76f, 0.50f, 0.80f);

                var inter = oGo.AddComponent<MvpInteractable>();
                inter.kind = InteractableKind.Obstacle5S;
                inter.itemId = oid;
                inter.displayLabel = olbl;
                inter.interactRadius = 2.4f;
                inter.problemVisual = prob;
                inter.fixedVisual = fix;
            }
        }

        private static void BuildDiagnosticStopsE03(Transform root)
        {
            // JORNADA GUIADA DE 1 LOTE PV-400 (OP-408) — EXCLUSIVO ENCONTRO 03 (B1_ANTES):
            // 8 Etapas numeradas em sequência (apenas o anel da etapa atual brilha no piso!):
            // 1) Docas Recebimento (G2) -> 2) Baia Controle WMS (saída G2) -> 3) Almoxarifado MRO (G1)
            // -> 4) PCP 2º Andar (Helena) -> 5) Fase 1 Injetora (150s) -> 6) Desvio Manutenção (45s)
            // -> 7) Desvio Qualidade (NOK 30s) -> 8) Expedição Final (G2 · 60s)
            var grp = new GameObject("Ronda_Paradas_E03");
            grp.transform.SetParent(root);

            // Posição real do Escritório PCP 2º Andar (no corredor aberto entre a porta e a Supervisora Helena!)
            Vector3 pcpPos = new Vector3(-34.20f, 3.06f, -9.60f);
            var helenaGo = GameObject.Find("NPC_Helena");
            var pcpDoorGo = GameObject.Find("Porta_Escritorio_PCP_2Andar");
            if (helenaGo != null && pcpDoorGo != null)
            {
                Vector3 hp = helenaGo.transform.position;
                Vector3 dp = pcpDoorGo.transform.position;
                pcpPos = new Vector3(Mathf.Lerp(hp.x, dp.x, 0.42f), hp.y, Mathf.Lerp(hp.z, dp.z, 0.42f));
            }
            else if (helenaGo != null)
            {
                Vector3 hp = helenaGo.transform.position;
                pcpPos = hp + helenaGo.transform.forward * 1.15f;
                pcpPos.y = hp.y;
            }

            // Posição real da Baia de Controle WMS no Galpão 2 (1,1 m à frente da entrada Sul aberta!)
            Vector3 wmsPos = new Vector3(43.20f, 0f, 8.25f);
            var wmsGo = GameObject.Find("G2_Posto_Controle_WMS");
            if (wmsGo != null)
            {
                Vector3 wp = wmsGo.transform.position;
                wmsPos = new Vector3(wp.x, 0f, wp.z + 3.45f);
            }

            (int seq, string id, string tag, string lbl, Vector3 pos)[] stops =
            {
                (1, "E03_Step_1_DocasG2",     "DOCAS G2",     "Etapa 1/8 · Docas Recebimento (Retirar Caixa MP PA66)",       new Vector3( 94.50f, 0f,    -9.80f)),
                (2, "E03_Step_2_BaiaWMS",     "BAIA WMS",     "Etapa 2/8 · Baia de Controle WMS (Aprovar Saída G2)",           wmsPos),
                (3, "E03_Step_3_AlmoxMRO",    "ALMOX MRO",    "Etapa 3/8 · Almoxarifado MRO (Entregar MP no Balcão)",          new Vector3(-28.90f, 0f,    13.45f)),
                (4, "E03_Step_4_PCP2Andar",   "PCP 2o ANDAR", "Etapa 4/8 · Escritório PCP 2º Andar (Programar OP-408)",        pcpPos),
                (5, "E03_Step_5_Fase1Inj",    "FASE 1 · 150s","Etapa 5/8 · Fase 1 Injetora PA66 (Parada Troca Molde 150 s)",   new Vector3(-22.60f, 0f,     5.75f)),
                (6, "E03_Step_6_Manutencao",  "MANUT · 45s",  "Etapa 6/8 · Manutenção Industrial (Desvio Gargalo Fase 2 · 45s)",new Vector3(-31.30f, 0f,    -9.50f)),
                (7, "E03_Step_7_Qualidade",   "QUALID · 30s", "Etapa 7/8 · Sala de Qualidade (Inspeção 3 Peças NOK · 30 s)",   new Vector3(  9.95f, 0f,    -9.10f)),
                (8, "E03_Step_8_ExpedicaoG2", "EXPEDICAO G2", "Etapa 8/8 · Expedição Final G2 (Entregar Lote PV-400 · 60 s)",  new Vector3( 92.50f, 0f,    11.40f))
            };

            foreach (var (seq, sid, tag, slbl, spos) in stops)
            {
                var sGo = new GameObject(sid);
                sGo.transform.SetParent(grp.transform);
                sGo.transform.position = spos;

                var marker = sGo.AddComponent<DiegeticStationMarker>();
                marker.ringRadius = 0.86f;
                marker.localOffset = new Vector3(0f, 0.036f, 0f);
                marker.activeColor = new Color(0.98f, 0.45f, 0.09f, 0.96f);
                marker.doneColor   = new Color(0.06f, 0.76f, 0.50f, 0.80f);
                marker.sequenceNumber = seq;
                marker.sequenceShortTag = tag;

                var inter = sGo.AddComponent<MvpInteractable>();
                inter.kind = InteractableKind.DiagnosticStopE03;
                inter.itemId = sid;
                inter.displayLabel = slbl;
                inter.interactRadius = 3.0f;
            }
        }

        private static void BuildChefiasNpcs(Transform root, JotaRadioClient jota,
            RuntimeAnimatorController acIdle, RuntimeAnimatorController acStand1, RuntimeAnimatorController acTablet1, RuntimeAnimatorController acTablet2)
        {
            var npcParent = new GameObject("Chefias_JOTA");
            npcParent.transform.SetParent(root);

            RuntimeAnimatorController acListen = BuildSingleClipController("AC_WorkerListen", $"{UwAnimDir}/Listening.fbx");

            // 1) Eng. Fernanda SENTADA na cadeira atrás da mesa da Recepção SST (Sala 1A), de frente para o aprendiz (+Z, rotY=0°), com cabelo castanho em coque!
            var fernandaGo = SpawnStyledWorker("NPC_Fernanda", npcParent.transform,
                new Vector3(-15.75f, -0.20f, -13.21f), Quaternion.Euler(0f, 0f, 0f),
                new Color(0.76f, 0.96f, 0.86f), new Color(0.16f, 0.76f, 0.34f), acIdle, false, true, true);
            if (fernandaGo != null)
            {
                var fCap = fernandaGo.GetComponent<CapsuleCollider>();
                if (fCap != null) UObject.DestroyImmediate(fCap);
                // Sem capacete dentro do escritório da Recepção (capacete verde real repousa sobre a mesa!)
                foreach (var r in fernandaGo.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    var matsR = r.sharedMaterials;
                    for (int mi = 0; mi < matsR.Length; mi++)
                    {
                        if (matsR[mi] != null && (matsR[mi].name.ToLowerInvariant().Contains("helnet") || matsR[mi].name.ToLowerInvariant().Contains("helmet")))
                            r.enabled = false;
                    }
                }
                var fStyle = fernandaGo.GetComponent<NpcAppearanceStyler>();
                if (fStyle != null) fStyle.wearingHelmet = false;
                var seatPose = fernandaGo.AddComponent<SeatedNpcPose>();
                seatPose.headPitchDeg = 3f;
                seatPose.typingAmplitudeDeg = 1.6f;

                var fMarker = fernandaGo.AddComponent<DiegeticStationMarker>();
                fMarker.ringRadius = 0.90f;
                fMarker.localOffset = new Vector3(0f, 0.23f, 1.38f);

                var fInter = fernandaGo.AddComponent<MvpInteractable>();
                fInter.kind = InteractableKind.ChefiaNpc;
                fInter.itemId = "NPC_Fernanda";
                fInter.displayLabel = "Falar com Fernanda (Eng. SST & Meio Ambiente)";
                fInter.interactRadius = 4.4f;
                fInter.npcPersona = "Fernanda (Eng. SST & Meio Ambiente)";
                fInter.jotaClient = jota;
            }

            // 2) Demais chefias no chão de fábrica (Carlos posicionado em área 100% aberta no corredor, LONGE da pilastra amarela!)
            (string id, string nome, float x, float z, float rotY, Color uniform, Color helmet, RuntimeAnimatorController ac, bool tablet, bool useWhiteFactoryCoat, bool isFemale)[] npcs =
            {
                ("NPC_Carlos",   "Carlos (Supervisor de Produção)",      -3.10f,  -0.95f, 180f, new Color(0.24f, 0.50f, 0.88f), new Color(0.14f, 0.38f, 0.86f), acStand1,  false, false, false),
                ("NPC_Roberto",  "Roberto (Líder do 2º Turno · DDS)",    -9.62f,  18.70f, 128f, new Color(0.14f, 0.36f, 0.68f), new Color(0.14f, 0.38f, 0.86f), acStand1,  false, true,  false)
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

                var nMark = npcGo.AddComponent<DiegeticStationMarker>();
                nMark.ringRadius = 0.86f;
                nMark.localOffset = new Vector3(0f, 0.032f, 0f);
                nMark.activeColor = new Color(0.24f, 0.78f, 0.98f, 0.88f);
            }
        }

        // =========================================================================
        // 7. AVATAR DO APRENDIZ ANIMADO (Worker.prefab) + CÂMERA SMAA
        // =========================================================================

        private static void AttachInteractivePushCarts(Transform root)
        {
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr == null || tr.GetComponent<PushCartInteractable>() != null || tr.GetComponent<MvpInteractable>() != null) continue;
                string ln = tr.name.ToLowerInvariant();
                if (ln.Contains("eletrico") || ln.Contains("golf") || ln.Contains("quarentena")
                    || ln.Contains("area_") || ln.Contains("zona_") || ln.Contains("setor_")
                    || ln.Contains("molde_antes") || ln.Contains("estante") || ln.Contains("rack")) continue;
                bool isTrolley = ln.Contains("trolley") || ln.Contains("carrinho_");
                bool isCage    = (ln.Contains("gaiola") && !ln.Contains("quarentena")) || ln.Contains("ferramentas_loto") || ln == "cart";
                bool isJack    = ln.Contains("paleteira") || ln.Contains("handpalletjack");
                if (!isTrolley && !isCage && !isJack) continue;
                // Evita anexar em sub-malhas internas
                if (tr.parent != null && tr.parent.GetComponentInParent<PushCartInteractable>() != null) continue;

                // CRÍTICO: Remove StaticEditorFlags (StaticBatching) de TODOS os filhos (ex.: Trolley.prefab vinha 100% static!)
                // para que o mesh do carrinho se mova ao empurrar [E] e o colisor acompanhe o carrinho sem jamais atravessar!
                foreach (var childTr in tr.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(childTr.gameObject, 0);

                // Garante BoxCollider sólido cobrindo a altura total do carrinho/gaiola (impede avatar entrar por dentro das barras!)
                bool hasSolidTallCol = false;
                foreach (var col in tr.GetComponentsInChildren<Collider>(true))
                {
                    if (col != null && !col.isTrigger && col.bounds.size.y >= 0.45f) { hasSolidTallCol = true; break; }
                }
                if (!hasSolidTallCol)
                {
                    foreach (var col in tr.GetComponentsInChildren<Collider>(true))
                        if (col != null) UObject.DestroyImmediate(col);
                    IndustrialFactoryDetailsBuilder.AddBoundsBoxCollider(tr.gameObject);
                }

                var pc = tr.gameObject.AddComponent<PushCartInteractable>();
                pc.cartLabel = isJack ? "Paleteira Manual Hidráulica"
                             : (isCage ? "Gaiola / Carrinho de Materiais" : "Carrinho Plataforma");
                pc.holdDistance = isJack ? 1.20f : (isCage ? 1.32f : 1.08f);

                var inter = tr.gameObject.AddComponent<MvpInteractable>();
                inter.kind = InteractableKind.PushCart;
                inter.itemId = $"Cart_{tr.name}";
                inter.displayLabel = $"Empurrar / Soltar {pc.cartLabel} [E]";
                inter.interactRadius = 2.6f;
                inter.pushCart = pc;
            }
        }

        private static GameObject BuildAnimatedPlayer(Transform root, SimulationRunner runner, MvpIndustrialHud hud,
            RuntimeAnimatorController acPlayer, ArchMaterials m)
        {
            var playerGo = new GameObject("Player_Avatar");
            playerGo.transform.SetParent(root);
            // Nasce na Área Externa (Praça de Entrada PRAXIS / SENAI) voltado para o Sul (+Z), de frente para a Marquise Principal!
            playerGo.transform.position = new Vector3(-12.35f, 0.08f, -29.20f);
            playerGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.78f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.90f, 0f);
            cc.skinWidth = 0.01f;
            cc.slopeLimit = 68f;
            cc.stepOffset = 0.44f;

            // Avatar começa na Recepção SST em ROUPA CIVIL (SEM capacete e SEM EPIs!) até se trocar no Vestiário NR-06!
            var workerVisual = SpawnStyledWorker("Worker_Player_Model", playerGo.transform, Vector3.zero, Quaternion.identity,
                new Color(0.74f, 0.78f, 0.83f), new Color(0.96f, 0.78f, 0.10f), acPlayer, false, true, false);
            if (workerVisual != null)
            {
                foreach (var r in workerVisual.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    var matsR = r.sharedMaterials;
                    for (int mi = 0; mi < matsR.Length; mi++)
                    {
                        if (matsR[mi] != null && (matsR[mi].name.ToLowerInvariant().Contains("helnet") || matsR[mi].name.ToLowerInvariant().Contains("helmet")))
                            r.enabled = false;
                    }
                }
            }
            var animator = workerVisual != null ? workerVisual.GetComponentInChildren<Animator>() : null;

            // Materiais PBR claros aplicados caso equipe EPI sem customização prévia
            string playerMatBase = AssetDatabase.LoadAssetAtPath<GameObject>($"{UfMovPref}/Worker.prefab") != null
                ? $"{UfMovPref}".Replace("/Prefabs", "/Materials")
                : $"{UwMovPref}".Replace("/Prefabs", "/Materials");
            Material epiBodyMat   = CreateTintedWorkerMaterial("Mat_Player_EPI_OK_Body",   $"{playerMatBase}/Worker_Body.mat",   new Color(0.18f, 0.44f, 0.86f));
            Material epiHelmetMat = CreateTintedWorkerMaterial("Mat_Player_EPI_OK_Helmet", $"{playerMatBase}/Worker_Helnet.mat", new Color(0.96f, 0.78f, 0.10f));

            var lineGoSp = new GameObject("Spaghetti_LineRenderer");
            lineGoSp.transform.SetParent(root);
            lineGoSp.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var lr = lineGoSp.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.TransformZ;
            lr.startWidth = 0.06f;
            lr.endWidth = 0.06f;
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
            mainCam.farClipPlane = 240f;
            mainCam.transform.position = new Vector3(-14.2f, 2.25f, -6.7f);
            mainCam.transform.LookAt(new Vector3(-15.6f, 1.20f, -11.4f));
            var camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;

            playerGo.AddComponent<PlayerEpiVisualController>();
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

        internal static GameObject SpawnStyledWorker(string name, Transform parent, Vector3 localPos, Quaternion localRot,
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

            if (isFemale && !hasCustomFemale && name != "Worker_Player_Model")
            {
                var st = inst.AddComponent<NpcAppearanceStyler>();
                st.isFemale = true;
                st.wearingHelmet = true; // Fernanda/analistas sem capacete ajustam para false!
                st.hairToneName = name.Contains("Helena") ? "Preto" : "Castanho";
                st.hairColor = name.Contains("Helena") ? new Color(0.12f, 0.10f, 0.09f) : new Color(0.24f, 0.14f, 0.08f);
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

        internal static GameObject SpawnVehicleCleanPublic(string prefabPath, string name, Transform parent, Vector3 pos, Quaternion rot)
        {
            return SpawnVehicleClean(prefabPath, name, parent, pos, rot);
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
