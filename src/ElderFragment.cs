using System.Globalization;
using System.Text;
using BeaverKit;
using Timberborn.BaseComponentSystem;
using Timberborn.Characters;
using Timberborn.CoreUI;
using Timberborn.EntityPanelSystem;
using Timberborn.Localization;
using UnityEngine.UIElements;

namespace LastFarewell
{
    /// <summary>Who has retired to this place, and what the elders do there.</summary>
    public sealed class ElderFragment : IEntityPanelFragment
    {
        private readonly ILoc _loc;
        private readonly Elders _elders;
        private readonly StringBuilder _lines = new StringBuilder();
        private VisualElement _root;
        private Label _text;
        private ElderPlace _place;

        public ElderFragment(ILoc loc, Elders elders)
        {
            _loc = loc;
            _elders = elders;
        }

        public VisualElement InitializeFragment()
        {
            _root = new NineSliceVisualElement();
            _root.AddToClassList("entity-sub-panel");
            _root.AddToClassList("bg-sub-box--green");
            _text = new Label();
            _text.AddToClassList("entity-panel__text");
            _text.style.whiteSpace = WhiteSpace.Normal;
            _root.Add(_text);
            _root.ToggleDisplayStyle(false);
            return _root;
        }

        public void ShowFragment(BaseComponent entity)
        {
            _place = entity.GetComponent<ElderPlace>();
            UpdateFragment();
        }

        public void ClearFragment()
        {
            _place = null;
            _root.ToggleDisplayStyle(false);
        }

        public void UpdateFragment()
        {
            var visible = _place && _place.Enabled;
            _root.ToggleDisplayStyle(visible);
            if (!visible) return;
            _lines.Clear();
            Add("LastFarewell.Elders", _place.EldersSeated, _place.Spec.ElderSeats);
            foreach (var elder in _elders.EldersOf(_place))
            {
                // Old age is only checked at dawn, so the time can run out hours before the end.
                var daysLeft = Life.DaysLeft(elder);
                Add(daysLeft < .05f ? "LastFarewell.ElderLastHours" : "LastFarewell.Elder", elder.GetComponent<Character>().FirstName, daysLeft);
            }

            if (!FarewellSettings.EldersRetire) Add("LastFarewell.EldersWorkOn");
            if (_place.Spec.SciencePerHour > 0) Add("LastFarewell.Science", _place.SciencePerHour);
            if (_place.IsSchool && FarewellSettings.EldersTeach)
            {
                if (_place.TeachersPresent == 0) Add(_place.EldersSeated == 0 ? "LastFarewell.NoLessons" : "LastFarewell.NoLessonsPower");
                else Add("LastFarewell.Lessons", _place.EldersTeaching, _place.KitsInside);
            }

            var text = _lines.ToString().TrimEnd('\n');
            if (_text.text != text) _text.text = text;
        }

        private void Add(string key, params object[] values) =>
            _lines.Append(string.Format(CultureInfo.InvariantCulture, _loc.T(key), values)).Append('\n');
    }
}
