using BeaverKit;
using Timberborn.BaseComponentSystem;
using HarmonyLib;
using Timberborn.Debugging;
using Timberborn.LifeSystem;
using Timberborn.MortalSystem;
using Timberborn.Characters;
using Timberborn.QuickNotificationSystem;
using Timberborn.SelectionSystem;

namespace LastFarewell
{
    /// <summary>Buttons in the game's developer panel (Alt+Shift+Z), so that a test doesn't have to wait for old age or for a birch.</summary>
    public sealed class FarewellDevModule : IDevModule
    {
        private readonly EntitySelectionService _selection;
        private readonly LifeService _lifeService;
        private readonly QuickNotificationService _notifications;
        private readonly Elders _elders;

        public FarewellDevModule(EntitySelectionService selection, LifeService lifeService, QuickNotificationService notifications, Elders elders)
        {
            _selection = selection;
            _lifeService = lifeService;
            _notifications = notifications;
            _elders = elders;
        }

        public DevModuleDefinition GetDefinition() => new DevModuleDefinition.Builder()
            .AddMethod(DevMethod.Create("Beaver Last Farewell: selected beaver has 1.5 days left", () => SetDaysLeft(1.5f)))
            .AddMethod(DevMethod.Create("Beaver Last Farewell: selected beaver dies of old age now", DieOfOldAge))
            .AddMethod(DevMethod.Create("Beaver Last Farewell: 4 days pass for the birches of the selected grove", PassDays))
            .Build();

        private void SetDaysLeft(float days)
        {
            var life = Selected<LifeProgressor>();
            if (!life) return;
            var left = Life.DaysLeft(life);
            if (left <= 0) return; // the day has come already
            var change = (left - days) / left * (life.GetComponent<ILongevity>().ExpectedLongevity - life.LifeProgress);
            AccessTools.PropertySetter(typeof(LifeProgressor), nameof(LifeProgressor.LifeProgress)).Invoke(life, new object[] { life.LifeProgress + change });
            _elders.Update();
            _notifications.SendNotification($"{life.GetComponent<Character>().FirstName}: {Life.DaysLeft(life):0.0} days left");
        }

        private void DieOfOldAge()
        {
            var mortal = Selected<Mortal>();
            if (mortal) mortal.DieSilentlyAsSoonAsPossible(mortal.GetComponent<Character>().FirstName + " died of old age (test).");
        }

        private void PassDays()
        {
            var grove = Selected<Grove>("Select a Farewell Grove first.");
            if (grove) grove.Grow(4);
        }

        private T Selected<T>(string hint = "Select a beaver first.") where T : BaseComponent
        {
            var selected = _selection.SelectedObject;
            var component = selected ? selected.GetComponent<T>() : null;
            if (!component) _notifications.SendWarningNotification(hint);
            return component;
        }
    }
}
