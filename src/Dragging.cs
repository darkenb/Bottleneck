using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BugBottleneck
{
    // Window position kept in the config file, and dragging by the title bar.
    public static class Dragging
    {
        static readonly Vector3[] cornersA = new Vector3[4], cornersB = new Vector3[4];

        public static string FormatPosition(Vector2 p) => p.x.ToString("0", CultureInfo.InvariantCulture) + "," + p.y.ToString("0", CultureInfo.InvariantCulture);

        public static bool ParsePosition(string s, out Vector2 p)
        {
            p = Vector2.zero;
            var parts = (s ?? "").Split(',');
            if (parts.Length != 2 || !float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)
                || float.IsNaN(x) || float.IsNaN(y) || float.IsInfinity(x) || float.IsInfinity(y)) return false;
            p = new Vector2(x, y);
            return true;
        }

        // Puts the game's picker next to the window: left of it, or right when the left side has no room.
        public static void PlaceBeside(RectTransform panel, RectTransform window)
        {
            var screen = window.GetComponentInParent<Canvas>()?.rootCanvas?.transform as RectTransform;
            if (panel == null || screen == null) return;
            panel.GetWorldCorners(cornersA);
            window.GetWorldCorners(cornersB);
            Vector2 min = screen.InverseTransformPoint(cornersA[0]), max = screen.InverseTransformPoint(cornersA[2]);
            Vector2 wMin = screen.InverseTransformPoint(cornersB[0]), wMax = screen.InverseTransformPoint(cornersB[2]);
            float width = max.x - min.x, left = wMin.x - width;
            if (left < screen.rect.xMin && wMax.x + width <= screen.rect.xMax) left = wMax.x;
            panel.position += screen.TransformVector(new Vector2(left - min.x, wMax.y - 15f - max.y));
            ClampToParent(panel);
        }

        public static void ClampToParent(RectTransform window)
        {
            if (window == null) return;
            var screen = window.GetComponentInParent<Canvas>()?.rootCanvas?.transform as RectTransform ?? window.parent as RectTransform;
            if (screen == null) return;
            Rect area = screen.rect;
            if (area.width <= 0f || area.height <= 0f) return;
            window.GetWorldCorners(cornersA);
            Vector2 min = screen.InverseTransformPoint(cornersA[0]), max = min;
            for (int i = 1; i < 4; i++)
            {
                Vector2 p = screen.InverseTransformPoint(cornersA[i]);
                if (p.x < min.x) min.x = p.x;
                if (p.x > max.x) max.x = p.x;
                if (p.y < min.y) min.y = p.y;
                if (p.y > max.y) max.y = p.y;
            }
            Vector2 shift = Vector2.zero;
            if (max.x > area.xMax) shift.x += area.xMax - max.x;
            if (min.x + shift.x < area.xMin) shift.x += area.xMin - (min.x + shift.x);
            if (max.y - 40f < area.yMin) shift.y += area.yMin - (max.y - 40f);
            if (max.y + shift.y > area.yMax) shift.y += area.yMax - (max.y + shift.y);
            if (shift != Vector2.zero) window.position += screen.TransformVector(shift);
            Vector3 local = window.localPosition;
            if (local.z != 0f) window.localPosition = new Vector3(local.x, local.y, 0f);
        }
    }

    public class DragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action Moved;
        RectTransform window, parent;
        Vector2 startPointer, startPosition;

        bool Local(PointerEventData e, out Vector2 p) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out p);

        public void OnBeginDrag(PointerEventData e)
        {
            window = (RectTransform)transform.parent;
            parent = (RectTransform)window.parent;
            startPosition = window.anchoredPosition;
            if (!Local(e, out startPointer)) window = null;
        }

        public void OnDrag(PointerEventData e)
        {
            if (window != null && Local(e, out Vector2 p)) window.anchoredPosition = startPosition + p - startPointer;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (window == null) return;
            Dragging.ClampToParent(window);
            Moved?.Invoke();
        }
    }
}
