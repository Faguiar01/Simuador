using System.Text;
using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador em tempo real do Telão LED 4K Interativo do Centro de Treinamento SENAI.
    /// Renderiza slides HD nítidos em Canvas World-Space sincronizados com o ENCONTRO ATUAL (E01–E20)
    /// e anima suavemente o Prof. Fabio explicando a aula na frente do Telão enquanto a voz pt-BR fala!
    /// </summary>
    public sealed class TrainingScreenController : MonoBehaviour
    {
        public static TrainingScreenController Instance { get; private set; }

        public Text txtHeaderUc;
        public Text txtSlideTag;
        public Text txtSlideTitle;
        public Text txtSlideSubtitle;
        public Text txtSlideBody;
        public Text txtFooterHint;
        public Image[] stepDots;

        public int CurrentSlideIndex { get; private set; }
        public int CurrentEncounterNumber { get; private set; } = 1;

        private Transform _profRoot;
        private Transform _profHead;
        private Transform _profRightUpperArm;
        private Transform _profRightLowerArm;
        private Transform _profSpine;
        private float _profScanTimer;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            var jsonAssets = Resources.LoadAll<TextAsset>("Curriculum");
            if (jsonAssets != null)
            {
                for (int i = 0; i < jsonAssets.Length; i++)
                {
                    if (jsonAssets[i] == null || string.IsNullOrWhiteSpace(jsonAssets[i].text)) continue;
                    try
                    {
                        var parsed = JsonUtility.FromJson<UcCurriculumDefinition>(jsonAssets[i].text);
                        if (parsed != null && !string.IsNullOrWhiteSpace(parsed.UcId) && parsed.Slides != null && parsed.Slides.Length > 0)
                            UcCurriculumCatalog.RegisterOrReplace(parsed);
                    }
                    catch { /* mantém fallback seguro */ }
                }
            }
            RefreshForCurrentEncounter(FindFirstObjectByType<SimulationRunner>());
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void RefreshForCurrentEncounter(SimulationRunner runner)
        {
            int encNum = runner != null ? runner.GetCurrentEncounterNumber() : 1;
            ShowEncounterSlide(encNum, 0);
        }

        public void ShowSlide(int index)
        {
            var runner = FindFirstObjectByType<SimulationRunner>();
            int encNum = runner != null ? runner.GetCurrentEncounterNumber() : CurrentEncounterNumber;
            ShowEncounterSlide(encNum, index);
        }

        public void ShowEncounterSlide(int encNumber, int index)
        {
            CurrentEncounterNumber = Mathf.Clamp(encNumber, 1, 20);
            var plan = EncounterBriefingCatalog.GetForEncounter(CurrentEncounterNumber);
            if (plan == null || plan.Slides == null || plan.Slides.Length == 0) return;

            int count = plan.Slides.Length;
            CurrentSlideIndex = ((index % count) + count) % count;
            var slide = plan.Slides[CurrentSlideIndex];

            if (txtHeaderUc != null)
                txtHeaderUc.text = $"SENAI · SALA DE AULA 4.0   |   {plan.BlockLabel} — {plan.LessonTitle.ToUpperInvariant()}";
            if (txtSlideTag != null)
                txtSlideTag.text = slide.Tag;
            if (txtSlideTitle != null)
                txtSlideTitle.text = slide.Title;
            if (txtSlideSubtitle != null)
                txtSlideSubtitle.text = slide.Subtitle;

            if (txtSlideBody != null)
            {
                var sb = new StringBuilder();
                if (slide.Bullets != null)
                {
                    for (int i = 0; i < slide.Bullets.Length; i++)
                    {
                        if (i > 0) sb.Append("\n\n");
                        sb.Append("▸  ").Append(slide.Bullets[i]);
                    }
                }
                txtSlideBody.text = sb.ToString();
            }

            if (txtFooterHint != null)
                txtFooterHint.text = $"{slide.HighlightFooter}    |    Slide {CurrentSlideIndex + 1}/{count}";

            if (stepDots != null)
            {
                for (int i = 0; i < stepDots.Length; i++)
                {
                    if (stepDots[i] == null) continue;
                    stepDots[i].gameObject.SetActive(i < count);
                    stepDots[i].color = i == CurrentSlideIndex
                        ? new Color(0.13f, 0.83f, 0.93f, 1f)
                        : (i < CurrentSlideIndex ? new Color(0.06f, 0.72f, 0.50f, 0.85f) : new Color(0.28f, 0.36f, 0.48f, 0.65f));
                }
            }
        }

        public void NextSlide() => ShowEncounterSlide(CurrentEncounterNumber, CurrentSlideIndex + 1);
        public void PrevSlide() => ShowEncounterSlide(CurrentEncounterNumber, CurrentSlideIndex - 1);

        private void LateUpdate()
        {
            // Anima o Prof. Fabio explicando/apontando para o Telão 4K enquanto narra a aula!
            if (!TrainingBriefingModal.IsOpen || !NpcVoiceSynthesizer.IsSpeaking) return;

            if (_profRoot == null)
            {
                _profScanTimer -= Time.unscaledDeltaTime;
                if (_profScanTimer <= 0f)
                {
                    _profScanTimer = 1.5f;
                    var go = GameObject.Find("NPC_ProfFabio");
                    if (go == null) go = GameObject.Find("Prof_Fabio_SENAI");
                    if (go != null)
                    {
                        _profRoot = go.transform;
                        var anim = go.GetComponentInChildren<Animator>();
                        if (anim != null && anim.isHuman)
                        {
                            _profHead = anim.GetBoneTransform(HumanBodyBones.Head);
                            _profSpine = anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? anim.GetBoneTransform(HumanBodyBones.Chest);
                            _profRightUpperArm = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                            _profRightLowerArm = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                        }
                    }
                }
                return;
            }

            float t = Time.unscaledTime;
            if (_profHead != null)
            {
                float nod = Mathf.Sin(t * 4.2f) * 5.5f;
                float scan = Mathf.Sin(t * 1.4f) * 11.0f;
                _profHead.rotation = Quaternion.AngleAxis(scan, Vector3.up) * Quaternion.AngleAxis(nod, _profRoot.right) * _profHead.rotation;
            }
            if (_profSpine != null)
            {
                float sway = Mathf.Sin(t * 1.8f) * 4.0f;
                _profSpine.rotation = Quaternion.AngleAxis(sway, Vector3.up) * _profSpine.rotation;
            }
            if (_profRightUpperArm != null)
            {
                // Gesto natural apontando/explicando em direção ao Telão 4K e à turma
                float lift = -32f + Mathf.Sin(t * 2.6f) * 12f;
                _profRightUpperArm.rotation = Quaternion.AngleAxis(lift, _profRoot.right) * Quaternion.AngleAxis(-14f, _profRoot.forward) * _profRightUpperArm.rotation;
            }
            if (_profRightLowerArm != null)
            {
                float bend = -28f + Mathf.Sin(t * 3.8f) * 10f;
                _profRightLowerArm.rotation = Quaternion.AngleAxis(bend, _profRoot.right) * _profRightLowerArm.rotation;
            }
        }
    }
}
