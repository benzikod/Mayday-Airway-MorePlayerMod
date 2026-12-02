using Mayday.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MorePlayer
{
    internal sealed class CrewNameHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private UIText _name;
        private RectTransform _viewport;
        private CrewNameBubble _bubble;

        public void Bind(UIText name, RectTransform viewport)
        {
            _name = name;
            _viewport = viewport;
            _name.Tmp.raycastTarget = true;
        }

        public void OnPointerEnter(PointerEventData data)
        {
            if (_viewport == null) return;
            _bubble = _viewport.GetComponent<CrewNameBubble>();
            if (_bubble == null) _bubble = _viewport.gameObject.AddComponent<CrewNameBubble>();
            _bubble.Track(_name, data);
        }

        public void OnPointerExit(PointerEventData data) => Stop();
        private void OnDisable() => Stop();

        private void Stop()
        {
            if (_bubble != null) _bubble.Release(_name);
        }
    }

    internal sealed class CrewNameBubble : MonoBehaviour
    {
        private UIText _name;
        private PointerEventData _pointer;
        private RectTransform _box;
        private UIText _label;
        private Canvas _root;
        private Canvas _layer;
        private readonly Vector3[] _corners = new Vector3[4];

        public void Track(UIText name, PointerEventData pointer)
        {
            _name = name;
            _pointer = pointer;
        }

        public void Release(UIText name)
        {
            if (_name == name) ClearTarget();
        }

        private void OnDisable() => ClearTarget();

        private void ClearTarget()
        {
            _name = null;
            _pointer = null;
            Hide();
        }

        private void OnDestroy()
        {
            if (_box != null) Destroy(_box.gameObject);
        }

        private void Hide()
        {
            if (_box != null && _box.gameObject.activeSelf) _box.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            var viewport = (RectTransform)transform;
            if (_name == null || !_name.isActiveAndEnabled || _pointer == null || _pointer.dragging ||
                !RectTransformUtility.RectangleContainsScreenPoint(viewport, _pointer.position, _pointer.enterEventCamera) ||
                !RectTransformUtility.RectangleContainsScreenPoint(_name.Rect, _pointer.position, _pointer.enterEventCamera))
            {
                Hide();
                return;
            }

            var text = _name.Tmp;
            if (text.havePropertiesChanged) text.ForceMeshUpdate();
            if (!text.isTextTruncated || string.IsNullOrEmpty(_name.Text))
            {
                Hide();
                return;
            }

            if (_box == null && !Build(viewport)) return;
            _box.gameObject.SetActive(true);
            _layer.sortingLayerID = _root.sortingLayerID;
            _layer.sortingOrder = _root.sortingOrder + 2;
            if (_label.Text != _name.Text) _label.Text = _name.Text;

            var space = (RectTransform)_box.parent;
            ((RectTransform)_root.transform).GetWorldCorners(_corners);
            Vector2 lower = (Vector2)space.InverseTransformPoint(_corners[0]) + Vector2.one * 8f;
            Vector2 upper = (Vector2)space.InverseTransformPoint(_corners[2]) - Vector2.one * 8f;
            float width = Mathf.Clamp(_label.Tmp.GetPreferredValues().x + 20f, 40f,
                Mathf.Max(40f, Mathf.Min(460f, upper.x - lower.x)));
            float height = _label.Tmp.GetPreferredValues(_label.Text, width - 20f, float.PositiveInfinity).y + 12f;
            _box.sizeDelta = new Vector2(width, height);

            _name.Rect.GetWorldCorners(_corners);
            Vector2 top = space.InverseTransformPoint(_corners[1]);
            Vector2 bottom = space.InverseTransformPoint(_corners[0]);
            float y = top.y + 5f;
            if (y + height > upper.y) y = bottom.y - height - 5f;
            _box.localPosition = new Vector3(
                Mathf.Clamp(top.x, lower.x, Mathf.Max(lower.x, upper.x - width)),
                Mathf.Clamp(y, lower.y, Mathf.Max(lower.y, upper.y - height)), 0f);
        }

        private bool Build(RectTransform viewport)
        {
            var canvas = viewport.GetComponentInParent<Canvas>();
            if (canvas == null || viewport.parent == null || viewport.parent.parent == null) return false;
            _root = canvas.rootCanvas;
            // Sibling of the viewport's scroll host, so the popup never enters the scroll mask.
            _box = UIF.Round(viewport.parent.parent, "MorePlayerNameBubble",
                new Color(0.98f, 0.96f, 0.91f), 8f, false).rectTransform;
            _box.pivot = Vector2.zero;
            _box.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            _layer = _box.gameObject.AddComponent<Canvas>();
            _layer.overrideSorting = true;
            _label = UIF.Text(_box, "FullName", "", UITheme.SizeBody, UITheme.Ink,
                TextAlignmentOptions.MidlineLeft, false, true);
            _label.PlainOnly();
            _label.Tmp.raycastTarget = false;
            _label.Rect.anchorMin = Vector2.zero;
            _label.Rect.anchorMax = Vector2.one;
            _label.Rect.offsetMin = new Vector2(10f, 6f);
            _label.Rect.offsetMax = new Vector2(-10f, -6f);
            return true;
        }
    }

    internal sealed class CrewButtonLift : MonoBehaviour, ICanvasRaycastFilter
    {
        private RectTransform _viewport;
        private RectTransform _button;
        private Canvas _parentCanvas;
        private Canvas _layer;
        private GraphicRaycaster _raycaster;
        private Graphic[] _masked;
        private bool _lifted;

        public void Bind(RectTransform viewport)
        {
            _viewport = viewport;
            _button = (RectTransform)transform;
            _parentCanvas = transform.parent.GetComponentInParent<Canvas>();
        }

        // An override-sorting canvas stops the usual ancestor raycast walk at the button.
        public bool IsRaycastLocationValid(Vector2 point, Camera camera) =>
            _viewport != null && RectTransformUtility.RectangleContainsScreenPoint(_viewport, point, camera);

        private void LateUpdate()
        {
            if (_parentCanvas == null || _viewport == null) return;
            Vector3 scale = _button.localScale;
            bool enlarged = scale.x > 1.005f || scale.y > 1.005f;
            Vector2 center = _viewport.InverseTransformPoint(_button.TransformPoint(_button.rect.center));
            SetLifted(enlarged && _viewport.rect.Contains(center));
        }

        private void OnDisable() => SetLifted(false);

        private void SetLifted(bool lifted)
        {
            if (_layer == null)
            {
                if (!lifted || GetComponent<Canvas>() != null) return;
                _layer = gameObject.AddComponent<Canvas>();
                _raycaster = gameObject.AddComponent<GraphicRaycaster>();
                _masked = System.Array.FindAll(GetComponentsInChildren<Graphic>(true),
                    graphic => graphic is MaskableGraphic maskable && maskable.maskable);
            }

            if (_lifted != lifted)
            {
                _lifted = lifted;
                // A nested canvas silently ignores overrideSorting while disabled, so
                // toggle it back on first; otherwise the flag sticks and every later
                // lift is skipped, leaving the enlarged button clipped by the mask.
                _layer.enabled = true;
                _layer.overrideSorting = lifted;
                _layer.enabled = lifted;
                _raycaster.enabled = lifted;
                foreach (var graphic in _masked)
                    if (graphic is MaskableGraphic maskable && maskable != null) maskable.maskable = !lifted;
            }

            if (!lifted) return;
            _layer.sortingLayerID = _parentCanvas.sortingLayerID;
            _layer.sortingOrder = _parentCanvas.sortingOrder + 1;
        }
    }
}
