using System;
using System.Collections.Generic;
using System.Linq;
using BeaverKit;
using LastFarewell;
using Timberborn.BaseComponentSystem;
using Timberborn.MortalSystem;
using Timberborn.TimeSystem;
using Timberborn.WorldPersistence;
using UnityEngine;

var failed = 0;
void Check(string what, bool right) { Console.WriteLine((right ? "ok    " : "FAIL  ") + what); if (!right) failed++; }

CareJob forge = new(), drill = new();
BodyRegistry Town() { Life.Clear(); var r = new BodyRegistry(new Clock()); r.Load(); return r; }
var here = new Vector3();

{   // the reported fault: the forge names its body first, and the dead are told after it
    var registry = Town(); var body = new Mortal { _bodyDisappearanceDay = 9 };
    registry.Take(body, forge);
    Life.Tell(new Death(body));
    Check("a body in care isn't looked for after loading", !registry.AnyWaiting && !registry.TakeNearest(here, null, drill));
}
{   var registry = Town(); var body = new Mortal { _bodyDisappearanceDay = 9 };
    Life.Tell(new Death(body)); registry.Take(body, forge);
    Check("also when the event comes first", !registry.AnyWaiting);
}
{   var registry = Town(); var body = new Mortal { _bodyDisappearanceDay = 9 };
    Life.Tell(new Death(body));
    Check("a body nobody holds is still fetched after loading", registry.TakeNearest(here, null, drill) == body && registry.IsTakenBy(body, drill));
    registry.GiveBack(body, drill);
    Check("given back, it waits again", registry.AnyWaiting && !registry.IsTaken(body));
}
{   var registry = Town(); var body = new Mortal { _bodyDisappearanceDay = 7.999f };
    Life.Tell(new Death(body));
    Check("a body let go right before the save isn't fetched", !registry.AnyWaiting);
}
{   var registry = Town(); var body = new Mortal { _bodyDisappearanceDay = 9 };
    Life.Tell(new Death(body)); Life.KeepBody(body, "AnotherMod", 5);
    Check("a body that another mod keeps is left alone", !registry.TakeNearest(here, null, drill));
    Life.LetBodyGo(body, "AnotherMod");
    Check("and fetched once that mod lets go", registry.TakeNearest(here, null, drill) == body);
    registry.KeepFor(body, 24); registry.LetGo(body); Life.Tell(new Death(body));
    Check("let go by us, it is over", body._bodyDisappearanceDay == 0 && !registry.AnyWaiting);
}
{   var registry = Town();
    Mortal fresh = new() { _bodyDisappearanceDay = 8 + 23 / 24f }, old = new() { _bodyDisappearanceDay = 8 + 19 / 24f };
    Life.Tell(new Death(fresh)); Life.Tell(new Death(old));
    Check("only the body that has lain there for 4 hours upsets others", registry.LeftAloneFor(4).Single() == old);
}
{   var registry = Town(); Life.Tell(new Death(new Mortal { _bodyDisappearanceDay = 9 }, HasBody: false));
    Check("nobody looks for one who died far away", !registry.AnyWaiting);
}
{   var registry = Town(); Mortal onThePorch = new() { _bodyDisappearanceDay = 9, Inside = true }, outside = new() { _bodyDisappearanceDay = 9 };
    Life.Tell(new Death(onThePorch)); Life.Tell(new Death(outside));
    Check("whoever lies outside is fetched first, then those inside a building", registry.TakeNearest(here, null, forge) == outside && registry.TakeNearest(here, null, drill) == onThePorch);
    Check("two sleds never go for the same body", registry.IsTakenBy(outside, forge) && registry.IsTakenBy(onThePorch, drill) && !registry.AnyWaiting);
}
{   // an old save where both hold the same body: the care that has begun goes first
    var registry = Town(); var body = new Mortal { _bodyDisappearanceDay = 9 };
    registry.Take(body, drill); registry.Take(body, forge);
    registry.GiveBack(body, drill);
    Check("the second holder can't put it back on the list", !registry.AnyWaiting && registry.IsTakenBy(body, forge));
    Life.TellGone(body);
    Check("a deleted body is forgotten", !registry.IsTaken(body));
}
{   Farewell Who(string name, int age, int day, string why = " died of old age.") => new(name, age, day, 0, name + why);
    FarewellBook Load(int count, params Farewell[] names) { var book = new FarewellBook(new OpenPlaces()); book.Load(new Loader(count, names.Select(n => n.ToText()).ToList())); return book; }
    var book = Load(4, Who("Donudor", 41, 9), Who("Mira", 12, 9), Who("Donudor", 40, 8), Who("Oak", 30, 3));
    Check("a double name is written once, with the first day", book.Names.Count == 3 && book.Names.Single(n => n.Name == "Donudor").Day == 8);
    Check("order kept, newest first", string.Join(",", book.Names.Select(n => n.Name)) == "Mira,Donudor,Oak");
    Check("farewells so far is right", book.Count == 3);
    Check("someone else with the same name stays", Load(2, Who("Mira", 12, 30), Who("Mira", 44, 9)).Count == 2);
    Check("another cause stays", Load(2, Who("Mira", 12, 9, " starved."), Who("Mira", 12, 9)).Count == 2);
    Check("older farewells beyond the book still count", Load(80, Who("Mira", 12, 9), Who("Mira", 12, 8)).Count == 79);
}
Console.WriteLine(failed == 0 ? "ALL PASSED" : failed + " FAILED");
return failed;

class Clock : IDayNightCycle { }
