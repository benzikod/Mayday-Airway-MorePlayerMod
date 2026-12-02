using System;
using System.Reflection;
using Mayday.UI;
using TMPro;
using UnityEngine;

namespace MorePlayer
{
    /// <summary>
    /// Drives the whole mod: a throttled poll that (a) re-applies the configured cap onto every live
    /// join gate and (b) injects the host-only "房间人数上限" selector into the in-game pause menu,
    /// mirroring the Play screen control. The full build has no Harmony, so nothing here is a patch --
    /// the value is simply rewritten faster than the vanilla code can reset it.
    /// </summary>
    public sealed class MaxPlayersBehaviour : MonoBehaviour
    {
        private const string RowName = "MaydayPauseMaxPlayersRow";
        private const string LabelName = "MaydayPauseMaxPlayersLabel";
        private const string SelName = "MaydayPauseMaxPlayersSel";

        // Nothing here is frame-accurate, so poll a few times a second to keep the static UIRoot
        // lookup and the Steam calls off the hot path.
        private const float PollInterval = 0.15f;

        // UIRoot.pause and PauseScreen.inviteBtn are not public in the shipping assembly, so they are
        // read through cached reflection handles instead of direct field access.
        private static FieldInfo _pauseField;
        private static FieldInfo _inviteField;

        private readonly CrewListLayout _crewLayout = new CrewListLayout();
        private GameObject _row;
        private UISelector _sel;
        private float _nextPoll;
        private bool _loggedError;
        private bool _loggedCrewError;

        private void Update()
        {
            try { Tick(); }
            catch (Exception e)
            {
                if (!_loggedError) { _loggedError = true; MaxLog.Warn("behaviour: " + e.Message); }
            }
        }

        private void LateUpdate()
        {
            try
            {
                UIRoot root = UIRoot.Instance;
                if (root == null) return;
                PauseScreen pause = GetPause(root);
                if (pause != null && pause.IsOpen) _crewLayout.Refresh(pause);
            }
            catch (Exception e)
            {
                if (!_loggedCrewError)
                {
                    _loggedCrewError = true;
                    MaxLog.Warn("pause crew layout: " + e);
                }
            }
        }

        private void Tick()
        {
            float now = Time.unscaledTime;
            if (now < _nextPoll) return;
            _nextPoll = now + PollInterval;

            // 1) Enforce the cap on every layer the vanilla build would otherwise clamp back to 4.
            MaxPlayersCore.Apply();

            // 2) The control only makes sense server-side; bail before touching any UI while we are
            //    in the main menu / lobby (this Update runs from boot).
            if (!Mirror.NetworkServer.active) return;

            UIRoot root = UIRoot.Instance;
            if (root == null)
            {
                // the whole UI was torn down; drop stale handles so we rebuild next session
                _row = null;
                _sel = null;
                return;
            }

            // Read the backing field (root.pause), NOT the UIRoot.Pause property: the property asks
            // the game to lazily build the pause screen, which must stay the game's decision. The
            // field read never constructs the screen.
            PauseScreen pause = GetPause(root);
            if (pause == null || !pause.IsOpen) return;

            if (_row == null)
            {
                _sel = null;
                Build(pause);
            }
            if (_sel == null) return;

            // keep the selector in sync if the value was changed elsewhere (e.g. the config file)
            int want = ClampIndex(MaxPlayersCore.Limit - MaxPlayersCore.MinLimit);
            if (_sel.Index != want) _sel.SetIndex(want);
        }

        private void Build(PauseScreen pause)
        {
            UIButton invite = GetInvite(pause);
            if (invite == null) return;

            Transform colT = invite.transform.parent;
            if (colT == null) return;
            if (colT.Find(RowName) != null) return; // already built

            // borrow the invite button's slot height so the row blends into the column
            float h = 56f;
            RectTransform inviteRt = invite.GetComponent<RectTransform>();
            if (inviteRt != null && inviteRt.sizeDelta.y > 20f)
                h = Mathf.Clamp(inviteRt.sizeDelta.y * 0.75f, 40f, 72f);

            RectTransform rowRt = UIF.Row(colT, RowName, h, 8f, UIF.Pad(0));
            if (rowRt == null)
            {
                MaxLog.Warn("UIF.Row returned null for pause row");
                return;
            }
            _row = rowRt.gameObject;

            // slot it right under the room-name row (MaydayKick) if present, else under the invite button
            int idx = invite.transform.GetSiblingIndex() + 1;
            Transform room = colT.Find("MaydayRoomRow");
            if (room != null) idx = room.GetSiblingIndex() + 1;
            rowRt.SetSiblingIndex(idx);

            UIF.Text(rowRt, LabelName, "房间人数上限", UITheme.SizeBody, UITheme.Ink,
                TextAlignmentOptions.Left, false, false);

            int count = MaxPlayersCore.MaxLimit - MaxPlayersCore.MinLimit + 1;
            var opts = new string[count];
            for (int i = 0; i < count; i++) opts[i] = (MaxPlayersCore.MinLimit + i).ToString();

            int i0 = ClampIndex(MaxPlayersCore.Limit - MaxPlayersCore.MinLimit);
            _sel = UIF.Selector(rowRt, SelName, opts, i0, OnChanged, 180f);
            // Do not loop: stopping at the ends keeps the 64 -> 1 wrap from ever happening.
            if (_sel != null) _sel.wrap = false;

            MaxLog.Info($"pause ui built under '{colT.name}' h={h} sel={_sel != null}");
        }

        private static PauseScreen GetPause(UIRoot root)
        {
            if (_pauseField == null)
                _pauseField = typeof(UIRoot).GetField(
                    "pause", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return _pauseField == null ? null : _pauseField.GetValue(root) as PauseScreen;
        }

        private static UIButton GetInvite(PauseScreen pause)
        {
            if (_inviteField == null)
                _inviteField = typeof(PauseScreen).GetField(
                    "inviteBtn", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return _inviteField == null ? null : _inviteField.GetValue(pause) as UIButton;
        }

        private static int ClampIndex(int i)
        {
            int max = MaxPlayersCore.MaxLimit - MaxPlayersCore.MinLimit;
            if (i < 0) return 0;
            if (i > max) return max;
            return i;
        }

        private void OnChanged(int index)
        {
            MaxPlayersCore.SetLimit(MaxPlayersCore.MinLimit + index);
        }
    }
}
