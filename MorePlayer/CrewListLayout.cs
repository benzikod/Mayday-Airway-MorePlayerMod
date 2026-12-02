using System.Reflection;
using Mayday.UI;
using UnityEngine;
using UnityEngine.UI;

namespace MorePlayer
{
    // Adapts the pause screen's live roster; vanilla still owns its rows and moderation actions.
    internal sealed class CrewListLayout
    {
        private const float CompactScale = 0.8f;
        private const float CardHeight = 46f;
        private const float ControlGap = 4f;

        private static readonly FieldInfo CrewListField = typeof(PauseScreen).GetField(
            "crewList", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        private PauseScreen _pause;
        private RectTransform _list;
        private ScrollRect _scroll;
        private int _rowCount = -1;
        private Transform _lastRow;

        public void Refresh(PauseScreen pause)
        {
            if (_pause != pause)
            {
                _pause = pause;
                _list = null;
                _scroll = null;
                _lastRow = null;
                _rowCount = -1;
            }

            if (_scroll == null)
            {
                _list = CrewListField?.GetValue(pause) as RectTransform;
                if (_list == null || !WrapList(_list)) return;
            }

            // ApplyKickBanView still toggles the original list when switching to or from bans.
            bool showCrew = _list.gameObject.activeSelf;
            if (_scroll.gameObject.activeSelf != showCrew) _scroll.gameObject.SetActive(showCrew);
            if (!showCrew) return;

            int count = _list.childCount;
            Transform last = count == 0 ? null : _list.GetChild(count - 1);
            if (count == _rowCount && last == _lastRow) return;

            // RebuildCrew replaces all rows, even if the member count did not change.
            for (int i = 0; i < count; i++)
                if (_list.GetChild(i) is RectTransform row && row.name == "Member")
                {
                    FitMember(row);
                    var name = row.Find("Name")?.GetComponent<UIText>();
                    if (name != null && !name.GetComponent<CrewNameHover>())
                        name.gameObject.AddComponent<CrewNameHover>().Bind(name, _scroll.viewport);

                    foreach (var button in row.GetComponentsInChildren<UIButton>(true))
                        if (!button.GetComponent<CrewButtonLift>())
                            button.gameObject.AddComponent<CrewButtonLift>().Bind(_scroll.viewport);
                }

            _rowCount = count;
            _lastRow = last;
        }

        private bool WrapList(RectTransform list)
        {
            var listLayout = list.GetComponent<VerticalLayoutGroup>();
            var listSlot = list.GetComponent<LayoutElement>();
            if (listLayout == null || listSlot == null || list.parent == null ||
                list.parent.GetComponent<VerticalLayoutGroup>() == null) return false;

            int index = list.GetSiblingIndex();
            listLayout.spacing = ControlGap;
            var scroll = UIF.Scroll(list.parent, "MorePlayerCrewScroll", out RectTransform template,
                listLayout.spacing, listLayout.padding);
            scroll.transform.SetSiblingIndex(index);
            // Let Body allocate all remaining space to the viewport, never to the individual cards.
            UIF.LE(scroll.gameObject, listSlot.preferredWidth, 0f, listSlot.flexibleWidth,
                listSlot.flexibleHeight, listSlot.minWidth, 0f);

            list.SetParent(scroll.viewport, false);
            list.anchorMin = template.anchorMin;
            list.anchorMax = template.anchorMax;
            list.pivot = template.pivot;
            list.anchoredPosition = template.anchoredPosition;
            list.sizeDelta = template.sizeDelta;
            listSlot.enabled = false;
            UIF.Fit(list.gameObject, false, true);
            scroll.content = list;
            template.gameObject.SetActive(false);
            Object.Destroy(template.gameObject);

            var bar = (RectTransform)scroll.verticalScrollbar.transform;
            float inset = -scroll.viewport.offsetMax.x;
            scroll.verticalScrollbarSpacing = Mathf.Max(0f, inset - bar.sizeDelta.x);
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            _scroll = scroll;
            MaxLog.Info("pause crew list: native scroll viewport attached");
            return true;
        }

        private static void FitMember(RectTransform row)
        {
            var slot = row.GetComponent<LayoutElement>();
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            if (slot == null || layout == null) return;

            var texts = row.Find("Texts");
            var name = texts?.Find("Name");
            var status = texts?.Find("StatusLine");
            if (name == null || status == null) return;

            // The largest native control is the 50-unit mute button, now 40 units.
            layout.padding = UIF.Pad(8, 8, 3, 3);
            layout.spacing = ControlGap;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandHeight = false;
            slot.minHeight = slot.preferredHeight = CardHeight;
            slot.flexibleHeight = 0f;

            var avatar = row.Find("Avatar");
            ScaleSlot(avatar, true);
            ScaleText(avatar?.Find("Initial"));
            ScaleSlot(row.Find("Speaking"), true);
            CompactButton(row.Find("Mute"));

            Transform tools = row.Find("HostTools");
            if (tools != null) ArrangeHostTools(tools);

            int index = texts.GetSiblingIndex();
            OrderAfter(name, row, index++);
            SetSlot(name, 0f, 28f, 1f);
            ScaleText(name);

            OrderAfter(status, row, index++);
            var label = status.Find("Status");
            ScaleText(label);
            if (label != null && label.TryGetComponent(out UIText statusText)) statusText.Ellipsis();
            ScaleRect(status.Find("StatusIcon"));
            float statusWidth = 20f;
            if (status.Find("You") is RectTransform you)
            {
                ScaleRect(you);
                you.anchoredPosition *= CompactScale;
                statusWidth = 44f;
            }
            SetSlot(status, statusWidth, 22f);

            if (texts.Find("Volume") is RectTransform volume)
            {
                OrderAfter(volume, row, index);
                CompactVolume(volume);
            }
            texts.gameObject.SetActive(false);
        }

        private static void OrderAfter(Transform child, Transform parent, int index)
        {
            child.SetParent(parent, false);
            child.SetSiblingIndex(index);
        }

        private static void SetSlot(Transform target, float preferredWidth, float height, float flexibleWidth = 0f)
        {
            UIF.LE(target.gameObject, preferredWidth, height, flexibleWidth, 0f, 0f, height);
        }

        private static void ArrangeHostTools(Transform tools)
        {
            var vertical = tools.GetComponent<VerticalLayoutGroup>();
            var slot = tools.GetComponent<LayoutElement>();
            var kick = tools.Find("Kick");
            var ban = tools.Find("Ban");
            CompactButton(kick);
            CompactButton(ban);
            if (vertical == null || slot == null || kick == null) return;
            if (ban == null)
            {
                if (kick.TryGetComponent(out LayoutElement kickSlot))
                {
                    slot.minWidth = slot.preferredWidth = kickSlot.preferredWidth;
                    slot.minHeight = slot.preferredHeight = kickSlot.preferredHeight;
                }
                return;
            }

            // Unity allows only one LayoutGroup per object; keep the native container and callbacks.
            var actions = UIF.Rect("MorePlayerActions", tools);
            kick.SetParent(actions, false);
            ban.SetParent(actions, false);
            var horizontal = UIF.HLayout(actions.gameObject, ControlGap, UIF.Pad(0),
                vertical.childAlignment, true, true, false, false);
            horizontal.CalculateLayoutInputHorizontal();
            horizontal.CalculateLayoutInputVertical();
            slot.minWidth = slot.preferredWidth = horizontal.preferredWidth;
            slot.minHeight = slot.preferredHeight = horizontal.preferredHeight;
        }

        private static void CompactVolume(RectTransform volume)
        {
            if (!(volume.Find("Area") is RectTransform area) ||
                !(volume.Find("Value") is RectTransform value)) return;

            SetSlot(volume, 124f, 28f);
            value.sizeDelta = new Vector2(56f, value.sizeDelta.y);
            area.offsetMax = new Vector2(-60f, area.offsetMax.y);
            ScaleText(value);
            ScaleRect(area.Find("Track"));
            ScaleRect(area.Find("Fill Area"));
            if (area.Find("Handle Area") is RectTransform handleArea)
            {
                ScaleRect(handleArea);
                if (handleArea.Find("Handle") is RectTransform handle)
                {
                    ScaleRect(handle);
                    ScaleRect(handle.Find("Edge"));
                    ScaleRect(handle.Find("Ring"));
                }
            }
        }

        private static void CompactButton(Transform button)
        {
            ScaleSlot(button, true);
            if (button != null && button.TryGetComponent(out UIButton native) && native.Icon != null)
                ScaleRect(native.Icon.rectTransform);
        }

        private static void ScaleSlot(Transform target, bool width)
        {
            if (target == null || !target.TryGetComponent(out LayoutElement slot)) return;
            if (width)
            {
                if (slot.preferredWidth > 0f) slot.preferredWidth *= CompactScale;
                if (slot.minWidth > 0f) slot.minWidth *= CompactScale;
            }
            if (slot.preferredHeight > 0f) slot.preferredHeight *= CompactScale;
            if (slot.minHeight > 0f) slot.minHeight *= CompactScale;
        }

        private static void ScaleText(Transform target)
        {
            if (target != null && target.TryGetComponent(out UIText text)) text.Size *= CompactScale;
        }

        private static void ScaleRect(Transform target)
        {
            if (target is RectTransform rect) rect.sizeDelta *= CompactScale;
        }
    }
}
