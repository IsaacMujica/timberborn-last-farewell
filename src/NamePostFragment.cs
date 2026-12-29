using System.Linq;
using Timberborn.BaseComponentSystem;
using Timberborn.CoreUI;
using Timberborn.EntityPanelSystem;
using Timberborn.Localization;
using UnityEngine.UIElements;

namespace LastFarewell
{
    /// <summary>The newest names of all forges, on a Name Post.</summary>
    public sealed class NamePostFragment : IEntityPanelFragment
    {
        private const int NamesShown = 8;

        private readonly ILoc _loc;
        private readonly OpenPlaces _open;
        private VisualElement _root;
        private Label _text;
        private NamePost _post;

        public NamePostFragment(ILoc loc, OpenPlaces open)
        {
            _loc = loc;
            _open = open;
        }

        public VisualElement InitializeFragment()
        {
            _root = new NineSliceVisualElement();
            _root.AddToClassList("entity-sub-panel");
            _root.AddToClassList("bg-sub-box--green");
            _text = FarewellFragment.NewLabel();
            _root.Add(_text);
            _root.ToggleDisplayStyle(false);
            _open.Changed += (_, _) => Show();
            return _root;
        }

        public void ShowFragment(BaseComponent entity)
        {
            _post = entity.GetComponent<NamePost>();
            Show();
        }

        public void ClearFragment()
        {
            _post = null;
            _root.ToggleDisplayStyle(false);
        }

        public void UpdateFragment()
        {
        }

        private void Show()
        {
            var visible = _post && _post.Finished;
            _root.ToggleDisplayStyle(visible);
            if (!visible) return;
            var names = _open.ForgeNames().Take(NamesShown).Select(name => FarewellFragment.Line(_loc, name)).ToList();
            _text.text = !FarewellSettings.Remembering ? _loc.T("LastFarewell.RememberingOff")
                : names.Count == 0 ? _loc.T("LastFarewell.NoNamesYet") : string.Join("\n", names);
        }
    }
}
