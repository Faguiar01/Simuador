using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Componente reutilizável para arrastar qualquer janela/painel uGUI pelo cabeçalho
    /// com Mouse (PC) ou Dedo (Celular/Tablet), mantendo o painel sempre dentro dos limites da tela.
    /// </summary>
    public sealed class DraggableUiPanel : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler
    {
        public RectTransform targetPanel;
        public float screenMargin = 8f;
        public Action onDraggedByUser;

        public bool HasBeenDraggedByUser { get; private set; }

        private Canvas _rootCanvas;
        private readonly Vector3[] _corners = new Vector3[4];

        public static DraggableUiPanel Attach(GameObject dragHandle, RectTransform target, Action onDragged = null)
        {
            if (dragHandle == null || target == null) return null;
            var img = dragHandle.GetComponent<UnityEngine.UI.Image>();
            if (img != null) img.raycastTarget = true;
            var d = dragHandle.GetComponent<DraggableUiPanel>();
            if (d == null) d = dragHandle.AddComponent<DraggableUiPanel>();
            d.targetPanel = target;
            d.onDraggedByUser = onDragged;
            return d;
        }

        public void ResetDragFlag()
        {
            HasBeenDraggedByUser = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (targetPanel != null) targetPanel.SetAsLastSibling();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            EnsureCanvas();
            if (targetPanel != null) targetPanel.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (targetPanel == null) return;
            EnsureCanvas();
            float scale = (_rootCanvas != null && _rootCanvas.scaleFactor > 0.01f) ? _rootCanvas.scaleFactor : 1f;
            targetPanel.anchoredPosition += eventData.delta / scale;
            ClampInsideScreen(scale);
            HasBeenDraggedByUser = true;
            if (onDraggedByUser != null) onDraggedByUser.Invoke();
        }

        public void ClampToViewport()
        {
            if (targetPanel == null) return;
            EnsureCanvas();
            float scale = (_rootCanvas != null && _rootCanvas.scaleFactor > 0.01f) ? _rootCanvas.scaleFactor : 1f;
            ClampInsideScreen(scale);
        }

        private void EnsureCanvas()
        {
            if (_rootCanvas == null && targetPanel != null)
            {
                var c = targetPanel.GetComponentInParent<Canvas>();
                if (c != null) _rootCanvas = c.rootCanvas;
            }
        }

        private void ClampInsideScreen(float scale)
        {
            targetPanel.GetWorldCorners(_corners);
            float minX = _corners[0].x;
            float maxX = _corners[2].x;
            float minY = _corners[0].y;
            float maxY = _corners[2].y;

            float sw = Screen.width;
            float sh = Screen.height;
            float shiftX = 0f;
            float shiftY = 0f;

            // Se a janela for menor que a tela, mantém 100% dentro; se for maior (celular pequeno), mantém cabeçalho acessível
            if (maxX - minX <= sw - screenMargin * 2f)
            {
                if (minX < screenMargin) shiftX = screenMargin - minX;
                else if (maxX > sw - screenMargin) shiftX = (sw - screenMargin) - maxX;
            }
            else
            {
                if (maxX < 140f) shiftX = 140f - maxX;
                else if (minX > sw - 140f) shiftX = (sw - 140f) - minX;
            }

            if (maxY - minY <= sh - screenMargin * 2f)
            {
                if (minY < screenMargin) shiftY = screenMargin - minY;
                else if (maxY > sh - screenMargin) shiftY = (sh - screenMargin) - maxY;
            }
            else
            {
                if (maxY > sh - screenMargin) shiftY = (sh - screenMargin) - maxY;
                else if (maxY < 96f) shiftY = 96f - maxY;
            }

            if (Mathf.Abs(shiftX) > 0.01f || Mathf.Abs(shiftY) > 0.01f)
                targetPanel.anchoredPosition += new Vector2(shiftX / scale, shiftY / scale);
        }
    }
}
