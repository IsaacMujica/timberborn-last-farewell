using System;
using System.IO;
using System.Reflection;
using Bindito.Core;
using HarmonyLib;
using Timberborn.BlueprintSystem;
using Timberborn.Debugging;
using Timberborn.Emptying;
using Timberborn.EntityPanelSystem;
using Timberborn.Hauling;
using Timberborn.Illumination;
using Timberborn.LaborSystem;
using Timberborn.ModManagerScene;
using Timberborn.SimpleOutputBuildings;
using Timberborn.TemplateInstantiation;
using Timberborn.WorkSystem;
using Timberborn.Workshops;
using UnityEngine;

namespace LastFarewell
{
    public sealed class ModStarter : IModStarter
    {
        internal const string Mark = "[LastFarewell] ";

        internal static string ModPath { get; private set; }

        public void StartMod(IModEnvironment modEnvironment)
        {
            ModPath = modEnvironment.ModPath;
            try
            {
                new Harmony("LocalAI.LastFarewell").PatchAll(typeof(ModStarter).Assembly);
                Debug.Log(Mark + "patches applied");
            }
            catch (Exception error)
            {
                // The rest of the mod works without the patches: elders then live and die as in the stock game.
                Debug.LogError(Mark + "patches failed: " + error);
            }
        }
    }

    [Context("Game")]
    public sealed class FarewellConfigurator : Configurator
    {
        protected override void Configure()
        {
            Bind<BodyRegistry>().AsSingleton();
            Bind<CarriedBodies>().AsSingleton();
            Bind<Elders>().AsSingleton();
            Bind<OpenPlaces>().AsSingleton();
            Bind<TownNames>().AsSingleton();
            Bind<Memorials>().AsSingleton();
            Bind<MemorialFragment>().AsSingleton();
            Bind<Memorial>().AsTransient();
            Bind<DrumTurner>().AsTransient();
            Bind<Neighbours>().AsSingleton();
            Bind<Unease>().AsSingleton();
            Bind<NamePostFragment>().AsSingleton();
            Bind<GroveVisits>().AsTransient();
            Bind<NamePost>().AsTransient();
            Bind<FarewellFragment>().AsSingleton();
            Bind<ElderFragment>().AsSingleton();
            Bind<FarewellBook>().AsTransient();
            Bind<BodyCare>().AsTransient();
            Bind<SecondCare>().AsTransient();
            Bind<Grove>().AsTransient();
            Bind<GroveGrowth>().AsTransient();
            Bind<GroveWork>().AsTransient();
            Bind<DiggerWork>().AsTransient();
            Bind<Forge>().AsTransient();
            Bind<SecondCart>().AsTransient();
            Bind<DrillTurner>().AsTransient();
            Bind<ElderPlace>().AsTransient();
            MultiBind<TemplateModule>().ToProvider(Templates).AsSingleton();
            MultiBind<EntityPanelModule>().ToProvider<Panels>().AsSingleton();
            MultiBind<IDevModule>().To<FarewellDevModule>().AsSingleton();
            OptionalModSettings.Install(Install);
        }

        /// <summary>The order of the jobs matters: a worker takes the first one that has something to do.</summary>
        private static TemplateModule Templates()
        {
            var builder = new TemplateModule.Builder();
            builder.AddDecorator<LastFarewellBodyCareSpec, FarewellBook>();

            builder.AddDecorator<LastFarewellGroveSpec, Grove>();
            builder.AddDecorator<LastFarewellGroveSpec, GroveGrowth>();
            builder.AddDecorator<LastFarewellGroveSpec, GroveVisits>();
            builder.AddDecorator<LastFarewellGroveSpec, BodyCare>();
            builder.AddDecorator<LastFarewellGroveSpec, SecondCare>();
            builder.AddDecorator<LastFarewellGroveSpec, GroveWork>();
            builder.AddDecorator<LastFarewellGroveSpec, DiggerWork>();
            builder.AddDecorator<LastFarewellGroveSpec, EmptyOutputWorkplaceBehavior>();
            builder.AddDecorator<LastFarewellGroveSpec, LaborWorkplaceBehavior>();
            builder.AddDecorator<LastFarewellGroveSpec, WaitInsideIdlyWorkplaceBehavior>();
            builder.AddDecorator<LastFarewellGroveSpec, HaulCandidate>();
            builder.AddDecorator<LastFarewellGroveSpec, SimpleOutputInventoryHaulBehaviorProvider>();

            builder.AddDecorator<LastFarewellForgeSpec, Forge>();
            AddWorkshopJobs<LastFarewellForgeSpec>(builder);

            builder.AddDecorator<LastFarewellSecondCartSpec, SecondCart>();
            builder.AddDecorator<LastFarewellSecondCartSpec, DrillTurner>();
            AddWorkshopJobs<LastFarewellSecondCartSpec>(builder);

            builder.AddDecorator<LastFarewellElderPlaceSpec, ElderPlace>();
            builder.AddDecorator<LastFarewellNamePostSpec, NamePost>();

            builder.AddDecorator<LastFarewellMemorialSpec, Illuminator>();
            builder.AddDecorator<LastFarewellMemorialSpec, Memorial>();
            builder.AddDecorator<LastFarewellMemorialSpec, DrumTurner>();
            return builder.Build();
        }

