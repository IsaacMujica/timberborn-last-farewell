// Small stand-ins of the game's classes, only what the two tested files ask for.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace HarmonyLib
{
    public static class AccessTools
    {
        public delegate ref F FieldRef<T, F>(T of);
        public static FieldRef<T, F> FieldRefAccess<T, F>(string name) =>
            typeof(F) == typeof(float)
                ? (FieldRef<T, F>)(object)new FieldRef<Timberborn.MortalSystem.Mortal, float>((Timberborn.MortalSystem.Mortal m) => ref m._bodyDisappearanceDay)
                : (FieldRef<T, F>)(object)new FieldRef<Timberborn.MortalSystem.Mortal, string>((Timberborn.MortalSystem.Mortal m) => ref m._deathMessage);
    }
}
namespace UnityEngine
{
    public struct Vector3 { public float sqrMagnitude => 0; public static Vector3 operator -(Vector3 a, Vector3 b) => default; }
    public class Transform { public Vector3 position; }
    public static class Mathf { public static float Max(float a, float b) => Math.Max(a, b); }
}
namespace Timberborn.BaseComponentSystem
{
    public class BaseComponent
    {
        public UnityEngine.Transform Transform { get; } = new();
        public virtual T GetComponent<T>() where T : class => this as T ?? Activator.CreateInstance<T>();
        public static implicit operator bool(BaseComponent c) => c != null;
    }
}
namespace Timberborn.Beavers { public class Beaver : BaseComponentSystem.BaseComponent { } }
namespace Timberborn.Characters { public class Character : BaseComponentSystem.BaseComponent { public string FirstName; public int Age; } }
namespace Timberborn.EnterableSystem { public class Enterer : BaseComponentSystem.BaseComponent { public bool IsInside; } }
namespace Timberborn.GameDistricts
{
    public class DistrictCenter : BaseComponentSystem.BaseComponent { }
    public class Citizen : BaseComponentSystem.BaseComponent { public DistrictCenter AssignedDistrict; }
}
namespace Timberborn.MortalSystem
{
    public class Mortal : BaseComponentSystem.BaseComponent { public float _bodyDisappearanceDay; public string _deathMessage; public bool Dead => true; public bool Inside;
        public override T GetComponent<T>() => typeof(T) == typeof(EnterableSystem.Enterer) ? new EnterableSystem.Enterer { IsInside = Inside } as T : base.GetComponent<T>(); }
    public record PreMortalDiedEvent(Mortal Mortal);
}
namespace Timberborn.TimeSystem
{
    public interface IDayNightCycle { int DayNumber => 8; float PartialDayNumber => 8; float DayNumberHoursFromNow(float hours) => 8 + hours / 24; }
}
namespace Timberborn.EntitySystem { }
namespace Timberborn.SingletonSystem { public interface ILoadableSingleton { void Load(); } public interface IPostLoadableSingleton { void PostLoad(); } }
namespace BeaverKit
{
    using Timberborn.BaseComponentSystem;
    using Timberborn.MortalSystem;
    public record Death(BaseComponent Beaver, bool AlreadyDead = true, bool HasBody = true) { public Timberborn.GameDistricts.DistrictCenter District; }
    public static class Life
    {
        public static event Action<Death> Died;
        public static event Action<BaseComponent> BodyGone;
        public static readonly Dictionary<BaseComponent, string> Holders = new();
        public static void Clear() { Died = null; BodyGone = null; Holders.Clear(); }
        // As Beaver Kit 0.3.0.0 does it: a body whose time is over isn't told after loading.
        public static void Tell(Death death) { if (!death.AlreadyDead || BodyHoursLeft(death.Beaver) > 0) Died(death); }
        public static float BodyHoursLeft(BaseComponent body) => Math.Max(0, (((Mortal)body)._bodyDisappearanceDay - 8) * 24);
        public static void TellGone(BaseComponent body) => BodyGone(body);
        public static string BodyKeptBy(BaseComponent body) => Holders.GetValueOrDefault(body);
        public static bool KeepBody(BaseComponent body, string owner, float hours) => Holders.TryAdd(body, owner) || Holders[body] == owner;
        public static bool LetBodyGo(BaseComponent body, string owner, bool now = false)
        {
            if (BodyKeptBy(body) != owner) return false;
            Holders.Remove(body);
            if (now) ((Mortal)body)._bodyDisappearanceDay = 0;
            return true;
        }
    }
}
namespace Timberborn.Persistence
{
    public record PropertyKey<T>(string Name);
    public record ListKey<T>(string Name);
    public interface IObjectLoader { int Get(PropertyKey<int> key); List<string> Get(ListKey<string> key); }
    public interface IObjectSaver { void Set(PropertyKey<int> key, int value); void Set(ListKey<string> key, List<string> value); }
}
namespace Timberborn.WorldPersistence
{
    public record ComponentKey(string Name);
    public record SingletonKey(string Name);
    public interface ISaveableSingleton { void Save(ISingletonSaver saver); }
    public interface ISingletonSaver { Persistence.IObjectSaver GetSingleton(SingletonKey key); }
    public interface ISingletonLoader { bool TryGetSingleton(SingletonKey key, out Persistence.IObjectLoader loader); }
    /// <summary>A save with one list of names, or without any.</summary>
    public class TownSave : ISingletonSaver, ISingletonLoader, Persistence.IObjectSaver
    {
        public List<string> Names;
        public Persistence.IObjectSaver GetSingleton(SingletonKey key) => this;
        public bool TryGetSingleton(SingletonKey key, out Persistence.IObjectLoader loader) { loader = Names == null ? null : new Loader(0, Names); return Names != null; }
        public void Set(Persistence.PropertyKey<int> key, int value) { }
        public void Set(Persistence.ListKey<string> key, List<string> value) => Names = value;
    }
    public interface IPersistentEntity { }
    public interface IEntitySaver { Persistence.IObjectSaver GetComponent(ComponentKey key); }
    public interface IEntityLoader { bool TryGetComponent(ComponentKey key, out Persistence.IObjectLoader loader); }
    public class Loader : IEntityLoader, Persistence.IObjectLoader
    {
        private readonly int _count; private readonly List<string> _names;
        public Loader(int count, List<string> names) { _count = count; _names = names; }
        public bool TryGetComponent(ComponentKey key, out Persistence.IObjectLoader loader) { loader = this; return true; }
        public int Get(Persistence.PropertyKey<int> key) => _count;
        public List<string> Get(Persistence.ListKey<string> key) => _names;
    }
}
namespace LastFarewell
{
    public class CareJob : Timberborn.BaseComponentSystem.BaseComponent { }
    public class OpenPlaces { public int Told; public void Tell() => Told++; }
}
