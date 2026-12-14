using System;

namespace PraxisVirtual.Core
{
    /// <summary>
    /// Slide individual apresentado no Telão 4K do Centro de Treinamento SENAI
    /// e sincronizado com a explicação falada do Docente (Prof. Fabio).
    /// </summary>
    [Serializable]
    public sealed class UcSlideData
    {
        public string Tag;
        public string Title;
        public string Subtitle;
        public string[] Bullets;
        public string TeacherSpeech;
        public string HighlightFooter;
    }

    /// <summary>
    /// Resumo de um bloco temático de encontros dentro de uma Unidade Curricular.
    /// </summary>
    [Serializable]
    public sealed class UcBlockSummary
    {
        public string Code;
        public string Title;
        public string EncRange;
        public string Topics;
    }

    /// <summary>
    /// Definição modular de uma Unidade Curricular (UC) SENAI.
    /// Permite plugar novas UCs da escola no mesmo simulador 3D adicionando apenas um arquivo JSON em Resources/Curriculum/.
    /// </summary>
    [Serializable]
    public sealed class UcCurriculumDefinition
    {
        public string UcId;
        public string UcName;
        public string CourseName;
        public string Workload;
        public string CboCode;
        public string UnitName;
        public string TeacherName;
        public string TeacherRole;
        public bool IsActiveInSimulator;
        public string StatusBadge;
        public string Objective;
        public string[] TechnicalCapabilities;
        public string[] SocioemotionalCapabilities;
        public string[] KnowledgeAreas;
        public UcBlockSummary[] Blocks;
        public UcSlideData[] Slides;
    }
}
