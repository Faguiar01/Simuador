using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controles táteis completos (Mobile / Tablet / Touch WebGL) para o PraxisVirtual 3D:
    /// - Joystick Analógico Virtual à esquerda (andar, voltar, strafe, dirigir Empilhadeira e Carrinho)
    /// - Painel tátil invisível na metade direita da tela (arraste o dedo para girar 360° e olhar cima/baixo)
    /// - Botões rápidos de rotação (< Girar / Girar >), Zoom (+/-), Câmera 1ª/3ª, Mapa [M] e botão [E] contextual
    /// - Controles contextuais de veículo (Garfo +/- / Palete [G] na Empilhadeira; Farol / Buzina no Carrinho)
    /// - Detecta celular/tablet automaticamente (WebGL + toque real) e pode ser alternado pelo botão "Toque" na barra superior!
    /// </summary>
    public sealed class MobileTouchControlsHud : MonoBehaviour
    {
        public static MobileTouchControlsHud Instance { get; private set; }

        public static bool IsEnabled { get; private set; }
        public static Vector2 MoveInput { get; private set; }
        public static float KeyYawInput { get; private set; }
        public static float ForkAxisInput { get; private set; }

        private static Vector2 _pendingLookDelta;
        private static float _pendingZoomDelta;
        private static bool _interactQueued;
        private static bool _camToggleQueued;
        private static bool _grabPalletQueued;
        private static bool _hornQueued;
        private static bool _lightsQueued;

        private Canvas _canvas;
        private GameObject _root;
        private Button _btnInteract;
        private Image _imgInteract;
        private Text _txtInteractTitle;
        private Text _txtInteractSub;
        private GameObject _forkliftRow;
        private GameObject _golfRow;

        private bool _holdTurnLeft;
        private bool _holdTurnRight;
        private bool _holdForkUp;
        private bool _holdForkDown;
        private bool _userOverrodeToggle;
        private MvpPlayerController _player;

        private static Sprite _circleSprite;
        private static Sprite _ringSprite;

        public static Vector2 ConsumeLookDelta()
        {
            Vector2 d = _pendingLookDelta;
            _pendingLookDelta = Vector2.zero;
            return d;
        }

        public static float ConsumeZoomDelta()
        {
            float z = _pendingZoomDelta;
            _pendingZoomDelta = 0f;
            return z;
        }

        public static bool ConsumeInteractPressed()
        {
            if (!_interactQueued) return false;
            _interactQueued = false;
            return true;
        }

        public static bool ConsumeCameraTogglePressed()
        {
            if (!_camToggleQueued) return false;
            _camToggleQueued = false;
            return true;
        }

        public static bool ConsumeGrabPalletPressed()
        {
            if (!_grabPalletQueued) return false;
            _grabPalletQueued = false;
            return true;
        }

        public static bool ConsumeHornPressed()
        {
            if (!_hornQueued) return false;
            _hornQueued = false;
            return true;
        }

        public static bool ConsumeLightsPressed()
        {
            if (!_lightsQueued) return false;
            _lightsQueued = false;
            return true;
        }

        public static bool ToggleControls()
        {
            if (Instance == null) return false;
            Instance._userOverrodeToggle = true;
            IsEnabled = !IsEnabled;
            if (!IsEnabled) ResetInputs();
            IndustrialAudioEngine.PlayUiClick();
            return IsEnabled;
        }

        private static void ResetInputs()
        {
            MoveInput = Vector2.zero;
            KeyYawInput = 0f;
            ForkAxisInput = 0f;
            _pendingLookDelta = Vector2.zero;
            _pendingZoomDelta = 0f;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            IsEnabled = DetectInitialTouchPlatform();
        }

        private void Start()
        {
            _player = FindFirstObjectByType<MvpPlayerController>();
            BuildUi();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                ResetInputs();
            }
        }

        private static bool DetectInitialTouchPlatform()
        {
            if (Application.isMobilePlatform) return true;
            if (PraxisWebBridge.IsTouchDevice()) return true;
            if (Input.touchSupported && Screen.width <= 1150) return true;
            return false;
        }

        private void Update()
        {
            // Auto-ativa na primeira vez que o usuário tocar com o dedo (caso algum navegador mobile omita userAgent)
            if (!IsEnabled && !_userOverrodeToggle && HasActiveFingerTouch())
            {
                IsEnabled = true;
            }

            if (_root == null) return;

            bool modalBlocking =
                MissionStationModal.IsAnyOpen ||
                NpcDialogOverlay.IsOpen ||
                EpiDispenserModal.IsOpen ||
                TrainingBriefingModal.IsOpen ||
                MaintenancePcmModal.IsAnyOpen ||
                InstrumentationLabModal.IsAnyOpen ||
                InjectionMachineModal.IsAnyOpen ||
                ProductionStationsModal.IsAnyOpen ||
                MvpIndustrialHud.IsUiBlockingMovement;

            bool shouldShow = IsEnabled && !modalBlocking;
            if (_root.activeSelf != shouldShow)
            {
                _root.SetActive(shouldShow);
                if (!shouldShow)
                {
                    _holdTurnLeft = _holdTurnRight = _holdForkUp = _holdForkDown = false;
                    ResetInputs();
                }
            }

            if (!shouldShow) return;

            KeyYawInput = (_holdTurnRight ? 1f : 0f) - (_holdTurnLeft ? 1f : 0f);
            ForkAxisInput = (_holdForkUp ? 1f : 0f) - (_holdForkDown ? 1f : 0f);

            UpdateContextualButtons();
        }

        private static bool HasActiveFingerTouch()
        {
#if ENABLE_INPUT_SYSTEM
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.isPressed) return true;
#endif
            return Input.touchCount > 0;
        }

        private void UpdateContextualButtons()
        {
            if (_player == null) _player = FindFirstObjectByType<MvpPlayerController>();

            bool inForklift = ForkliftDrivable.ActiveDriver != null;
            bool inGolf     = GolfCartDrivable.ActiveDriver != null;
            bool isSeated   = SittableSeat.ActiveSeat != null;
            bool pushingCart = PushCartInteractable.ActiveCart != null;

            if (_forkliftRow != null && _forkliftRow.activeSelf != inForklift) _forkliftRow.SetActive(inForklift);
            if (_golfRow     != null && _golfRow.activeSelf     != inGolf)     _golfRow.SetActive(inGolf);

            if (_txtInteractTitle == null || _imgInteract == null) return;

            if (inForklift)
            {
                _txtInteractTitle.text = "[E] DESCER";
                if (_txtInteractSub != null) _txtInteractSub.text = "Sair da Empilhadeira";
                _imgInteract.color = new Color(0.76f, 0.42f, 0.08f, 0.94f);
            }
            else if (inGolf)
            {
                _txtInteractTitle.text = "[E] DESCER";
                if (_txtInteractSub != null) _txtInteractSub.text = "Sair do Carrinho";
                _imgInteract.color = new Color(0.76f, 0.42f, 0.08f, 0.94f);
            }
            else if (isSeated)
            {
                _txtInteractTitle.text = "[E] LEVANTAR";
                if (_txtInteractSub != null) _txtInteractSub.text = "Sair da Cadeira";
                _imgInteract.color = new Color(0.76f, 0.48f, 0.08f, 0.94f);
            }
            else if (pushingCart)
            {
                _txtInteractTitle.text = "[E] SOLTAR";
                if (_txtInteractSub != null) _txtInteractSub.text = "Soltar Carrinho";
                _imgInteract.color = new Color(0.76f, 0.48f, 0.08f, 0.94f);
            }
            else if (_player != null && _player.NearestInteractable != null)
            {
                _txtInteractTitle.text = "[E] INTERAGIR";
                string lbl = _player.NearestInteractable.displayLabel;
                if (!string.IsNullOrEmpty(lbl) && lbl.Length > 26) lbl = lbl.Substring(0, 24) + "..";
                if (_txtInteractSub != null) _txtInteractSub.text = string.IsNullOrEmpty(lbl) ? "Ação disponível" : lbl;
                _imgInteract.color = new Color(0.06f, 0.62f, 0.42f, 0.96f);
            }
            else
            {
                _txtInteractTitle.text = "[E] INTERAGIR";
                if (_txtInteractSub != null) _txtInteractSub.text = "Aproxime-se de algo";
                _imgInteract.color = new Color(0.14f, 0.22f, 0.34f, 0.72f);
            }
        }

        private void BuildUi()
        {
            EnsureCircleSprites();

            var cGo = new GameObject("PraxisVirtual_MobileTouch_Canvas");
            cGo.transform.SetParent(transform, false);
            _canvas = cGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 58; // Abaixo dos modais (75-90) e topbar (70), acima do mundo 3D!

            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            _root = new GameObject("TouchControlsRoot", typeof(RectTransform));
            _root.transform.SetParent(cGo.transform, false);
            PraxisUiKit.StretchFull(_root);

            // 1. PAINEL INVISÍVEL DE CÂMERA (metade direita da tela — arraste o dedo para girar 360° e olhar cima/baixo!)
            var lookPad = new GameObject("TouchLookPad", typeof(RectTransform), typeof(Image), typeof(TouchLookArea));
            lookPad.transform.SetParent(_root.transform, false);
            var lrt = lookPad.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.36f, 0.0f);
            lrt.anchorMax = new Vector2(1.0f, 0.88f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            var limg = lookPad.GetComponent<Image>();
            limg.color = new Color(0f, 0f, 0f, 0f);
            limg.raycastTarget = true;
            var lookComp = lookPad.GetComponent<TouchLookArea>();
            lookComp.onLookDelta = delta => _pendingLookDelta += delta;

            // Dica discreta no topo da zona de câmera
            var hintPill = PraxisUiKit.MakeRoundedPanel("TouchHint", _root.transform, new Color(0.05f, 0.11f, 0.20f, 0.62f), useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(hintPill, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(460f, 34f));
            PraxisUiKit.MakeText("HintTxt", hintPill.transform, "Esquerda: Andar / Voltar  |  Arraste a tela: Girar Câmera", 13, FontStyle.Bold, new Color(0.84f, 0.93f, 1f, 0.92f), TextAnchor.MiddleCenter);

            // 2. JOYSTICK ANALÓGICO VIRTUAL (canto inferior esquerdo)
            var joyBase = new GameObject("VirtualJoystick", typeof(RectTransform), typeof(Image), typeof(VirtualJoystickPad));
            joyBase.transform.SetParent(_root.transform, false);
            PraxisUiKit.SetRect(joyBase, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 44f), new Vector2(228f, 228f));
            var baseImg = joyBase.GetComponent<Image>();
            baseImg.sprite = _ringSprite;
            baseImg.color = new Color(0.08f, 0.18f, 0.30f, 0.68f);
            baseImg.raycastTarget = true;

            // Setinhas direcionais sutis no anel do joystick
            MakeDirHint(joyBase.transform, "^", new Vector2(0f, 82f));
            MakeDirHint(joyBase.transform, "v", new Vector2(0f, -82f));
            MakeDirHint(joyBase.transform, "<", new Vector2(-82f, 0f));
            MakeDirHint(joyBase.transform, ">", new Vector2(82f, 0f));

            var knob = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knob.transform.SetParent(joyBase.transform, false);
            PraxisUiKit.SetRect(knob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92f, 92f));
            var knobImg = knob.GetComponent<Image>();
            knobImg.sprite = _circleSprite;
            knobImg.color = new Color(0.14f, 0.80f, 0.94f, 0.86f);
            knobImg.raycastTarget = false;

            var joyComp = joyBase.GetComponent<VirtualJoystickPad>();
            joyComp.knobRect = knob.GetComponent<RectTransform>();
            joyComp.maxRadius = 80f;
            joyComp.onMoveChanged = v => MoveInput = v;

            // 3. CLUSTER DE AÇÕES À DIREITA (Botão [E] grande + Girar < / > + 1ª/3ª + Zoom +/-)
            var rightCluster = new GameObject("TouchRightCluster", typeof(RectTransform));
            rightCluster.transform.SetParent(_root.transform, false);
            PraxisUiKit.SetRect(rightCluster, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 42f), new Vector2(340f, 286f));

            // Botão Principal [E] INTERAGIR / LEVANTAR / DESCER (bem grande para o polegar!)
            var actGo = PraxisUiKit.MakeRoundedPanel("BtnTouchInteract", rightCluster.transform, new Color(0.06f, 0.62f, 0.42f, 0.95f), useSmallRadius: false, raycast: true);
            PraxisUiKit.SetRect(actGo, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(216f, 88f));
            PraxisUiKit.AddBorderOutline(actGo.transform, new Color(0.55f, 0.96f, 0.84f, 0.72f));
            _imgInteract = actGo.GetComponent<Image>();
            _btnInteract = actGo.AddComponent<Button>();
            _btnInteract.onClick.AddListener(() =>
            {
                _interactQueued = true;
                IndustrialAudioEngine.PlayUiClick();
            });
            _txtInteractTitle = PraxisUiKit.MakeText("Title", actGo.transform, "[E] INTERAGIR", 19, FontStyle.Bold, Color.white, TextAnchor.UpperCenter);
            PraxisUiKit.SetRect(_txtInteractTitle.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-12, 28));
            _txtInteractSub = PraxisUiKit.MakeText("Sub", actGo.transform, "Aproxime-se de algo", 13, FontStyle.Normal, new Color(0.88f, 0.98f, 0.94f, 0.95f), TextAnchor.LowerCenter);
            PraxisUiKit.SetRect(_txtInteractSub.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(-14, 22));

            // Botões de rotação rápida da câmera (< Girar / Girar >) — funcionam segurando!
            MakeHoldButton(rightCluster.transform, "BtnTurnLeft", "< Girar", new Color(0.11f, 0.24f, 0.38f, 0.88f),
                new Vector2(-112f, 100f), new Vector2(104f, 58f), down => _holdTurnLeft = down);
            MakeHoldButton(rightCluster.transform, "BtnTurnRight", "Girar >", new Color(0.11f, 0.24f, 0.38f, 0.88f),
                new Vector2(0f, 100f), new Vector2(104f, 58f), down => _holdTurnRight = down);

            // Botão Câmera 1ª/3ª + Zoom +/-
            var bCam = PraxisUiKit.MakeButton("BtnTouchCam", rightCluster.transform, "1a / 3a", new Color(0.14f, 0.34f, 0.52f, 0.90f), Color.white, 15, () =>
            {
                _camToggleQueued = true;
                IndustrialAudioEngine.PlayUiClick();
            });
            PraxisUiKit.SetRect(bCam, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-224f, 0f), new Vector2(104f, 88f));

            var bZoomIn = PraxisUiKit.MakeButton("BtnZoomIn", rightCluster.transform, "Zoom +", new Color(0.12f, 0.22f, 0.34f, 0.85f), Color.white, 14, () =>
            {
                _pendingZoomDelta += 1.6f;
                IndustrialAudioEngine.PlayUiClick();
            });
            PraxisUiKit.SetRect(bZoomIn, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-224f, 100f), new Vector2(104f, 58f));

            var bZoomOut = PraxisUiKit.MakeButton("BtnZoomOut", rightCluster.transform, "Zoom -", new Color(0.12f, 0.22f, 0.34f, 0.85f), Color.white, 14, () =>
            {
                _pendingZoomDelta -= 1.6f;
                IndustrialAudioEngine.PlayUiClick();
            });
            PraxisUiKit.SetRect(bZoomOut, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-224f, 168f), new Vector2(104f, 52f));

            // 4. FAIXA CONTEXTUAL DA EMPILHADEIRA (Garfo +, Garfo -, Engatar Palete)
            _forkliftRow = new GameObject("ForkliftTouchRow", typeof(RectTransform));
            _forkliftRow.transform.SetParent(rightCluster.transform, false);
            PraxisUiKit.SetRect(_forkliftRow, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 168f), new Vector2(216f, 114f));
            MakeHoldButton(_forkliftRow.transform, "BtnForkUp", "Garfo +", new Color(0.12f, 0.44f, 0.62f, 0.92f),
                new Vector2(-112f, 58f), new Vector2(104f, 52f), down => _holdForkUp = down);
            MakeHoldButton(_forkliftRow.transform, "BtnForkDown", "Garfo -", new Color(0.12f, 0.44f, 0.62f, 0.92f),
                new Vector2(0f, 58f), new Vector2(104f, 52f), down => _holdForkDown = down);
            var bGrab = PraxisUiKit.MakeButton("BtnGrabPallet", _forkliftRow.transform, "Engatar / Soltar Palete", new Color(0.82f, 0.50f, 0.08f, 0.95f), Color.white, 14, () =>
            {
                _grabPalletQueued = true;
                IndustrialAudioEngine.PlayUiClick();
            });
            PraxisUiKit.SetRect(bGrab, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(216f, 50f));
            _forkliftRow.SetActive(false);

            // 5. FAIXA CONTEXTUAL DO CARRINHO ELÉTRICO (Farol + Buzina)
            _golfRow = new GameObject("GolfTouchRow", typeof(RectTransform));
            _golfRow.transform.SetParent(rightCluster.transform, false);
            PraxisUiKit.SetRect(_golfRow, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 168f), new Vector2(216f, 54f));
            var bLights = PraxisUiKit.MakeButton("BtnGolfLights", _golfRow.transform, "Farol [L]", new Color(0.14f, 0.44f, 0.64f, 0.92f), Color.white, 14, () =>
            {
                _lightsQueued = true;
                IndustrialAudioEngine.PlayUiClick();
            });
            PraxisUiKit.SetRect(bLights, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-112f, 0f), new Vector2(104f, 50f));
            var bHorn = PraxisUiKit.MakeButton("BtnGolfHorn", _golfRow.transform, "Buzina", new Color(0.72f, 0.46f, 0.10f, 0.92f), Color.white, 14, () =>
            {
                _hornQueued = true;
            });
            PraxisUiKit.SetRect(bHorn, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(104f, 50f));
            _golfRow.SetActive(false);

            _root.SetActive(IsEnabled);
        }

        private static void MakeDirHint(Transform parent, string symbol, Vector2 pos)
        {
            var t = PraxisUiKit.MakeText("Dir_" + symbol, parent, symbol, 18, FontStyle.Bold, new Color(0.68f, 0.88f, 0.98f, 0.55f), TextAnchor.MiddleCenter);
            t.raycastTarget = false;
            PraxisUiKit.SetRect(t.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(28f, 28f));
        }

        private static void MakeHoldButton(Transform parent, string name, string label, Color bg, Vector2 pos, Vector2 size, Action<bool> onState)
        {
            var go = PraxisUiKit.MakeRoundedPanel(name, parent, bg, useSmallRadius: true, raycast: true);
            PraxisUiKit.SetRect(go, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), pos, size);
            PraxisUiKit.AddBorderOutline(go.transform, new Color(0.45f, 0.82f, 0.96f, 0.45f));
            var txt = PraxisUiKit.MakeText("Txt", go.transform, label, 15, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            txt.raycastTarget = false;
            PraxisUiKit.StretchFull(txt.gameObject);
            var hold = go.AddComponent<HoldButtonHandler>();
            hold.onHoldChanged = onState;
        }

        private static void EnsureCircleSprites()
        {
            if (_circleSprite == null) _circleSprite = BuildCircleSprite(128, ringOnly: false);
            if (_ringSprite   == null) _ringSprite   = BuildCircleSprite(128, ringOnly: true);
        }

        private static Sprite BuildCircleSprite(int size, bool ringOnly)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = size * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 0f;
                    if (r <= 1f)
                    {
                        float edge = Mathf.Clamp01((1f - r) * half * 0.65f);
                        if (ringOnly)
                        {
                            float border = r >= 0.88f ? 1f : 0.42f;
                            a = edge * border;
                        }
                        else
                        {
                            a = edge;
                        }
                    }
                    byte ab = (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, ab);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // ==================== SUBCOMPONENTES TÁTEIS ====================
        private sealed class VirtualJoystickPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public RectTransform knobRect;
            public float maxRadius = 80f;
            public Action<Vector2> onMoveChanged;

            private RectTransform _selfRt;
            private int _activePointer = int.MinValue;

            private void Awake() { _selfRt = GetComponent<RectTransform>(); }

            private void OnDisable()
            {
                _activePointer = int.MinValue;
                if (knobRect != null) knobRect.anchoredPosition = Vector2.zero;
                if (onMoveChanged != null) onMoveChanged.Invoke(Vector2.zero);
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                _activePointer = eventData.pointerId;
                UpdateStick(eventData);
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointer) return;
                UpdateStick(eventData);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointer) return;
                _activePointer = int.MinValue;
                if (knobRect != null) knobRect.anchoredPosition = Vector2.zero;
                if (onMoveChanged != null) onMoveChanged.Invoke(Vector2.zero);
            }

            private void UpdateStick(PointerEventData eventData)
            {
                if (_selfRt == null) return;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_selfRt, eventData.position, eventData.pressEventCamera, out Vector2 localPos))
                {
                    Vector2 clamped = Vector2.ClampMagnitude(localPos, maxRadius);
                    if (knobRect != null) knobRect.anchoredPosition = clamped;
                    Vector2 norm = clamped / Mathf.Max(1f, maxRadius);
                    if (norm.magnitude < 0.12f) norm = Vector2.zero;
                    if (onMoveChanged != null) onMoveChanged.Invoke(norm);
                }
            }
        }

        private sealed class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public Action<Vector2> onLookDelta;
            private int _activePointer = int.MinValue;

            private void OnDisable() { _activePointer = int.MinValue; }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (_activePointer == int.MinValue) _activePointer = eventData.pointerId;
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointer) return;
                // Sensibilidade confortável para celulares/tablets
                if (onLookDelta != null) onLookDelta.Invoke(eventData.delta * 1.15f);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (eventData.pointerId == _activePointer) _activePointer = int.MinValue;
            }
        }

        private sealed class HoldButtonHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            public Action<bool> onHoldChanged;

            private void OnDisable()
            {
                if (onHoldChanged != null) onHoldChanged.Invoke(false);
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (onHoldChanged != null) onHoldChanged.Invoke(true);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (onHoldChanged != null) onHoldChanged.Invoke(false);
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                if (onHoldChanged != null) onHoldChanged.Invoke(false);
            }
        }
    }
}