        /// <summary>As in a stock workshop, with the dead first.</summary>
        private static void AddWorkshopJobs<T>(TemplateModule.Builder builder) where T : ComponentSpec
        {
            builder.AddDecorator<T, BodyCare>();
            builder.AddDecorator<T, ProduceWorkplaceBehavior>();
            builder.AddDecorator<T, EmptyOutputWorkplaceBehavior>();
            builder.AddDecorator<T, FillInputWorkplaceBehavior>();
            builder.AddDecorator<T, EmptyInventoriesWorkplaceBehavior>();
            builder.AddDecorator<T, RemoveUnwantedStockWorkplaceBehavior>();
            builder.AddDecorator<T, LaborWorkplaceBehavior>();
            builder.AddDecorator<T, WaitInsideIdlyWorkplaceBehavior>();
        }

        private sealed class Panels : IProvider<EntityPanelModule>
        {
            private readonly FarewellFragment _fragment;
            private readonly ElderFragment _elderFragment;
            private readonly NamePostFragment _postFragment;
            private readonly MemorialFragment _memorialFragment;

            public Panels(FarewellFragment fragment, ElderFragment elderFragment, NamePostFragment postFragment, MemorialFragment memorialFragment)
            {
                _fragment = fragment;
                _elderFragment = elderFragment;
                _postFragment = postFragment;
                _memorialFragment = memorialFragment;
            }

            public EntityPanelModule Get()
            {
                var builder = new EntityPanelModule.Builder();
                builder.AddMiddleFragment(_fragment);
                builder.AddMiddleFragment(_elderFragment);
                builder.AddMiddleFragment(_postFragment);
                builder.AddMiddleFragment(_memorialFragment);
                return builder.Build();
            }
        }
    }

    [Context("MainMenu")]
    public sealed class FarewellMenuConfigurator : Configurator
    {
        protected override void Configure() => OptionalModSettings.Install(Install);
    }

    /// <summary>Adds the settings page when eMka's Mod Settings is installed. Its part of the mod is kept in a .bin file,
    /// because the game would load a .dll at once and fail without Mod Settings.</summary>
    internal static class OptionalModSettings
    {
        private const string FileName = "LastFarewell.ModSettings.bin";
        private const string ConfiguratorName = "LastFarewell.Settings.SettingsConfigurator";
        private static Assembly _assembly;

        internal static void Install(Action<IConfigurator> install)
        {
            try
            {
                if (Find("ModSettings.Core") == null) return;
                if (_assembly == null)
                {
                    AppDomain.CurrentDomain.AssemblyResolve += (_, args) => Find(new AssemblyName(args.Name).Name);
                    _assembly = Assembly.Load(File.ReadAllBytes(Path.Combine(ModStarter.ModPath, FileName)));
                }

                install((IConfigurator)Activator.CreateInstance(_assembly.GetType(ConfiguratorName, true)));
            }
            catch (Exception error)
            {
                Debug.LogError(ModStarter.Mark + "the settings page could not be added: " + error);
            }
        }

        private static Assembly Find(string name)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name == name) return assembly;
            }

            return null;
        }
    }
}
