using Bindito.Core;
using ModSettings.Core;
using Timberborn.Modding;
using Timberborn.SettingsSystem;

namespace LastFarewell.Settings
{
    public sealed class SettingsConfigurator : Configurator
    {
        protected override void Configure() => Bind<FarewellModSettings>().AsSingleton();
    }

    public sealed class FarewellModSettings : ModSettingsOwner
    {
        public FarewellModSettings(ISettings settings, ModSettingsOwnerRegistry registry, ModRepository repository)
            : base(settings, registry, repository)
        {
        }

        protected override string ModId => "LocalAI.LastFarewell";

        public override ModSettingsContext ChangeableOn => ModSettingsContext.All;

        public ModSetting<bool> EldersWalkToTheGrove { get; } = Switch("EldersWalkToTheGrove");

        public ModSetting<bool> EldersRetire { get; } = Switch("EldersRetire");

        public ModSetting<bool> OldStories { get; } = Switch("OldStories");

        public ModSetting<bool> EldersTeach { get; } = Switch("EldersTeach");

        public ModSetting<bool> Remembering { get; } = Switch("Remembering");

        public ModSetting<bool> Gathering { get; } = Switch("Gathering");

        public ModSetting<bool> BodiesUpset { get; } = Switch("BodiesUpset", false);

        protected override void OnAfterLoad()
        {
            foreach (var setting in new[] { EldersWalkToTheGrove, EldersRetire, OldStories, EldersTeach, Remembering, Gathering, BodiesUpset })
            {
                setting.ValueChanged += (_, _) => Apply();
            }

            Apply();
        }

        private static ModSetting<bool> Switch(string name, bool on = true) =>
            new ModSetting<bool>(on, ModSettingDescriptor.CreateLocalized("LastFarewell.Setting." + name));

        private void Apply() => FarewellSettings.Set(EldersWalkToTheGrove.Value, EldersRetire.Value, OldStories.Value,
            EldersTeach.Value, Remembering.Value, Gathering.Value, BodiesUpset.Value);
    }
}
