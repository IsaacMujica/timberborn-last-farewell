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
    FarewellBook Load(int count, params Farewell[] names) { var book = new FarewellBook(new OpenPlaces(), new TownNames(new TownSave(), new OpenPlaces())); book.Load(new Loader(count, names.Select(n => n.ToText()).ToList())); return book; }
    var book = Load(4, Who("Donudor", 41, 9), Who("Mira", 12, 9), Who("Donudor", 40, 8), Who("Oak", 30, 3));
    Check("a double name is written once, with the first day", book.Names.Count == 3 && book.Names.Single(n => n.Name == "Donudor").Day == 8);
    Check("order kept, newest first", string.Join(",", book.Names.Select(n => n.Name)) == "Mira,Donudor,Oak");
    Check("farewells so far is right", book.Count == 3);
    Check("someone else with the same name stays", Load(2, Who("Mira", 12, 30), Who("Mira", 44, 9)).Count == 2);
    Check("another cause stays", Load(2, Who("Mira", 12, 9, " starved."), Who("Mira", 12, 9)).Count == 2);
    Check("older farewells beyond the book still count", Load(80, Who("Mira", 12, 9), Who("Mira", 12, 8)).Count == 79);
}
{   // the names of the whole town
    var open = new OpenPlaces();
    TownNames Start(TownSave save) { var town = new TownNames(save, open); town.Load(); return town; }
    Farewell Who(string name, int age, int day) => new(name, age, day, 0, name + " died of old age.");
    string Order(TownNames town) => string.Join(",", town.All.Select(n => n.Name));

    var save = new TownSave();
    var first = Start(save); first.PostLoad();
    var book = new FarewellBook(open, first);
    for (var k = 1; k <= 120; k++) book.Write(Who("B" + k, 40 + k % 9, k));
    Check("the book keeps 50 names, the town all 120", book.Names.Count == 50 && first.All.Count == 120);
    Check("with age and day", first.All[0].Equals(new TownName("B1", 41, 1)) && first.All[119].Day == 120);
    first.Save(save);
    var second = Start(save);
    new FarewellBook(open, second).Load(new Loader(120, book.Names.Select(n => n.ToText()).ToList()));
    second.PostLoad();
    Check("the same after loading, and the books add nothing twice", second.All.SequenceEqual(first.All));

    var old = Start(new TownSave());
    new FarewellBook(open, old).Load(new Loader(3, new[] { Who("Oak", 30, 9), Who("Mira", 12, 3) }.Select(n => n.ToText()).ToList()));
    new FarewellBook(open, old).Load(new Loader(3, new[] { Who("Elm", 33, 5) }.Select(n => n.ToText()).ToList()));
    var told = open.Told;
    old.PostLoad();
    Check("a town from before has the names still in its books, oldest first", Order(old) == "Mira,Elm,Oak");
    Check("and everybody hears of it", open.Told == told + 1);

    // saved without the mod: the list of the town is gone, the copy in the memorial came back with the building
    var back = Start(new TownSave());
    foreach (var name in TownNames.Read(first.ToTexts())) back.Find(name);
    new FarewellBook(open, back).Load(new Loader(120, book.Names.Select(n => n.ToText()).ToList()));
    foreach (var name in TownNames.Read(first.ToTexts())) back.Find(name); // a second district's memorial has the same copy
    back.PostLoad();
    Check("the mod put back: all 120 again, none twice", back.All.SequenceEqual(first.All));

    var empty = new TownSave(); var none = Start(empty); none.PostLoad(); none.Save(empty);
    var later = Start(empty); later.Find(new TownName("Ghost", 1, 1)); later.PostLoad();
    Check("an empty list counts as a list", later.All.Count == 0);
    Check("odd names survive", TownName.TryRead(new TownName("A\tb ñ", 3, 4).ToText(), out var odd) && odd.Name == "A\tb ñ" && odd.Age == 3);
    Check("a broken line is left out", !TownNames.Read(new[] { "x", "1\t2" }).Any());
}
Console.WriteLine(failed == 0 ? "ALL PASSED" : failed + " FAILED");
return failed;

class Clock : IDayNightCycle { }
