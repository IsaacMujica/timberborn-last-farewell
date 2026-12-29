using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Timberborn.BaseComponentSystem;
using Timberborn.CameraSystem;
using Timberborn.CoreUI;
using Timberborn.EntityPanelSystem;
using Timberborn.Localization;
using UnityEngine.UIElements;

namespace LastFarewell
{
    /// <summary>What goes on in a grove or forge, and its book of names. A click on a name shows where the beaver rests.</summary>
    public sealed class FarewellFragment : IEntityPanelFragment
    {
        private const float BookHeight = 150;

        private readonly ILoc _loc;
        private readonly CameraService _camera;
        private readonly StringBuilder _lines = new StringBuilder();
        private VisualElement _root;
        private Label _text;
        private ScrollView _pages;
        private BodyCare _care;
        private SecondCare _secondCare;
        private Grove _grove;
        private Forge _forge;
        private SecondCart _cart;
        private DiggerWork _digger;
        private GroveVisits _visits;
        private FarewellBook _book;
        private int _shownCount;

        public FarewellFragment(ILoc loc, CameraService camera)
        {
            _loc = loc;
            _camera = camera;
        }

        public VisualElement InitializeFragment()
        {
            _root = new NineSliceVisualElement();
            _root.AddToClassList("entity-sub-panel");
            _root.AddToClassList("bg-sub-box--green");
            _text = NewLabel();
            _pages = new ScrollView();
            _pages.style.maxHeight = BookHeight;
            _pages.style.marginTop = 6;
            _root.Add(_text);
            _root.Add(_pages);
            _root.ToggleDisplayStyle(false);
            return _root;
        }

        public void ShowFragment(BaseComponent entity)
        {
            _care = entity.GetComponent<BodyCare>();
            _secondCare = entity.GetComponent<SecondCare>();
            _grove = entity.GetComponent<Grove>();
            _forge = entity.GetComponent<Forge>();
            _cart = entity.GetComponent<SecondCart>();
            _digger = entity.GetComponent<DiggerWork>();
            _visits = entity.GetComponent<GroveVisits>();
            _book = entity.GetComponent<FarewellBook>();
            _shownCount = -1;
            UpdateFragment();
        }

        public void ClearFragment()
        {
            _care = null;
            _secondCare = null;
            _root.ToggleDisplayStyle(false);
        }

        public void UpdateFragment()
        {
            var visible = _care && _care.Enabled;
            _root.ToggleDisplayStyle(visible);
            if (!visible) return;
            _lines.Clear();
            var second = _secondCare && _secondCare.Now != CareJob.Stage.None;
            if (_care.Now != CareJob.Stage.None || !second) Add("LastFarewell." + _care.Now, _care.ForWhom);
            if (second) Add("LastFarewell." + _secondCare.Now, _secondCare.ForWhom);
            if (_grove) AddHollows();
            if (_forge) AddNeeds();
            if (_visits && _visits.HasSeats && FarewellSettings.Remembering && _book.Count == 0) Add("LastFarewell.NoVisitsYet");
            if (_digger && _digger.Digs) Add("LastFarewell.Digging", _digger.DirtDone);
            // The names of those whom the second cart brings are in the book of the forge.
            if (!_cart) Add("LastFarewell.Count", _book.Count);
            else if (_care.Now == CareJob.Stage.None && !_cart.IsReady) Add("LastFarewell.NoForge");
            var text = _lines.ToString().TrimEnd('\n');
            if (_text.text != text) _text.text = text;
            if (_shownCount == _book.Count) return;
            _shownCount = _book.Count;
            _pages.ToggleDisplayStyle(_book.Count > 0);
            _pages.Clear();
            foreach (var name in _book.Names) _pages.Add(NewLine(name));
        }

        private Label NewLine(Farewell name)
        {
            var line = NewLabel();
            line.text = Line(_loc, name);
            var hollow = _grove && name.Place > 0 && name.Place <= _grove.Hollows.Count ? _grove.Hollows[name.Place - 1] : null;
            if (hollow != null) line.RegisterCallback<ClickEvent>(_ => _camera.MoveTargetTo(hollow.Place.position));
            return line;
        }

        internal static Label NewLabel()
        {
            var label = new Label();
            label.AddToClassList("entity-panel__text");
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        private void AddHollows()
        {
            var hollows = _grove.Hollows;
            Add("LastFarewell.Hollows", hollows.Count(hollow => hollow.Use == Grove.Use.FarewellBirch),
                hollows.Count(hollow => hollow.Use == Grove.Use.Birch), hollows.Count(hollow => hollow.Use == Grove.Use.Free));
            var dug = hollows.Count(hollow => hollow.Dug);
            if (dug > 0) Add("LastFarewell.Dug", dug);
            if (hollows.All(hollow => hollow.Use != Grove.Use.Free)) Add("LastFarewell.Full");
            if (hollows.Any(hollow => hollow.DryDays > 0)) Add("LastFarewell.Dry");
        }

        private void AddNeeds()
        {
            if (_care.NumberBrought > 0) Add("LastFarewell.Brought", _care.NumberBrought);
            if (_care.Now == CareJob.Stage.Caring && _forge.HasPower) return;
            if (!_forge.HasLogs) Add("LastFarewell.NeedsLogs", _forge.Spec.Logs);
            if (!_forge.HasScrapMetal) Add("LastFarewell.NeedsScrapMetal", _forge.Spec.ScrapMetal);
            if (!_forge.HasPower) Add("LastFarewell.NeedsPower");
        }

        /// <summary>The game's own sentence names the beaver and the cause.</summary>
        internal static string Line(ILoc loc, Farewell farewell) => string.Format(CultureInfo.InvariantCulture,
            loc.T(farewell.Place > 0 ? "LastFarewell.LineWithHollow" : "LastFarewell.Line"),
            farewell.Day, string.IsNullOrEmpty(farewell.Message) ? farewell.Name : farewell.Message, farewell.Age, farewell.Place);

        private void Add(string key, params object[] values) =>
            _lines.Append(string.Format(CultureInfo.InvariantCulture, _loc.T(key), values)).Append('\n');
    }
}
