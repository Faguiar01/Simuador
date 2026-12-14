using System.Text;
using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador em tempo real do Telão LED 4K Interativo do Centro de Treinamento SENAI.
    /// Renderiza slides HD nítidos em Canvas World-Space sincronizados com a UC ativa (UcCurriculumCatalog)
    /// e com a aula guiada conduzida pelo Prof. Fabio!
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

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            // Tenta carregar eventuais currículos JSON adicionais de Resources/Curriculum (arquitetura Multi-UC!)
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
                    catch { /* mantém fallback seguro de UcCurriculumCatalog */ }
                }
            }
            ShowSlide(0);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ShowSlide(int index)
        {
            var uc = UcCurriculumCatalog.GetActive();
            if (uc == null || uc.Slides == null || uc.Slides.Length == 0) return;

            int count = uc.Slides.Length;
            CurrentSlideIndex = ((index % count) + count) % count;
            var slide = uc.Slides[CurrentSlideIndex];

            if (txtHeaderUc != null)
                txtHeaderUc.text = $"SENAI · CENTRO DE TREINAMENTO   |   {uc.UcName.ToUpperInvariant()} ({uc.Workload})";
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

        public void NextSlide() => ShowSlide(CurrentSlideIndex + 1);
        public void PrevSlide() => ShowSlide(CurrentSlideIndex - 1);
    }
}
