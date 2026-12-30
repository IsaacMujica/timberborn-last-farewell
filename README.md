# Beaver Last Farewell

Beaver Last Farewell (until 0.6.1.3 "Last Farewell") is a Timberborn mod in which dead beavers are brought home and cared for, and elders get a happy place for their last days. Folktails and Iron Teeth each have their own way.

[Steam Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3865763188) · [mod.io page](https://mod.io/g/timberborn/m/last-farewell) · [All my Timberborn mods](https://github.com/IsaacMujica/timberborn-mods)

![A Farewell Grove with birches over the mounds](pictures/01-grove.jpg)

## What it does for players

- Folktails lay their dead to rest in a grove, with a birch over each one.
- Iron Teeth bring them to a forge, where a plate with the name goes on the wall.
- Elders stop working for their last two days and sit together in a warm place.
- Beavers remember those who died, for more wellbeing.
- Read who died, when, how old and why, in the book of each grove and forge.
- A town memorial keeps every name for good, and grows with the number of names.

![A keeper brings a dead beaver home on a branch sled](pictures/02-sled.jpg)

![A Farewell Forge with its fire lit and a Name Post beside it](pictures/05-forge.jpg)

## Requirements

- Timberborn 1.1.2.9 or newer
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=3284904751) 2.4.1 or newer
- [Package Beaver](https://steamcommunity.com/sharedfiles/filedetails/?id=3865357342) 0.5.0.0 or newer
- Optional: [Mod Settings](https://steamcommunity.com/sharedfiles/filedetails/?id=3283831040) 1.1.1 or newer, to change the settings

## The buildings

| Building | Faction | Size | Workers | Power | Cost | Science |
|---|---|---|---|---|---|---|
| Digging Burrow | Folktails | 3 × 3 × 3 | 1 |  | 25 logs, 5 planks | 120 |
| Elders' Porch | Folktails | 3 × 3 × 2 |  |  | 25 logs, 10 planks | 100 |
| Farewell Forge | Iron Teeth | 2 × 4 × 3 | 1 | 100 hp | 40 planks, 10 gears, 10 scrap metal | 150 |
| Farewell Grove | Folktails | 5 × 5 × 3 | 2 |  | 30 logs, 10 planks | 60 |
| Memory Tree | Folktails | 3 × 3 × 5 |  |  | 150 logs, 60 treated planks, 40 paper | 5000 |
| Name Post | Iron Teeth | 1 × 1 × 2 |  |  | 10 planks, 2 metal parts | 300 |
| Old Hands' Club | Iron Teeth | 3 × 2 × 2 |  | 25 hp | 30 planks, 5 gears | 100 |
| Pit Drill | Iron Teeth | 2 × 3 × 3 | 1 | 50 hp | 30 planks, 10 gears, 5 scrap metal | 200 |
| Roll of Names | Iron Teeth | 3 × 3 × 5 |  | 100 hp | 80 planks, 40 gears, 40 metal blocks | 5000 |

- **Farewell Grove**: two keepers bring the dead on branch sleds, wherever they died, and lay them in one of 20 hollows. A birch grows over each. When it is cut for wood, the hollow is free again. It needs real ground. One grove manages about 4 or 5 burials a day, enough for about 300 beavers.
- **Digging Burrow**: four more hollows that are always ready, so a burial takes half an hour. The digger also digs the grove's hollows ahead of time, which halves the work there, and digs dirt the rest of the day.
- **Elders' Porch**: elders sit by the fire and tell old stories to the kits. Nobody else comes in.
- **Farewell Forge**: the porter brings the body on a cart, and the fire burns for an hour. In between, the porter melts 2 scrap metal into a metal block in four hours.
- **Pit Drill**: digs dirt, and its driller has a second cart for the forge. The cart needs no power.
- **Old Hands' Club**: elders sit in the warm and give a little science.
- **Name Post**: shows the last names of your forges. Beavers who pass it remember them.
- **Memory Tree**: the town memorial of the Folktails. It keeps the name, age and day of every beaver the town said farewell to. At 25, 50, 100 and 200 names it gets another ring of lanterns, which is only for show.
- **Roll of Names**: the town memorial of the Iron Teeth. It does the same, with another drum of name plates on its axle each time, and it turns with power.

Each district needs one memorial. A second one says so and does nothing.

![A Digging Burrow with its open hollows](pictures/07-burrow.jpg)

![An Elders' Porch with its fire and the kits' mats](pictures/04-porch.jpg)

![Four elders in an Old Hands' Club](pictures/06-club.jpg)

![A Memory Tree with all four rings of lanterns](pictures/08-memory-tree.jpg)

![A Roll of Names with three drums on its axle](pictures/09-roll-of-names.jpg)

## How it works

### Fetching the dead
The mod keeps a list of beavers who died. A keeper or porter takes the nearest one, those outside first, and pulls the body home on a sled or cart. Bots are left out: they are machines.

### Elders
At dawn the mod looks for beavers with two days or less to live. They retire only when there is a free seat in a porch or club. With a grove, they walk there at dawn on their last day.

### Remembering

| Need | Wellbeing | Where |
|---|---|---|
| Farewell | 2 | A visit to the grove, or passing a Name Post |
| Old stories, for kits | 1 | Elders' Porch |
| Town memorial | 3 | Within 15 tiles of a Memory Tree or Roll of Names |

Up to four neighbours with nothing to do come to a burial, and the forge rings a bell. The book of a grove or forge keeps its last 50 names. The memorial works from one list for the whole town, so names stay when a grove or forge is taken down. It works without any name too, so a town gains nothing from more deaths.

![A burial, with neighbours beside the grave](pictures/03-burial.jpg)

### What it changes in the game
Harmony patches change when elders take work and where they go when they are idle or about to die, keep the seats of the porch and club for elders, and let the stories be switched off. Without these buildings, the game stays as it was.

### What it saves
Errands on the way, the state of each hollow, the books of names, the list of all names in the town, and who has retired.

## Settings

With Mod Settings installed:

| Setting | At first |
|---|---|
| Elders walk to the grove at dawn on their last day | On |
| Elders stop working for their last two days, when there is a seat for them | On |
| Elders tell old stories | On |
| Elders teach kits (only with Beaver Library) | On |
| Beavers remember: visits to the grove, Name Posts and town memorials | On |
| Neighbours come to a burial, and the forge rings a bell | On |
| A body left alone for more than 4 hours upsets the beavers near it | Off |

## Works with other mods

- **[Better Toolbar](https://steamcommunity.com/sharedfiles/filedetails/?id=3860876701)** 0.6.8 or newer: supported. Without it the buildings have a toolbar group of their own.
- **Package Beaver** gives keepers, porters, diggers and drillers their own hats.
- **[Beaver Library](https://github.com/IsaacMujica/timberborn-beaver-library)**: the porch and the club also work as small schools, where elders teach kits.

## Removing the mod

Save once with the mod installed, then remove it. In that save, a stock building is written in the place of each building: for example an Agora for the grove and a Smelter for the forge. If you put the mod back before you save again, the buildings return. The books and the list of names are gone when you play on without the mod. The list is in [removal/standins.txt](removal/standins.txt). Keep a copy of your save.

## Build it yourself

You need the .NET SDK and your own copy of Timberborn, and Harmony and Package Beaver from the Workshop. Their files are not included here. The projects target .NET Standard 2.1. Point them at the Steam library that holds the game:

```
dotnet build LastFarewell.csproj -c Release -o out -p:SteamLibrary="C:/Program Files (x86)/Steam" -p:BeaverKitDirectory="<folder with BeaverKit.dll>"
dotnet build stubs/ModSettings.Core.csproj -c Release -o out/stub -p:SteamLibrary="C:/Program Files (x86)/Steam"
dotnet build optional/LastFarewell.ModSettings.csproj -c Release -o out/settings -p:SteamLibrary="C:/Program Files (x86)/Steam" -p:ModSettingsDirectory="<full path>/out/stub" -p:FarewellAssembly="<full path>/out/LastFarewell.dll"
dotnet build removal/SafeRemoval.csproj -c Release -o out/removal -p:SteamLibrary="C:/Program Files (x86)/Steam" -p:AssemblyName=LastFarewell.SafeRemoval -p:StandInMap=standins.txt
```

Copy the `LastFarewell` folder to `Documents/Timberborn/Mods` and put these into it: `LastFarewell.dll`, `LastFarewell.SafeRemoval.dll`, and `LastFarewell.ModSettings.dll` renamed to `LastFarewell.ModSettings.bin`. Without that last file the mod works, but it has no settings page. `stubs` holds only the signatures that the settings page calls, so that you can build without Mod Settings.

`dotnet run --project tests` checks the list of dead beavers, the book of names and the list of the whole town without starting the game.

## Report a problem

Post in the Discussions tab of the [Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3865763188) and attach your full log:

1. Close the game right after the problem happens, because the log is replaced each time the game starts.
2. Press Win+R, paste `%USERPROFILE%\AppData\LocalLow\Mechanistry\Timberborn` and press Enter.
3. Take `Player.log`, or `Player-prev.log` if you already restarted the game.
4. If the game showed an error window, also take the newest zip from `Documents\Timberborn\Error reports`.
5. Upload the files to a file host and paste the link in your post, with what you were doing and your mod list.

## About

- Version described: 0.7.0.2. The version history is in the Workshop page's Change Notes.
- Made with the help of AI: AI tools were used to write, test and document this mod.
- Licence: [MIT](LICENSE). You may reuse and change this code if you keep the copyright notice. It covers this repository only, not the game or other mods.
- This is a fan-made mod. It is not made or endorsed by Mechanistry.
