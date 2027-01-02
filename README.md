# GroveGames.Database

Save games that survive a crash: a fast local database with migrations and tamper protection. C# for Unity, Godot and .NET. Built on [GroveGames.Serialization](https://github.com/grovegs/Serialization).

[![Build Status](https://github.com/grovegs/Database/actions/workflows/release.yml/badge.svg)](https://github.com/grovegs/Database/actions/workflows/release.yml)
[![Checks](https://github.com/grovegs/Database/actions/workflows/checks.yml/badge.svg)](https://github.com/grovegs/Database/actions/workflows/checks.yml)
[![NuGet](https://img.shields.io/nuget/v/GroveGames.Database)](https://www.nuget.org/packages/GroveGames.Database)
[![Latest Release](https://img.shields.io/github/v/release/grovegs/Database)](https://github.com/grovegs/Database/releases/latest)

## Features

- **Writes in microseconds**: Every change reaches the operating system before the call returns, in about 1.5 µs with no allocation, so you can write several times per frame.
- **Crash safe**: A change survives the app crashing or being killed as soon as the call returns. A torn or corrupt last entry is detected by its checksum and discarded on the next open, so a save never loads half written.
- **Documents and collections**: Single values such as settings, and keyed collections such as players or inventory, like documents and collections in MongoDB.
- **Versioned migrations**: Each value is stored with the version of its type, and older values are migrated when their store is opened.
- **Simple storage**: One append-only file per document or collection, compacted when it is opened.

## .NET

```bash
dotnet add package GroveGames.Database
```

### Usage

Mark the stored types with `[Schema]` and open a database with their formatters:

```csharp
[Schema]
public sealed class Player
{
    public int Id;
    public string? Name;
    public long Gold;
}

using var database = new FileDatabase(path);

IDocumentCollection<int, Player> players = database.GetDocumentCollection<int, Player>("players", player => player.Id);
players.Upsert(player);
players.Remove(id);
bool found = players.TryGet(id, out var existing);

foreach (var each in players)
{
}

IDocument<Settings> settings = database.GetDocument<Settings>("settings");
var current = settings.Value;
settings.Set(current);

database.Save();
```

- **`GetDocumentCollection`** opens a collection. Keys can be `int`, `long`, `string` or `Guid`, and the key selector picks the key from each value.
- **`GetDocument`** opens a single value. `Value` is a new `T` until something is stored.
- **`Clear`** empties the whole database: every open document goes back to a new `T`, every open collection loses its items, and the files of stores that are not open are deleted with every quarantined copy. Open documents and collections stay usable. Use it when the player's data must go, such as after their account is deleted.
- **Read-only views:** `IDocument<T>` is also an `IReadOnlyDocument<T>` and `IDocumentCollection<TKey, T>` an `IReadOnlyDocumentCollection<TKey, T>`. Hand those to code that reads a store and must not write it; they show every later change.
- **Changed in place:** after changing an object you already stored, call `Upsert` or `Set` with it again to store the change.
- **Opening a name twice** returns the same instance.
- **Names:** ASCII letters, digits, `_`, `-` and `.`. A name that differs from an open store only in case is rejected, since some file systems would give both the same file.
- **String keys** must be valid UTF-16; a lone surrogate is rejected, because UTF-8 cannot store it and two keys could collide.
- **`Set(null)`** stores a new `T`, the same value a reopen would give.
- **Not thread-safe:** use a database from one thread.

### Migrations

When a change to a stored type would make existing values unreadable, write a migration for it instead of changing the values by hand. A migration upgrades a value from one version to the next by field name:

```csharp
public sealed class PlayerRenameCoins : IMigration<Player>
{
    public int FromVersion => 1;

    public void Apply(DataValue root)
    {
        root.AsObject.Rename("coins", "gold");
    }
}
```

That is all: the source generator in this package finds every `IMigration<T>` in the assembly and registers it when the assembly loads, so there is nothing to call. An older value is migrated when its store is opened.

- **Version:** a type's version is its number of migrations plus one, so a type without migrations is version 1. There is no version to declare.
- **Order:** the migrations of a type run from version 1 with none missing or repeated, and `FromVersion` returns a constant. A migration is never removed once a build with it has shipped.
- **Where:** a migration is a public or internal class or struct with a parameterless constructor, in the assembly that declares its type. An abstract class is not registered, so migrations can share a base class; each class derived from it declares its own `FromVersion`.
- **Scope:** migrations belong to the type, so every store of `T` in every database of the process uses them. They apply to the stored type itself, not to a type used as one of its members; a change inside a member is migrated by the type that contains it.
- **Newer data:** a value written with more migrations than this build has throws `FormatException` when its store is opened.

The generator reports what it cannot register:

| Diagnostic | Meaning                                                                                                            |
| ---------- | ------------------------------------------------------------------------------------------------------------------ |
| `GGD001`   | A migration is generic, not public or internal, or has no parameterless constructor                                |
| `GGD002`   | The migrations of a type do not run from version 1 without a gap or a repeat, or a `FromVersion` is not a constant |
| `GGD003`   | A migration is for a type declared in another assembly                                                             |

### Durability

| Event                                           | What is kept                                                                      |
| ----------------------------------------------- | --------------------------------------------------------------------------------- |
| The call to `Upsert`, `Remove` or `Set` returns | The change survives the app crashing, being force-quit or being killed by the OS  |
| `Save()` returns                                | Every change is on storage and also survives a power cut or OS crash              |
| Crash in the middle of a write                  | Only that write is lost; the torn entry is discarded when the file is next opened |

`Save()` syncs every open file to storage and takes a few milliseconds, so call it at safe points such as pausing, quitting or after a purchase, not after every write. If a file fails to sync, `Save()` and `Dispose()` still try every other file, then throw the first error.

### Tamper Protection

Open the database with tamper protection to reject saves that were edited outside the game:

```csharp
using var database = new FileDatabase(path, DatabaseProtection.TamperCheck(key));
```

Without it, the database uses `DatabaseProtection.None`.

- **What it does:** every entry gets an HMAC-SHA256 tag that also covers the entry before it, so entries can't be edited, removed from the middle, reordered or repeated. Each file uses its own key derived from your key and the file's name, so an entry or a file copied from another store is rejected too. Data stays readable; this detects editing, it does not hide data.
- **What it can't detect:** restoring an older copy of a whole file, or cutting the last entries off a file, which looks the same as a crash during a write. Each value is checked, but the file is not compared against anything outside the device. Files written by releases before chained tags (header version 2) are still accepted once and then upgraded, so entries of such a file kept from before the upgrade can be removed or reordered.
- **On a mismatch:** opening a document or collection throws `DatabaseTamperedException`, and the game decides what to do. A torn last write is still trimmed silently, as without a key.
- **Unreadable stores:** with an `unreadableStoreHandler`, any store that fails to open for a reason other than an IO error is moved aside and opened empty. Every moved copy is kept: `{name}.db.corrupt`, then `{name}.db.corrupt.1` and so on, so a later build can recover it. Besides tampering, this covers a value from a newer build, a migration that throws, a formatter that is missing, and a collection whose key type changed, which the file header records.
- **Existing files:** a file written without a key is rejected with `DatabaseTamperedException` when it is opened with one, since anyone could write an unprotected file. Pass `DatabaseProtection.TamperCheck(key, trustExistingFiles: true)` once to sign files you trust, such as when turning protection on for existing players. Every store file in the folder is signed again when the database opens, including stores the game does not open that session. A protected file cannot be opened without its key.
- **Key:** at least 16 bytes. Use a random key per install, stored in the platform's secure storage. A protected write costs about 0.4 µs more and allocates nothing, on .NET and on Mono and IL2CPP, because the HMAC is computed in managed code.

### Storage

Each document or collection is one file, `{name}.db`, in the database directory:

- **Format:** an 8-byte header, then one entry per change: `[length][kind][payload][CRC32]`. The payload holds the key, the version of the value when it is above 1, and the value in MessagePack.
- **Opening:** a file is read once, keeping the latest value for each key, and everything is held in memory.
- **Compaction:** if most of a file is overwritten or removed entries, it is rewritten into a temporary file, synced, and swapped in atomically. If compaction fails, the store keeps writing to its file and the next save tries again. A leftover temporary file from an interrupted compaction is removed on the next open.
- **Migrations:** values written by an older version of a type are migrated when the file is opened, and the file is then rewritten the same way with the migrated values, so each value is migrated only once.
- **New files:** creating or replacing a file also syncs its folder, so a new file can't disappear after a power cut.
- **Syncing on Apple platforms:** files are synced with `F_FULLFSYNC` on a descriptor opened by path, because IL2CPP's file handles are not descriptors. Elsewhere, or if that fails, a plain `fsync` is used.
- **Growth:** every change appends an entry, so a file grows until compaction on open or in `Save()`. Save regularly; the Unity auto-save does it on a timer.

## Unity

Install the cores through [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity) (`GroveGames.Database` and `GroveGames.SecureStorage`), then add the package and [GroveGames.SecureStorage](https://github.com/grovegs/SecureStorage), which it requires, to `Packages/manifest.json`:

```json
{
    "dependencies": {
        "com.grovegames.database": "https://github.com/grovegs/Database.git?path=src/GroveGames.Database.Unity/Packages/com.grovegames.database",
        "com.grovegames.securestorage": "https://github.com/grovegs/SecureStorage.git?path=src/GroveGames.SecureStorage.Unity/Packages/com.grovegames.securestorage"
    }
}
```

If stored types have Unity members such as `Vector3` or `Color`, also install [`com.grovegames.serialization`](https://github.com/grovegs/Serialization), which registers their formatters.

### Settings

`Project Settings > GroveGames > Database` sets the folder name, `Database` by default. It must be a single folder name; an empty or nested name falls back to `Database`. The database is stored in `Application.persistentDataPath` under that folder. The settings are kept in `Assets/Settings/GroveGames/DatabaseSettings.asset` and registered as a preloaded asset in Player Settings, so every build profile ships them. An asset left in the old `Assets/Settings/Resources/GroveGames/` folder is moved there automatically.

### Settings per build profile

A build profile can carry its own copy of the settings, for example tamper protection on for production builds only. Under Project Settings > GroveGames > Database, the Build Profile Overrides section lists the project's build profiles: add an override to a profile and edit its values there.

- A build made with a profile uses that profile's override. A profile without one uses the settings above.
- In the editor, the active profile's override is used.
- The override is stored inside the build profile asset.

### Tamper Protection in Unity

Turn on **Tamper Protection** in `Project Settings > GroveGames > Database`, or call `SetTamperProtection(true)` on the builder. Nothing else is needed: on first use the package creates a random 32-byte key for the install and keeps it in SecureStorage, the Keychain on iOS and the Keystore on Android.

The key never leaves the device, but the app's files move to a new device when a backup is restored. When the key had to be created and protected files already exist, every store file is trusted and signed with the new key, so a player who changes phones keeps their saves. While that happens a `.trust` marker sits in the database folder; it is removed once the key is stored. If the key cannot be stored, or the app is killed first, the next launch trusts and signs the files again with the key it finds, so no save is lost to a key that was not kept. Anyone who can write to the app's files could create that marker to make edited files trusted once, which is the limit of this protection.

### Overriding Settings in Code

`AddDatabase(configure)` starts from `UnityDatabaseSettings` and lets code override it, for example per environment with `UnityEnvironment` from [GroveGames.Platform](https://github.com/grovegs/Platform):

```csharp
builder.AddDatabase(ConfigureDatabase);

private static void ConfigureDatabase(IDatabaseBuilder database)
{
    database.SetTamperProtection(UnityEnvironment.IsProduction);
}
```

`SetFolderName` and `SetTamperProtection` override the matching settings. Build profiles can define a scripting symbol such as `DEVELOPMENT`, so each profile builds with its own values.

### Saving Automatically

`DatabaseAutoSave` calls `Save()` whenever the app loses focus and when it quits, and, while the app is focused, every `Auto Save Interval` seconds (60 by default; 0 turns the timer off). On iOS and Android the app loses focus as it goes to the background, so changes are synced before the OS can kill it. A failing save is logged and does not stop other handlers of the Unity event:

```csharp
var database = new FileDatabase(Path.Combine(Application.persistentDataPath, UnityDatabaseSettings.GetOrCreate().FolderName));
var autoSave = new DatabaseAutoSave(database, UnityDatabaseSettings.GetOrCreate().AutoSaveInterval);
```

Call `autoSave.Tick(Time.unscaledDeltaTime)` every frame for the timed save; `AddDatabase()` does this for you.

Dispose `autoSave` before disposing the database.

### Dependency Injection

With [GroveGames.DependencyInjection](https://github.com/grovegs/DependencyInjection) installed, register the database in your root installer:

```csharp
builder.AddDatabase();
```

It registers `IDatabase` and saves automatically for as long as the container lives, and disposing the container disposes the database.

## Godot

Download the Godot addon from the [latest release](https://github.com/grovegs/Database/releases/latest) and extract it to your project's `addons` folder. Use a `user://` path converted with `ProjectSettings.GlobalizePath` as the database directory.

## Agent Skills

The package ships an agent skill, `grovegames-database`, with the rules for game code that uses it.

- **Unity:** the package's `Skills~` folder.
- **Godot:** the addon's `skills` folder.
- **.NET:** `skills/grovegames-database/SKILL.md` in the NuGet package.

## Development

```bash
dotnet test
```

## Contributing

Contributions are welcome. Please read the [contribution guide](https://github.com/grovegs/.github/blob/main/CONTRIBUTING.md) first.

## License

Copyright © Grove Games. GroveGames.Database is open source under the [MIT license](LICENSE).

[![Grove Games](https://raw.githubusercontent.com/grovegs/.github/main/images/grove-games.svg)](https://grove.gs)
