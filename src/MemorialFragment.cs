using System;
using System.Globalization;
using System.Text;
using Timberborn.BaseComponentSystem;
using Timberborn.CoreUI;
using Timberborn.EntityPanelSystem;
using Timberborn.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFarewell
{
    /// <summary>All names of the town, newest first, a page at a time: there can be thousands.</summary>
    public sealed class MemorialFragment : IEntityPanelFragment
    {
        internal const int NamesOnPage = 12;

        private readonly ILoc _loc;
        private readonly TownNames _names;
        private readonly OpenPlaces _open;
        private readonly StringBuilder _lines = new StringBuilder();
        private VisualElement _root;
        private Label _text;
        private Label _page;
        private Label _pageNumber;
        private VisualElement _buttons;
        private Button _newer;
        private Button _older;
        private Memorial _memorial;
        private int _first;

        public MemorialFragment(ILoc loc, TownNames names, OpenPlaces open)
        {
            _loc = loc;
            _names = names;
            _open = open;
        }

        public VisualElement InitializeFragment()
        {
            _root = new NineSliceVisualElement();
            _root.AddToClassList("entity-sub-panel");
            _root.AddToClassList("bg-sub-box--green");
            _text = FarewellFragment.NewLabel();
            _page = FarewellFragment.NewLabel();
            _page.style.marginTop = 6;
            _pageNumber = FarewellFragment.NewLabel();
            _pageNumber.style.flexGrow = 1;
            _pageNumber.style.unityTextAlign = TextAnchor.MiddleCenter;
            _newer = NewButton("<", () => Turn(-NamesOnPage));
            _older = NewButton(">", () => Turn(NamesOnPage));
            _buttons = new VisualElement();
            _buttons.style.flexDirection = FlexDirection.Row;
            _buttons.style.alignItems = Align.Center;
            _buttons.style.marginTop = 4;
            _buttons.Add(_newer);
            _buttons.Add(_pageNumber);
            _buttons.Add(_older);
            _root.Add(_text);
            _root.Add(_page);
            _root.Add(_buttons);
            _root.ToggleDisplayStyle(false);
            _open.Changed += (_, _) => Show();
            return _root;
        }

        public void ShowFragment(BaseComponent entity)
        {
            _memorial = entity.GetComponent<Memorial>();
            _first = 0;
            Show();
        }

        public void ClearFragment()
        {
            _memorial = null;
            _root.ToggleDisplayStyle(false);
        }

        public void UpdateFragment()
        {
        }

        /// <summary>The first name of the page after a turn, so that no page is empty.</summary>
        internal static int FirstAfter(int first, int turn, int count) => Math.Max(0, first + turn >= count ? first : first + turn);

        private void Turn(int names)
        {
            _first = FirstAfter(_first, names, _names.All.Count);
            Show();
        }

        private void Show()
        {
            var visible = _memorial && _memorial.Finished;
            _root.ToggleDisplayStyle(visible);
            if (!visible) return;
            var all = _names.All;
            _lines.Clear();
            if (!FarewellSettings.Remembering) Add("LastFarewell.RememberingOff");
            else if (!_memorial.District) Add("LastFarewell.MemorialNoDistrict");
            else if (_memorial.IsSecond) Add("LastFarewell.MemorialSecond");
            Add("LastFarewell.MemorialNames", all.Count);
            if (_memorial.NextRing > 0) Add(_memorial.Spec.NextRingLocKey, _memorial.NextRing);
            _text.text = _lines.ToString().TrimEnd('\n');

            _lines.Clear();
            var last = Math.Min(_first + NamesOnPage, all.Count);
            for (var k = _first; k < last; k++)
            {
                var name = all[all.Count - 1 - k];
                Add("LastFarewell.MemorialLine", name.Name, name.Age, name.Day);
            }

            _page.text = _lines.ToString().TrimEnd('\n');
            _page.ToggleDisplayStyle(all.Count > 0);
            _buttons.ToggleDisplayStyle(all.Count > NamesOnPage);
            _pageNumber.text = string.Format(CultureInfo.InvariantCulture, _loc.T("LastFarewell.MemorialPage"), _first + 1, last, all.Count);
            _newer.SetEnabled(_first > 0);
            _older.SetEnabled(last < all.Count);
        }

        private static Button NewButton(string text, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            var style = button.style;
            style.minWidth = style.minHeight = 26;
            style.color = Color.white;
            style.unityTextAlign = TextAnchor.MiddleCenter;
            style.backgroundColor = new Color(.09f, .16f, .14f);
            style.borderLeftWidth = style.borderRightWidth = style.borderTopWidth = style.borderBottomWidth = 2;
            style.borderLeftColor = style.borderRightColor = style.borderTopColor = style.borderBottomColor = new Color(.25f, .33f, .29f);
            return button;
        }

        private void Add(string key, params object[] values) =>
            _lines.Append(string.Format(CultureInfo.InvariantCulture, _loc.T(key), values)).Append('\n');
    }
}
