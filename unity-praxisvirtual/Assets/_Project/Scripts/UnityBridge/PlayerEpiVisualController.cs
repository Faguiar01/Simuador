using System.Collections.Generic;
using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controla em tempo real a aparência 3D REALISTA do Avatar do Aprendiz (ZERO blocos/cubos primitivos!):
    /// - Início na Recepção SST (sem EPI): textura PBR de roupa civil casual (camisa clara + jeans), tênis casual claro, SEM capacete e SEM acessórios!
    /// - Kit Básico NR-06 (Vestiário):
    ///   * Uniforme operacional PBR real na cor escolhida no Login
    ///   * Botina de Segurança NR-06 (textura PBR real couro preto + biqueira reforçada c/ costura amarela direto na malha da bota — ZERO cubos!)
    ///   * Óculos Policarbonato Wrap-Around (malha curva translúcida suave com hastes anatômicas — ZERO barras quadradas!)
    ///   * Protetor Auricular Concha 19 dB (conchas elipsoidais suaves + arco semicircular contínuo rente à cabeça; adapta-se ao capacete sem clipar!)
    /// - EPIs Específicos por Setor:
    ///   1) NR-11: Capacete real Worker_Helnet + textura PBR de Colete Refletivo Alta Visibilidade composta direto sobre Worker_Body (ZERO clipping!)
    ///   2) NR-10: Material PBR borracha isolante laranja-âmbar direto na malha anatômica de 5 dedos Worker_Hand (ZERO cilindros!)
    ///   3) NR-12: Material PBR Kevlar/Nitrílica grafite escuro direto na malha Worker_Hand
    ///   4) CONAMA 275: Concha curva anatômica de Respirador PFF2 suave no rosto + Luva Nitrílica Química verde na malha Worker_Hand
    /// </summary>
    public sealed class PlayerEpiVisualController : MonoBehaviour
    {
        private static readonly Color GloveNr10Color = new Color(0.92f, 0.40f, 0.05f);
        private static readonly Color GloveNr12Color = new Color(0.24f, 0.27f, 0.32f);
        private static readonly Color GloveChemColor = new Color(0.09f, 0.58f, 0.36f);

        private readonly List<Renderer> _helmetRenderers = new List<Renderer>();
        private readonly List<Material> _bodyMats = new List<Material>();
        private readonly List<Texture>  _origBodyTexs = new List<Texture>();
        private readonly List<Material> _helmetMats = new List<Material>();
        private readonly List<Material> _bootMats = new List<Material>();
        private readonly List<Texture>  _origBootTexs = new List<Texture>();
        private readonly List<Material> _handMats = new List<Material>();
        private readonly List<Color>    _origHandColors = new List<Color>();
        private readonly List<Material> _headMats = new List<Material>();
        private readonly List<Material> _proceduralMats = new List<Material>();
        private readonly List<Mesh>     _proceduralMeshes = new List<Mesh>();

        private Texture2D _texBodyCivil;
        private Texture2D _texBodyUniformLogo;
        private Texture2D _texBodyHiVis;
        private Texture2D _texBootCivil;
        private Texture2D _texBootNr06;
        private readonly Dictionary<string, Texture2D> _headHairTexs = new Dictionary<string, Texture2D>();
        private readonly List<Texture> _origHeadTexs = new List<Texture>();

        private Renderer _headRenderer;
        private Transform _visualModelRoot;
        private bool _initialized;
        private bool _hiddenForFirstPerson;

        // Estado atual de EPIs vestidos e aparência personalizada no Login
        private bool _uniformChangedInLocker;
        private bool _basicEquipped;
        private bool _hasNr11HelmetVest;
        private bool _hasNr10Gloves;
        private bool _hasNr12Gloves;
        private bool _hasConamaRespirator;

        private bool   _isFemaleAvatar;
        private Color  _skinTint     = Color.white;
        private string _hairToneName = "Castanho";
        private Color  _uniformColor = new Color(0.18f, 0.44f, 0.86f);
        private Color  _helmetColor  = new Color(0.96f, 0.78f, 0.10f);

        // Acessórios faciais/auditivos em malhas curvas suaves (montados no osso Head — ZERO peruca plástica!)
        private GameObject _glassesGroup;
        private GameObject _earDefendersGroup;
        private GameObject _earHeadbandGo;
        private GameObject _respiratorGroup;

        public void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;

            _texBodyCivil       = Resources.Load<Texture2D>("Textures/EPI/Worker_Body_SenaiStudent");
            if (_texBodyCivil == null) _texBodyCivil = Resources.Load<Texture2D>("Textures/EPI/Worker_Body_Civil");
            _texBodyUniformLogo = Resources.Load<Texture2D>("Textures/EPI/Worker_Body_UniformLogo");
            _texBodyHiVis       = Resources.Load<Texture2D>("Textures/EPI/Worker_Body_HiVisVest");
            _texBootCivil       = Resources.Load<Texture2D>("Textures/EPI/Worker_Boots_CivilSneaker");
            _texBootNr06        = Resources.Load<Texture2D>("Textures/EPI/Worker_Boots_CompositeNR06");

            string[] hairNames = { "Preto", "Castanho", "Loiro", "Ruivo", "Grisalho" };
            for (int h = 0; h < hairNames.Length; h++)
            {
                var tex = Resources.Load<Texture2D>($"Textures/EPI/Worker_Head_{hairNames[h]}");
                if (tex != null) _headHairTexs[hairNames[h]] = tex;
            }

            CacheWorkerRenderersAndMaterials();
            BuildSmoothHeadGear();
            ApplyAllVisualStates();
        }

        private void Start()
        {
            InitializeIfNeeded();
        }

        private void OnDestroy()
        {
            DestroyMatList(_bodyMats);
            DestroyMatList(_helmetMats);
            DestroyMatList(_bootMats);
            DestroyMatList(_handMats);
            DestroyMatList(_headMats);
            DestroyMatList(_proceduralMats);
            for (int i = 0; i < _proceduralMeshes.Count; i++)
                if (_proceduralMeshes[i] != null) Destroy(_proceduralMeshes[i]);
            _proceduralMeshes.Clear();
        }

        private static void DestroyMatList(List<Material> list)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null) Destroy(list[i]);
            list.Clear();
        }

        public void SetUniformPreset(Color bodyTint, Color helmetTint)
        {
            InitializeIfNeeded();
            _uniformColor = bodyTint;
            _helmetColor = helmetTint;
            ApplyAllVisualStates();
        }

        public void SetAppearance(bool isFemale, Color skinTint, string hairToneName)
        {
            InitializeIfNeeded();
            _isFemaleAvatar = isFemale;
            _skinTint = skinTint;
            _hairToneName = string.IsNullOrEmpty(hairToneName) ? "Castanho" : hairToneName;
            ApplyAllVisualStates();
        }

        public void SetUniformChangedInLocker(bool changed)
        {
            InitializeIfNeeded();
            _uniformChangedInLocker = changed;
            ApplyAllVisualStates();
        }

        public bool IsUniformChanged => _uniformChangedInLocker || _basicEquipped;

        public void SyncFromSession(SimSessionState session)
        {
            InitializeIfNeeded();
            if (session == null)
            {
                _uniformChangedInLocker = false;
                _basicEquipped = false;
                _hasNr11HelmetVest = false;
                _hasNr10Gloves = false;
                _hasNr12Gloves = false;
                _hasConamaRespirator = false;
            }
            else
            {
                bool epiReturned     = SectorEpiCatalog.HasSpecificEpi(session, SectorEpiCatalog.KeyEpiDevolvidoTurno);
                _basicEquipped       = session.epiEquipado && !epiReturned;
                _uniformChangedInLocker = SectorEpiCatalog.HasSpecificEpi(session, SectorEpiCatalog.KeyUniformeVestido) || _basicEquipped;
                _hasNr11HelmetVest   = _basicEquipped && SectorEpiCatalog.HasSpecificEpi(session, SectorEpiCatalog.KeyNr11HelmetVest);
                _hasNr10Gloves       = _basicEquipped && SectorEpiCatalog.HasSpecificEpi(session, SectorEpiCatalog.KeyNr10InsulatingGlv);
                _hasNr12Gloves       = _basicEquipped && SectorEpiCatalog.HasSpecificEpi(session, SectorEpiCatalog.KeyNr12CutGloves);
                _hasConamaRespirator = _basicEquipped && SectorEpiCatalog.HasSpecificEpi(session, SectorEpiCatalog.KeyConamaRespirator);
            }
            ApplyAllVisualStates();
        }

        public void SetBasicEquipped(bool equipped)
        {
            InitializeIfNeeded();
            _basicEquipped = equipped;
            if (equipped) _uniformChangedInLocker = true;
            else
            {
                _uniformChangedInLocker = false;
                _hasNr11HelmetVest = false;
                _hasNr10Gloves = false;
                _hasNr12Gloves = false;
                _hasConamaRespirator = false;
            }
            ApplyAllVisualStates();
        }

        public void SetHiddenForFirstPerson(bool hidden)
        {
            InitializeIfNeeded();
            _hiddenForFirstPerson = hidden;
            ApplyAllVisualStates();
        }

        public void SetMirrorRenderOverride(bool forceVisible)
        {
            if (!_hiddenForFirstPerson) return;
            ApplyAllVisualStates(forceVisibleInMirror: forceVisible);
        }

        private void CacheWorkerRenderersAndMaterials()
        {
            if (transform.childCount > 0) _visualModelRoot = transform.GetChild(0);
            var renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                if (r == null) continue;
                var shared = r.sharedMaterials;
                if (shared == null || shared.Length == 0) continue;

                bool hasHelmet = false, hasBody = false, hasBoots = false, hasHand = false, hasHead = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    string mn = shared[i].name.ToLowerInvariant();
                    if (mn.Contains("helnet") || mn.Contains("helmet")) hasHelmet = true;
                    else if (mn.Contains("body")) hasBody = true;
                    else if (mn.Contains("boot") || mn.Contains("shoe")) hasBoots = true;
                    else if (mn.Contains("hand")) hasHand = true;
                    else if (mn.Contains("head")) hasHead = true;
                }

                if (hasHelmet) _helmetRenderers.Add(r);
                if (hasHead && _headRenderer == null) _headRenderer = r;

                if (!hasHelmet && !hasBody && !hasBoots && !hasHand && !hasHead) continue;

                var inst = r.materials; // Instancia uma única vez para troca dinâmica PBR limpa
                for (int i = 0; i < inst.Length; i++)
                {
                    if (inst[i] == null) continue;
                    string mn = inst[i].name.ToLowerInvariant();
                    if (mn.Contains("helnet") || mn.Contains("helmet")) _helmetMats.Add(inst[i]);
                    else if (mn.Contains("body"))
                    {
                        _bodyMats.Add(inst[i]);
                        _origBodyTexs.Add(GetBaseTex(inst[i]));
                    }
                    else if (mn.Contains("boot") || mn.Contains("shoe"))
                    {
                        _bootMats.Add(inst[i]);
                        _origBootTexs.Add(GetBaseTex(inst[i]));
                    }
                    else if (mn.Contains("head"))
                    {
                        _headMats.Add(inst[i]);
                        _origHeadTexs.Add(GetBaseTex(inst[i]));
                    }
                    else if (mn.Contains("hand"))
                    {
                        _handMats.Add(inst[i]);
                        Color orig = inst[i].HasProperty("_BaseColor") ? inst[i].GetColor("_BaseColor")
                            : (inst[i].HasProperty("_Color") ? inst[i].GetColor("_Color") : Color.white);
                        _origHandColors.Add(orig);
                    }
                }
            }
        }

        private void BuildSmoothHeadGear()
        {
            var anim = GetComponentInChildren<Animator>();
            Transform headBone = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            if (headBone == null) return;

            // Mede bounds reais da cabeça na pose inicial para encaixe anatômico justo (zero flutuação!)
            Vector3 headCenterWorld = headBone.position + transform.up * 0.105f;
            float headHalfW = 0.080f, headHalfH = 0.112f, headHalfD = 0.095f;
            if (_headRenderer != null)
            {
                Bounds hb = _headRenderer.bounds;
                if (hb.size.y > 0.10f && hb.size.y < 0.45f)
                {
                    headCenterWorld = hb.center;
                    headHalfW = Mathf.Clamp(hb.extents.x, 0.072f, 0.095f);
                    headHalfH = Mathf.Clamp(hb.extents.y, 0.095f, 0.135f);
                    headHalfD = Mathf.Clamp(hb.extents.z, 0.082f, 0.115f);
                }
            }

            var anchorGo = new GameObject("EPI_Head_Anchor");
            anchorGo.transform.SetParent(headBone, false);
            anchorGo.transform.position = headCenterWorld;
            anchorGo.transform.rotation = transform.rotation; // +Z = rosto, +Y = topo, +X = orelha dir
            Transform headAnchor = anchorGo.transform;

            Material matDarkFrame   = MakeLitMat(new Color(0.10f, 0.12f, 0.15f), 0.18f, 0.62f);
            Material matOrangeCup   = MakeLitMat(new Color(0.92f, 0.36f, 0.05f), 0.08f, 0.58f);
            Material matSoftCushion = MakeLitMat(new Color(0.06f, 0.07f, 0.08f), 0.02f, 0.28f);
            Material matGlassLens   = MakeTransparentLensMat(new Color(0.80f, 0.94f, 1.00f, 0.32f));
            Material matPff2White   = MakeLitMat(new Color(0.91f, 0.93f, 0.95f), 0.02f, 0.22f);
            Material matPff2Valve   = MakeLitMat(new Color(0.28f, 0.33f, 0.40f), 0.30f, 0.55f);
            Material matPff2Clip    = MakeLitMat(new Color(0.78f, 0.82f, 0.86f), 0.78f, 0.82f);
            Material matPff2Strap   = MakeLitMat(new Color(0.12f, 0.46f, 0.84f), 0.04f, 0.35f);

            // =========================================================================
            // 1. ÓCULOS DE PROTEÇÃO POLICARBONATO WRAP-AROUND (CURVOS SUAVES — CA 11268)
            // =========================================================================
            _glassesGroup = new GameObject("EPI_Oculos_Policarbonato_Smooth");
            _glassesGroup.transform.SetParent(headAnchor, false);
            float eyeY = headHalfH * 0.09f;
            float eyeZ = headHalfD * 0.90f;

            Mesh lensMesh = SmoothEpiMeshBuilder.BuildWrapGlassesLensMesh(0.092f, 54f, 0.042f, 0.0035f, 28);
            AttachMesh("Viseira_Policarbonato", _glassesGroup.transform, lensMesh, new Vector3(0f, eyeY, eyeZ + 0.012f), Quaternion.identity, matGlassLens);

            // Aro superior slim seguindo a curvatura exata da viseira
            Vector3[] browArc = new Vector3[17];
            for (int i = 0; i < browArc.Length; i++)
            {
                float a = Mathf.Lerp(-55f, 55f, i / (float)(browArc.Length - 1)) * Mathf.Deg2Rad;
                browArc[i] = new Vector3(Mathf.Sin(a) * 0.094f, eyeY + 0.021f, Mathf.Cos(a) * 0.094f - 0.092f + eyeZ + 0.012f);
            }
            AttachMesh("Aro_Superior_Curvo", _glassesGroup.transform, SmoothEpiMeshBuilder.BuildCurvedTubeMesh("GlassesBrow", browArc, 0.0042f, 0.0045f, 10), Vector3.zero, Quaternion.identity, matDarkFrame);

            // Hastes anatômicas finas seguindo a têmpora até a orelha
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * (headHalfW * 0.95f);
                Vector3[] armPts =
                {
                    new Vector3(side * 0.076f, eyeY + 0.017f, eyeZ - 0.025f),
                    new Vector3(sx,            eyeY + 0.015f, eyeZ * 0.35f),
                    new Vector3(sx,            eyeY + 0.010f, -0.005f),
                    new Vector3(sx * 0.96f,    eyeY - 0.014f, -0.028f)
                };
                AttachMesh($"Haste_{(side < 0 ? "E" : "D")}", _glassesGroup.transform, SmoothEpiMeshBuilder.BuildCurvedTubeMesh("GlassesArm", armPts, 0.0038f, 0.0052f, 8), Vector3.zero, Quaternion.identity, matDarkFrame);
            }

            // =========================================================================
            // 2. PROTETOR AURICULAR CONCHA 19 dB (CONCHAS ELIPSOIDAIS + ARCO SEMICIRCULAR SUAVE)
            // =========================================================================
            _earDefendersGroup = new GameObject("EPI_Protetor_Auricular_Smooth");
            _earDefendersGroup.transform.SetParent(headAnchor, false);
            float earY = headHalfH * 0.01f;
            float earX = headHalfW * 0.96f;

            Mesh cushionMesh = SmoothEpiMeshBuilder.BuildEllipsoidShellMesh("EarCushion", 0.014f, 0.044f, 0.036f, 20, 12);
            Mesh cupMesh     = SmoothEpiMeshBuilder.BuildEllipsoidShellMesh("EarCup",     0.020f, 0.040f, 0.032f, 22, 14);
            AttachMesh("Almofada_Esq", _earDefendersGroup.transform, cushionMesh, new Vector3(-earX - 0.004f, earY, -0.004f), Quaternion.identity, matSoftCushion);
            AttachMesh("Concha_Esq",   _earDefendersGroup.transform, cupMesh,     new Vector3(-earX - 0.018f, earY, -0.004f), Quaternion.identity, matOrangeCup);
            AttachMesh("Almofada_Dir", _earDefendersGroup.transform, cushionMesh, new Vector3( earX + 0.004f, earY, -0.004f), Quaternion.identity, matSoftCushion);
            AttachMesh("Concha_Dir",   _earDefendersGroup.transform, cupMesh,     new Vector3( earX + 0.018f, earY, -0.004f), Quaternion.identity, matOrangeCup);

            // Arco semicircular ergonômico rente ao topo do crânio (oculta automaticamente quando veste Capacete NR-11!)
            Vector3[] bandPts = new Vector3[25];
            float bandRx = earX + 0.022f;
            float bandRy = headHalfH * 1.03f - earY;
            for (int i = 0; i < bandPts.Length; i++)
            {
                float a = Mathf.Lerp(Mathf.PI, 0f, i / (float)(bandPts.Length - 1));
                bandPts[i] = new Vector3(Mathf.Cos(a) * bandRx, earY + Mathf.Sin(a) * bandRy, -0.004f);
            }
            _earHeadbandGo = AttachMesh("Arco_Curvo_Abafador", _earDefendersGroup.transform,
                SmoothEpiMeshBuilder.BuildCurvedTubeMesh("EarBand", bandPts, 0.0075f, 0.012f, 12), Vector3.zero, Quaternion.identity, matDarkFrame);

            // =========================================================================
            // 3. RESPIRADOR SEMIFACIAL PFF2 ANATÔMICO (CONCHA OVAL SUAVE + VÁLVULA + TIRAS CURVAS)
            // =========================================================================
            _respiratorGroup = new GameObject("EPI_Respirador_PFF2_Smooth");
            _respiratorGroup.transform.SetParent(headAnchor, false);
            float mouthY = -headHalfH * 0.30f;
            float mouthZ = headHalfD * 0.86f;

            Mesh cupPff2 = SmoothEpiMeshBuilder.BuildRespiratorCupMesh(0.052f, 0.048f, 0.044f, 22, 14);
            AttachMesh("Concha_PFF2", _respiratorGroup.transform, cupPff2, new Vector3(0f, mouthY, mouthZ - 0.004f), Quaternion.identity, matPff2White);
            Mesh valveMesh = SmoothEpiMeshBuilder.BuildEllipsoidShellMesh("ValvePFF2", 0.015f, 0.015f, 0.007f, 18, 10);
            AttachMesh("Valvula_PFF2", _respiratorGroup.transform, valveMesh, new Vector3(0f, mouthY - 0.003f, mouthZ + 0.038f), Quaternion.identity, matPff2Valve);

            // Clipe nasal fino curvo em alumínio
            Vector3[] clipPts =
            {
                new Vector3(-0.016f, mouthY + 0.034f, mouthZ + 0.014f),
                new Vector3( 0.000f, mouthY + 0.039f, mouthZ + 0.024f),
                new Vector3( 0.016f, mouthY + 0.034f, mouthZ + 0.014f)
            };
            AttachMesh("Clipe_Nasal", _respiratorGroup.transform, SmoothEpiMeshBuilder.BuildCurvedTubeMesh("NoseClip", clipPts, 0.0028f, 0.0035f, 8), Vector3.zero, Quaternion.identity, matPff2Clip);

            // Elásticos finos abraçando as bochechas até a orelha
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3[] strapPts =
                {
                    new Vector3(side * 0.044f, mouthY + 0.008f, mouthZ - 0.004f),
                    new Vector3(side * headHalfW * 0.94f, mouthY + 0.012f, mouthZ * 0.35f),
                    new Vector3(side * headHalfW * 0.96f, earY - 0.010f, -0.008f)
                };
                AttachMesh($"Elastico_{(side < 0 ? "E" : "D")}", _respiratorGroup.transform, SmoothEpiMeshBuilder.BuildCurvedTubeMesh("Pff2Strap", strapPts, 0.0024f, 0.0024f, 6), Vector3.zero, Quaternion.identity, matPff2Strap);
            }
        }

        private GameObject AttachMesh(string name, Transform parent, Mesh mesh, Vector3 localPos, Quaternion localRot, Material mat)
        {
            _proceduralMeshes.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private void ApplyAllVisualStates(bool forceVisibleInMirror = false)
        {
            // 0. SILHUETA, TOM DE PELE E COR DE CABELO PBR REAL DIRETO NA TEXTURA Worker_Head (ZERO peruca de plástico!)
            if (_visualModelRoot != null)
            {
                _visualModelRoot.localScale = _isFemaleAvatar
                    ? new Vector3(0.92f, 0.94f, 0.93f)
                    : Vector3.one;
            }
            Texture2D hairTex = null;
            if (!string.IsNullOrEmpty(_hairToneName)) _headHairTexs.TryGetValue(_hairToneName, out hairTex);
            for (int i = 0; i < _headMats.Count; i++)
            {
                var hm = _headMats[i];
                if (hm == null) continue;
                Texture origH = i < _origHeadTexs.Count ? _origHeadTexs[i] : null;
                SetBaseTex(hm, hairTex != null ? hairTex : origH);
                SetMatColor(hm, _skinTint);
            }

            bool hasUniform = _uniformChangedInLocker || _basicEquipped;

            // 1. CORPO: Textura Civil -> Uniforme Operacional (troca no Vestiário!) -> Colete Refletivo NR-11 (100% PBR no UV real, ZERO blocos!)
            for (int i = 0; i < _bodyMats.Count; i++)
            {
                var m = _bodyMats[i];
                if (m == null) continue;
                Texture orig = i < _origBodyTexs.Count ? _origBodyTexs[i] : null;
                if (!hasUniform)
                {
                    SetBaseTex(m, _texBodyCivil != null ? _texBodyCivil : orig);
                    SetMatColor(m, Color.white);
                }
                else if (_hasNr11HelmetVest && _texBodyHiVis != null)
                {
                    SetBaseTex(m, _texBodyHiVis);
                    SetMatColor(m, Color.white);
                }
                else
                {
                    SetBaseTex(m, _texBodyUniformLogo != null ? _texBodyUniformLogo : orig);
                    SetMatColor(m, _uniformColor);
                }
            }

            // 2. CALÇADO: Tênis Esportivo Claro (Civil) -> Botina Couro Preto c/ Biqueira Composite (NR-06) — ZERO cubos nos pés!
            for (int i = 0; i < _bootMats.Count; i++)
            {
                var m = _bootMats[i];
                if (m == null) continue;
                Texture orig = i < _origBootTexs.Count ? _origBootTexs[i] : null;
                if (!_basicEquipped)
                {
                    SetBaseTex(m, _texBootCivil != null ? _texBootCivil : orig);
                    SetMatColor(m, Color.white);
                }
                else
                {
                    SetBaseTex(m, _texBootNr06 != null ? _texBootNr06 : orig);
                    SetMatColor(m, Color.white);
                }
            }

            // 3. CAPACETE REAL (Worker_Helnet)
            for (int i = 0; i < _helmetMats.Count; i++)
                if (_helmetMats[i] != null) SetMatColor(_helmetMats[i], _helmetColor);

            // 4. MÃOS / LUVAS (Tom de pele personalizado ou luvas PBR reais na malha de 5 dedos Worker_Hand — ZERO cilindros!)
            for (int i = 0; i < _handMats.Count; i++)
            {
                var m = _handMats[i];
                if (m == null) continue;
                Color baseHand = i < _origHandColors.Count ? _origHandColors[i] : Color.white;
                Color handTarget = baseHand * _skinTint;
                float smooth = 0.25f;
                if (_hasNr10Gloves) { handTarget = GloveNr10Color; smooth = 0.58f; }
                else if (_hasNr12Gloves) { handTarget = GloveNr12Color; smooth = 0.22f; }
                else if (_hasConamaRespirator) { handTarget = GloveChemColor; smooth = 0.52f; }
                SetMatColor(m, handTarget);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            }

            // 5. VISIBILIDADE DE RENDERERS, CABELO E ACESSÓRIOS SUAVES (respeitando 1ª pessoa e espelho real!)
            bool vis = forceVisibleInMirror || !_hiddenForFirstPerson;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if (_helmetRenderers.Contains(r))
                    r.enabled = vis && _hasNr11HelmetVest;
                else
                    r.enabled = vis;
            }

            if (_glassesGroup != null)      _glassesGroup.SetActive(vis && _basicEquipped);
            if (_earDefendersGroup != null) _earDefendersGroup.SetActive(vis && _basicEquipped);
            if (_earHeadbandGo != null)     _earHeadbandGo.SetActive(vis && _basicEquipped && !_hasNr11HelmetVest);
            if (_respiratorGroup != null)   _respiratorGroup.SetActive(vis && _hasConamaRespirator);
        }

        private static Texture GetBaseTex(Material m)
        {
            if (m.HasProperty("_BaseMap")) return m.GetTexture("_BaseMap");
            if (m.HasProperty("_MainTex")) return m.GetTexture("_MainTex");
            return null;
        }

        private static void SetBaseTex(Material m, Texture tex)
        {
            if (tex == null) return;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        }

        private static void SetMatColor(Material m, Color col)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        }

        private Material MakeLitMat(Color col, float metallic, float smoothness)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh);
            m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            _proceduralMats.Add(m);
            return m;
        }

        private Material MakeTransparentLensMat(Color col)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.94f);
            _proceduralMats.Add(m);
            return m;
        }
    }
}
