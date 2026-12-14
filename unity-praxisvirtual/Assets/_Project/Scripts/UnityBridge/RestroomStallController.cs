using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador interativo [E] para Boxes de Chuveiro e Boxes Sanitários do Vestiário:
    /// - Chuveiro (isShower = true): [E] abre a porta de vidro → entra e fecha automaticamente → liga o jato de água → [E] desliga e abre a porta p/ sair!
    /// - Sanitário (isShower = false): [E] abre a porta do box → entra e fecha automaticamente → [E] aciona descarga e abre a porta p/ sair!
    /// </summary>
    public sealed class RestroomStallController : MonoBehaviour
    {
        public bool isShower;
        public Transform doorTransform;
        public Collider doorBlockingCollider;
        public GameObject waterStreamVisual;
        public bool useSlidingDoor;
        public Vector3 slidingOpenOffset = new Vector3(-0.68f, 0f, 0f);
        public float hingedOpenAngleY = 88f;

        private enum StallState { ClosedOutside, OpenDoor, InsidePrivate }
        private StallState _state = StallState.ClosedOutside;

        private Vector3 _closedLocalPos;
        private Quaternion _closedLocalRot;
        private float _openAmount;
        private MvpPlayerController _player;
        private Vector3 _returnOutsidePos;

        private void Start()
        {
            if (doorTransform != null)
            {
                _closedLocalPos = doorTransform.localPosition;
                _closedLocalRot = doorTransform.localRotation;
            }
            if (waterStreamVisual != null) waterStreamVisual.SetActive(false);
        }

        public void TriggerStall(MvpPlayerController player, MvpInteractable interactable)
        {
            if (player == null) return;
            _player = player;

            if (_state == StallState.ClosedOutside)
            {
                // Passo 1: Abre a porta do box
                _state = StallState.OpenDoor;
                if (doorBlockingCollider != null) doorBlockingCollider.enabled = false;
                IndustrialAudioEngine.PlayUiClick();
                if (interactable != null)
                    interactable.displayLabel = isShower ? "Entrar no Box e Tomar Banho (Fecha Porta + Abre Chuveiro)" : "Entrar no Box Sanitário (Fecha Porta)";
                player.ShowToast(isShower
                    ? "Porta do box aberta! Aperte [E] novamente para entrar e ligar o chuveiro."
                    : "Porta do sanitário aberta! Aperte [E] novamente para entrar.", 4.5f);
            }
            else if (_state == StallState.OpenDoor)
            {
                // Passo 2: Entra no box, fecha a porta automaticamente e liga água (se chuveiro)
                _state = StallState.InsidePrivate;
                _returnOutsidePos = transform.TransformPoint(new Vector3(0f, 0.05f, 1.48f));
                MovePlayer(_player, transform.TransformPoint(new Vector3(0f, 0.05f, -0.08f)), Quaternion.LookRotation(-transform.forward, Vector3.up));
                if (doorBlockingCollider != null) doorBlockingCollider.enabled = true;
                if (waterStreamVisual != null) waterStreamVisual.SetActive(isShower);
                IndustrialAudioEngine.PlayChime(true);
                if (interactable != null)
                    interactable.displayLabel = isShower ? "Desligar Chuveiro, Abrir Porta e Sair do Box" : "Dar Descarga, Abrir Porta e Sair do Sanitário";
                player.ShowToast(isShower
                    ? "Porta fechada automaticamente · Chuveiro aberto! Aperte [E] quando terminar para desligar e abrir a porta."
                    : "Porta do sanitário fechada automaticamente! Aperte [E] para acionar a descarga, abrir a porta e sair.", 5.5f);
            }
            else
            {
                // Passo 3: Desliga chuveiro/descarga, abre a porta e sai do box
                _state = StallState.OpenDoor;
                if (waterStreamVisual != null) waterStreamVisual.SetActive(false);
                if (doorBlockingCollider != null) doorBlockingCollider.enabled = false;
                MovePlayer(_player, _returnOutsidePos, Quaternion.LookRotation(transform.forward, Vector3.up));
                IndustrialAudioEngine.PlayChime(false);
                if (interactable != null)
                    interactable.displayLabel = isShower ? "Fechar Porta do Chuveiro" : "Fechar Porta do Sanitário";
                player.ShowToast(isShower
                    ? "Chuveiro fechado e porta aberta!"
                    : "Descarga acionada e porta aberta!", 4.0f);
            }
        }

        private static void MovePlayer(MvpPlayerController player, Vector3 worldPos, Quaternion worldRot)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = worldPos;
            player.transform.rotation = worldRot;
            if (cc != null) cc.enabled = true;
        }

        private void Update()
        {
            if (doorTransform == null) return;
            float target = _state == StallState.OpenDoor ? 1f : 0f;
            if (Mathf.Abs(_openAmount - target) > 0.001f)
            {
                _openAmount = Mathf.MoveTowards(_openAmount, target, Time.deltaTime * 4.5f);
                if (useSlidingDoor)
                    doorTransform.localPosition = _closedLocalPos + slidingOpenOffset * _openAmount;
                else
                    doorTransform.localRotation = _closedLocalRot * Quaternion.Euler(0f, hingedOpenAngleY * _openAmount, 0f);
            }
        }
    }
}
