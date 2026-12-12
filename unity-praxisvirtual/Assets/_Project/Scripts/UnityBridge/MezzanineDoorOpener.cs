using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Porta deslizante interativa [E] do Escritório PCP no 2º andar (mezanino do Building.prefab):
    /// - Desliza suavemente a porta de vidro + moldura de alumínio ao pressionar [E]
    /// - Libera o colisor de entrada para o aprendiz caminhar até o Escritório do PCP lá em cima!
    /// </summary>
    public sealed class MezzanineDoorOpener : MonoBehaviour
    {
        public Transform[] doorPartsToSlide;
        public Collider blockingCollider;
        public Vector3 openWorldOffset = new Vector3(0f, 0f, 1.85f);
        public float slideSpeed = 3.5f;

        public bool IsOpen { get; private set; }

        private Vector3[] _closedWorldPos;
        private bool _initialized;

        private void InitIfNeeded()
        {
            if (_initialized || doorPartsToSlide == null) return;
            _closedWorldPos = new Vector3[doorPartsToSlide.Length];
            for (int i = 0; i < doorPartsToSlide.Length; i++)
            {
                if (doorPartsToSlide[i] != null)
                    _closedWorldPos[i] = doorPartsToSlide[i].position;
            }
            _initialized = true;
        }

        public void ToggleDoor(MvpPlayerController player)
        {
            InitIfNeeded();
            IsOpen = !IsOpen;
            if (blockingCollider != null) blockingCollider.enabled = !IsOpen;
            IndustrialAudioEngine.PlayChime(true);
            if (player != null)
            {
                player.ShowToast(IsOpen
                    ? "Porta do Escritório PCP (2º Andar) aberta! Entre para acessar a sala de Planejamento e Controle da Produção."
                    : "Porta do Escritório PCP (2º Andar) fechada.", 4.5f);
            }
        }

        private void Update()
        {
            if (!_initialized || doorPartsToSlide == null) return;
            for (int i = 0; i < doorPartsToSlide.Length; i++)
            {
                var part = doorPartsToSlide[i];
                if (part == null) continue;
                Vector3 target = IsOpen ? _closedWorldPos[i] + openWorldOffset : _closedWorldPos[i];
                part.position = Vector3.Lerp(part.position, target, Time.deltaTime * slideSpeed);
            }
        }
    }
}
