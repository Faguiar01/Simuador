using System.Collections.Generic;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    public enum CarryItemKind
    {
        None = 0,
        RawMaterialPA66 = 1,
        ReleasedKitOp408 = 2,
        NokSamples = 3,
        FinishedLotPv400 = 4
    }

    /// <summary>
    /// Equipamento vestível e transporte físico do Aprendiz na planta 3D:
    /// 1) Tablet / Scanner Digital Vestível acoplado no antebraço esquerdo (mãos livres p/ carregar cargas!)
    /// 2) Caixa KLT industrial carregada fisicamente nas duas mãos à frente do tronco durante a Jornada E03
    ///    (Matéria-Prima Azul -> Kit OP-408 Âmbar -> Amostras NOK Vermelha -> Lote Final PV-400 Verde!)
    /// </summary>
    public sealed class PlayerCarryAndWristTablet : MonoBehaviour
    {
        public static PlayerCarryAndWristTablet Instance { get; private set; }

        private GameObject _wristTabletRoot;
        private GameObject _carryBoxRoot;
        private Renderer _carryBoxBodyRend;
        private Renderer _carryBoxStripeRend;
        private Renderer _wristScreenRend;
        private Material _carryBodyMat;
        private Material _carryStripeMat;
        private Material _wristScreenMat;
        private readonly List<Material> _ownedMats = new List<Material>();

        private Transform _leftForearmBone;
        private Transform _leftHandBone;

        private CarryItemKind _currentItem = CarryItemKind.None;
        private bool _built;
        private bool _hiddenFirstPerson;
        private float _scanFlashTimer;

        public CarryItemKind CurrentItem => _currentItem;

        public string CurrentCarryLabel
        {
            get
            {
                switch (_currentItem)
                {
                    case CarryItemKind.RawMaterialPA66:  return "Caixa Azul · Matéria-Prima PA66 + Kits";
                    case CarryItemKind.ReleasedKitOp408: return "Caixa Âmbar · Kit Liberado OP-408";
                    case CarryItemKind.NokSamples:       return "Caixa Vermelha · 3 Amostras NOK (Rebarba)";
                    case CarryItemKind.FinishedLotPv400: return "Caixa Verde · Lote Final PV-400 OK";
                    default:                             return "Mãos livres (Tablet de Pulso ativo)";
                }
            }
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            EnsureBuilt();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            for (int i = 0; i < _ownedMats.Count; i++)
                if (_ownedMats[i] != null) Destroy(_ownedMats[i]);
            _ownedMats.Clear();
        }

        private void Update()
        {
            if (!_built) return;
            if (_scanFlashTimer > 0f)
            {
                _scanFlashTimer -= Time.deltaTime;
                if (_wristScreenMat != null)
                {
                    Color c = _scanFlashTimer > 0f ? new Color(0.12f, 0.96f, 0.56f, 1f) : new Color(0.10f, 0.80f, 0.96f, 1f);
                    _wristScreenMat.SetColor("_BaseColor", c);
                    _wristScreenMat.SetColor("_EmissionColor", c * (_scanFlashTimer > 0f ? 2.2f : 1.15f));
                }
            }
            if (_carryBoxRoot != null && _carryBoxRoot.activeSelf)
            {
                // Movimento suave orgânico ao caminhar
                float bob = Mathf.Sin(Time.time * 5.2f) * 0.008f;
                _carryBoxRoot.transform.localPosition = new Vector3(0f, 1.03f + bob, 0.44f);
            }
        }

        private void LateUpdate()
        {
            if (!_built || _wristTabletRoot == null || _hiddenFirstPerson) return;

            if (_leftForearmBone == null || _leftHandBone == null)
                ResolveArmBones();

            if (_leftForearmBone != null && _leftHandBone != null)
            {
                // Posição matemática exata sobre o antebraço esquerdo (74% do cotovelo ao punho):
                // acompanha 100% qualquer animação (Idle, mão na cintura, caminhada, carregando caixa) SEM NUNCA flutuar!
                Vector3 elbowPos = _leftForearmBone.position;
                Vector3 wristPos = _leftHandBone.position;
                Vector3 armVec = wristPos - elbowPos;
                float armLen = armVec.magnitude;
                if (armLen > 0.05f)
                {
                    Vector3 armDir = armVec / armLen;
                    Vector3 anchor = elbowPos + armDir * (armLen * 0.74f);

                    // Vetor radial apontando para fora do tronco/dorso do antebraço (tela sempre voltada para fora!)
                    Vector3 chestCenter = transform.position + Vector3.up * 1.18f;
                    Vector3 outRef = anchor - chestCenter;
                    Vector3 outDir = Vector3.ProjectOnPlane(outRef, armDir);
                    if (outDir.sqrMagnitude < 0.0004f)
                        outDir = Vector3.ProjectOnPlane(Vector3.up + transform.forward * 0.5f, armDir);
                    outDir.Normalize();

                    _wristTabletRoot.transform.position = anchor;
                    _wristTabletRoot.transform.rotation = Quaternion.LookRotation(outDir, armDir);
                }
            }
        }

        private void ResolveArmBones()
        {
            var anim = GetComponentInChildren<Animator>(true);
            if (anim != null && anim.isHuman)
            {
                _leftForearmBone = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                _leftHandBone = anim.GetBoneTransform(HumanBodyBones.LeftHand);
            }
        }

        public void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            BuildWristWearableTablet();
            BuildCarryBox();
            SetCarryItem(CarryItemKind.None);
        }

        public void SetHiddenForFirstPerson(bool hidden)
        {
            _hiddenFirstPerson = hidden;
            if (_wristTabletRoot != null) _wristTabletRoot.SetActive(!hidden);
            if (_carryBoxRoot != null) _carryBoxRoot.SetActive(!hidden && _currentItem != CarryItemKind.None);
        }

        public void SetCarryItem(CarryItemKind kind)
        {
            EnsureBuilt();
            _currentItem = kind;
            if (_carryBoxRoot == null) return;

            bool show = kind != CarryItemKind.None && !_hiddenFirstPerson;
            _carryBoxRoot.SetActive(show);
            if (kind == CarryItemKind.None) return;

            Color bodyCol;
            Color stripeCol;
            switch (kind)
            {
                case CarryItemKind.RawMaterialPA66:
                    bodyCol = new Color(0.10f, 0.36f, 0.72f, 1f);
                    stripeCol = new Color(0.86f, 0.93f, 0.98f, 1f);
                    break;
                case CarryItemKind.ReleasedKitOp408:
                    bodyCol = new Color(0.84f, 0.54f, 0.08f, 1f);
                    stripeCol = new Color(0.98f, 0.94f, 0.78f, 1f);
                    break;
                case CarryItemKind.NokSamples:
                    bodyCol = new Color(0.78f, 0.14f, 0.16f, 1f);
                    stripeCol = new Color(0.98f, 0.84f, 0.18f, 1f);
                    break;
                default:
                    bodyCol = new Color(0.08f, 0.56f, 0.34f, 1f);
                    stripeCol = new Color(0.88f, 0.98f, 0.92f, 1f);
                    break;
            }
            if (_carryBodyMat != null) _carryBodyMat.SetColor("_BaseColor", bodyCol);
            if (_carryStripeMat != null) _carryStripeMat.SetColor("_BaseColor", stripeCol);
        }

        public void TriggerWristScanBeep()
        {
            EnsureBuilt();
            _scanFlashTimer = 1.25f;
            IndustrialAudioEngine.PlayRfidBeep();
        }

        private void BuildWristWearableTablet()
        {
            ResolveArmBones();

            // Acoplado no root do player e posicionado em LateUpdate() no eixo exato cotovelo -> punho
            // (imune a eixos/escalas locais diferentes de rigs Humanoid!)
            _wristTabletRoot = new GameObject("Tablet_Scanner_Pulso_Wearable");
            _wristTabletRoot.transform.SetParent(transform, false);
            _wristTabletRoot.transform.localPosition = new Vector3(-0.24f, 1.08f, 0.10f);
            _wristTabletRoot.transform.localRotation = Quaternion.identity;

            Material strapMat = MakeMat(new Color(0.09f, 0.11f, 0.15f, 1f), 0.25f, false);
            Material bodyMat  = MakeMat(new Color(0.16f, 0.20f, 0.26f, 1f), 0.52f, false);
            _wristScreenMat   = MakeMat(new Color(0.10f, 0.80f, 0.96f, 1f), 0.70f, true);
            Material laserMat = MakeMat(new Color(0.96f, 0.20f, 0.24f, 1f), 0.60f, true);

            // Braçadeira cilíndrica industrial abraçando 360° o antebraço/manga (centrada exatamente no osso!)
            var cuff = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cuff.name = "Bracadeira_Pulso_360";
            cuff.transform.SetParent(_wristTabletRoot.transform, false);
            cuff.transform.localPosition = Vector3.zero;
            cuff.transform.localScale = new Vector3(0.088f, 0.044f, 0.088f);
            var cuffCol = cuff.GetComponent<Collider>();
            if (cuffCol != null) Destroy(cuffCol);
            var cuffR = cuff.GetComponent<Renderer>();
            if (cuffR != null) cuffR.sharedMaterial = strapMat;

            // Chassi ergonômico do coletor/tablet vestível apoiado rente à superfície externa da braçadeira (+Z = +0.044 m)
            MakeCube("Tablet_Corpo", _wristTabletRoot.transform, new Vector3(0f, 0f, 0.044f), new Vector3(0.068f, 0.098f, 0.016f), bodyMat);
            // Tela digital emissiva ciano/verde (pisca verde ao bipar no WMS/PCP!)
            var scr = MakeCube("Tablet_Tela", _wristTabletRoot.transform, new Vector3(0f, 0.002f, 0.053f), new Vector3(0.056f, 0.074f, 0.003f), _wristScreenMat);
            _wristScreenRend = scr.GetComponent<Renderer>();
            // Micro-leitor óptico de código de barras na ponta voltada para a mão (mãos livres!)
            MakeCube("Scanner_Optico", _wristTabletRoot.transform, new Vector3(0f, 0.052f, 0.046f), new Vector3(0.026f, 0.012f, 0.014f), laserMat);
        }

        private void BuildCarryBox()
        {
            _carryBoxRoot = new GameObject("Caixa_KLT_Carregada_Maos");
            _carryBoxRoot.transform.SetParent(transform, false);
            _carryBoxRoot.transform.localPosition = new Vector3(0f, 1.03f, 0.44f);
            _carryBoxRoot.transform.localRotation = Quaternion.identity;

            _carryBodyMat   = MakeMat(new Color(0.10f, 0.36f, 0.72f, 1f), 0.35f, false);
            _carryStripeMat = MakeMat(new Color(0.92f, 0.95f, 0.98f, 1f), 0.20f, false);
            Material rimMat = MakeMat(new Color(0.16f, 0.19f, 0.24f, 1f), 0.40f, false);

            // Caixa KLT industrial detalhada (corpo + borda reforçada + alças laterais + etiqueta QR frontal)
            var body = MakeCube("KLT_Corpo", _carryBoxRoot.transform, Vector3.zero, new Vector3(0.44f, 0.25f, 0.32f), _carryBodyMat);
            _carryBoxBodyRend = body.GetComponent<Renderer>();
            MakeCube("KLT_Borda_Topo", _carryBoxRoot.transform, new Vector3(0f, 0.13f, 0f), new Vector3(0.46f, 0.024f, 0.34f), rimMat);
            MakeCube("KLT_Alca_Esq",   _carryBoxRoot.transform, new Vector3(-0.228f, 0.04f, 0f), new Vector3(0.020f, 0.055f, 0.14f), rimMat);
            MakeCube("KLT_Alca_Dir",   _carryBoxRoot.transform, new Vector3( 0.228f, 0.04f, 0f), new Vector3(0.020f, 0.055f, 0.14f), rimMat);
            var tag = MakeCube("KLT_Etiqueta_Frente", _carryBoxRoot.transform, new Vector3(0f, 0.01f, 0.164f), new Vector3(0.22f, 0.11f, 0.006f), _carryStripeMat);
            _carryBoxStripeRend = tag.GetComponent<Renderer>();
            MakeCube("KLT_Etiqueta_Topo", _carryBoxRoot.transform, new Vector3(0f, 0.144f, 0f), new Vector3(0.20f, 0.005f, 0.14f), _carryStripeMat);
            _carryBoxRoot.SetActive(false);
        }

        private GameObject MakeCube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            return go;
        }

        private Material MakeMat(Color c, float smooth, bool emissive)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 1.15f);
            }
            _ownedMats.Add(m);
            return m;
        }
    }
}
