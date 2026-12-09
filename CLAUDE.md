# CLAUDE.md

## Commands

```bash
dotnet build
dotnet format
dotnet test
dotnet pack -c Release
```

## Code Rules

- Use initializers only in constructor bodies, not field declarations (except for static constants and simple static readonly values)
- Use zero-allocation APIs (Span\<T\>, ReadOnlySpan\<T\>, stackalloc, etc.) when available
- net10.0 supports most optimizations natively
- netstandard2.1 includes Span\<T\>/ReadOnlySpan\<T\> natively
- For netstandard2.1: use official NuGet packages only when needed (e.g., `System.Threading.Channels`, `Microsoft.Bcl.TimeProvider`)
- When no official package exists, write polyfills in `Polyfills/` using C# 14 extension members
- Follow `.editorconfig` naming: `_camelCase` for private fields, `s_camelCase` for static, `IPascalCase` for interfaces
- Seal implementation classes unless designed for inheritance
- Interface-first design for public APIs
- Use readonly for fields that don't change after construction
- Use ArgumentNullException.ThrowIfNull(), ArgumentOutOfRangeException.ThrowIfGreaterThan(), and ObjectDisposedException.ThrowIf() for validation
- For thread-safe classes: use volatile int _disposed with Interlocked for disposal
- For single-threaded classes: use bool _disposed
- Create separate concurrent implementations when thread safety is needed (e.g., ObjectPool vs ConcurrentObjectPool)
- Only use volatile and Interlocked when concurrent access is required

## Performance Rules

- Avoid LINQ in hot paths (use for loops instead)
- Prefer structs for small data types (< 16 bytes)
- Use ArrayPool\<T\> for temporary buffers
- Use stackalloc for small allocations (< 1KB)
- Use FrozenDictionary/FrozenSet for read-only lookups after initialization
- Use ImmutableArray for immutable collections
- Use List\<T\> for mutable collections
- Prefer ValueTask over Task when result is often synchronous

## Testing Rules

- Use xUnit v3
- No mocking frameworks (no Moq)
- Create private test doubles as nested classes within test files
- Name test doubles with "Test" prefix (e.g., TestLogProcessor)
- Make test doubles private sealed nested classes
- Test file names mirror source file names with "Tests" suffix
- Each test file must be self-contained
- Use AAA pattern (Arrange-Act-Assert)
- Test method naming: MethodName_Condition_Expected

## Architecture

- Core library targets: `net10.0` (AOT enabled) and `netstandard2.1`
- Polyfills in `Polyfills/` folder for netstandard2.1 compatibility
- Unity package extends core via `netstandard2.1` dependency
- Godot addon extends core via `net10.0` dependency

## Unity/Godot Engine Code Rules

- Never throw C# exceptions (ArgumentNullException, ArgumentException, etc.) in engine implementations
- Use engine-specific error handling instead:
    - Unity: `Debug.LogError()`, `Debug.LogWarning()`, `Debug.Assert()`
    - Godot: `GD.PushError()`, `GD.PushWarning()`, `GD.Assert()`
- Check parameters for null and provide fallback values with engine logging
- Example Unity: `if (settings == null) { Debug.LogError("Settings cannot be null"); settings = CreateInstance<Settings>(); }`
- Example Godot: `if (settings == null) { GD.PushError("Settings cannot be null"); settings = new(); }`

## Unity/Godot Configuration Patterns

**Unity Settings:**

- The core has `I<Name>Settings` and a plain `<Name>Settings`. The Unity asset is `Unity<Name>Settings`, a ScriptableObject that implements the interface, stored at `Assets/Settings/GroveGames/<Name>Settings.asset`
- The editor registers the asset as an `EditorBuildSettings` config object and as a preloaded asset in Player Settings, so every build profile ships it. A build processor does the same before each build
- `GetOrCreate()` returns the config object in the Editor and the preloaded asset in a player. Never load settings with `Resources`
- Settings provider in Editor/ folder using UI Toolkit (PropertyField, VisualElement)
- No singletons - settings accessed via GetOrCreate()
- Factory accepts settings instance for DI-friendly architecture

**Unity C# Configuration:**

- Unity projects must include `csc.rsp` file in `Assets/` directory to enable C# 10 features:

    ```text
    -langversion:10
    -nullable:enable
    ```

- This enables nullable reference types and C# 10 language features (pattern matching, global usings, etc.)
- Required for compatibility with the core library that uses modern C# features
- The `csc.rsp` file is in the Unity project, not the package root (Unity compiles the project, not individual packages)

**Godot Settings:**

- Use Resource for project-wide settings (stored at res://addons/)
- Resource path registered in ProjectSettings for runtime access
- [GlobalClass] partial class inheriting from Resource
- No singletons - settings accessed via GetOrCreate()
- ResourceLoader.Load() for runtime (path from ProjectSettings)
- Factory accepts settings instance for DI-friendly architecture
- Optional: Reference same resource via [Export] in nodes for DI

## Database Design

Settled decisions. Ask before changing any of them.

- **Synchronous API.** No `async`: `Upsert`, `Remove`, `Clear` and `Set` write before returning, and `Save()` syncs synchronously.
- **Every change reaches the OS before the call returns.** Each entry is assembled in a reused buffer and written to an unbuffered `FileStream` with one `Write` call, so it survives an app crash or kill. Syncing to storage happens only in `Save()`, `Dispose()` and compaction, because it costs milliseconds. `DiskSync` uses `fcntl(F_FULLFSYNC)` on Apple platforms, on a descriptor it opens by path because IL2CPP's `SafeFileHandle` is not a descriptor, because Mono and IL2CPP implement `Flush(true)` as a plain `fsync` there, which leaves data in the drive cache; elsewhere it uses `Flush(true)`. `DiskSync.FlushDirectory` syncs the folder after a file is created or replaced and after the database folder is created; it is skipped on Windows.
- **One append-only file per document or collection.** Header: `GGDB`, format version, store kind, and for collections the key type (0 in files from before it was recorded). Entries: `[int32 payload length][kind][payload][CRC32 of kind and payload]`. Collection payloads are the key followed by the MessagePack value; document payloads are the value.
- **Unity key.** The Unity package requires GroveGames.SecureStorage. `DatabaseKeyStore` keeps a random 32-byte key under `GroveGames.Database.Key`; when it has to create the key, it passes `TamperCheck(key, trustExistingFiles: true)`, so existing protected files are re-signed instead of rejected, because the Keychain and Keystore do not follow backups to a new device.
- **Tamper check, not encryption.** `DatabaseProtection` is `None` (the null object, no tags) or `TamperCheck(key)`, and each store gets an internal `IEntrySigner` (`NoEntrySigner` or `HmacEntrySigner`), so storage code has no null checks. With `TamperCheck`, the header version is 3 and every entry ends with a 16-byte HMAC-SHA256 tag, after the CRC, over the previous entry's tag (16 zero bytes for the first entry) followed by its kind and payload. The chain means entries cannot be dropped from the middle, reordered or repeated; only cutting entries off the end goes undetected, because it looks like a crash. The tag key is HMAC-SHA256(key, store name + "/chained"), so entries and files cannot be moved between stores; version 2 tags used HMAC-SHA256(key, store name), a separate key so a version 3 entry can't be re-framed as a valid version 2 entry. A valid CRC with a wrong tag throws `DatabaseTamperedException`; a failed CRC is still a torn tail. A version 1 (plain) file with entries opened with a key throws `DatabaseTamperedException`, because the header byte is not signed and anyone could rewrite a protected file as plain; only `trustExistingFiles: true` signs it. A version 2 file (tags without the chain, from older releases) is verified and rewritten as version 3. Opening a protected file without a key throws. Tags use one reused managed HMAC-SHA256 (`HmacSha256`) per store, because Unity's `IncrementalHash` allocates on every call.
- **Recovery on open.** Parsing stops at the first entry that is truncated or fails its checksum, and the file is truncated there. A leftover `.tmp` from an interrupted compaction is deleted.
- **Compaction.** On open, when more than 16 entries are dead and dead entries outnumber live ones, live entries are copied into `.tmp` (byte for byte, with a new chained tag when protected), synced, and swapped in with `File.Replace`; `Save()` syncs the file first, then compacts the same way from memory, so a failing compaction never leaves changes unsynced. The same rewrite runs when a live value's stored version is older than its type's version, re-serializing only those values, so each value is migrated once. All of it goes through `StoreFile.Rewrite`, which never leaves a half-written rewrite behind: if writing fails, later writes still go to the store file, and if the swap fails, the store file is reopened.
- **Versions and migrations belong to Database.** GroveGames.Serialization has no notion of either. A type's version is its number of migrations plus one. `VersionedSerializer<T>` writes it in front of each MessagePack value when it is above 1 (`D4 56 vv`, or `D6 56` and four big-endian bytes above 255), inside the entry payload, so it is covered by the CRC and the tamper tag and cannot be changed apart from its value. An older value is read into a `DataValue`, migrated step by step, written back to MessagePack and read as `T`; a newer value throws `FormatException`. Migrations are kept per type in the static `Migrations` registry, in order from v1 with none missing; a store takes them when it opens and looks nothing up afterwards. `GroveGames.Database.Generator` (a separate generator from the Serialization one, packed into the NuGet package under `analyzers/dotnet/cs`) emits one `{Assembly}MigrationRegistration` per assembly that calls `Migrations.Register<T>` from `RuntimeInitializeOnLoadMethod` in Unity and from a module initializer elsewhere; when a store of a type with nothing registered opens, `Migrations` runs the module initializer of that type's assembly once. `Migrations.Register` and `Migrations.Resolve` are public only for the generated code. What is registered is one factory per migration, in version order; the factory resolves the constructor parameters from the `IServiceProvider` of the database, and a store creates a migration the first time an older value needs it, so migration instances and their services belong to one database and nothing is kept statically. The generator leaves the `ModuleInitializerAttribute` polyfill and `[assembly: AlwaysLinkAssembly]` to the Serialization generator when the assembly has a `[Schema]` or `[Formatter]` type, because that generator emits them then and a second copy would not compile.
- **Keys** are `int`, `long`, `string` or `Guid`, encoded by internal key codecs.
- **Names.** `IDatabase`, `IDocument<T>`, `IDocumentCollection<TKey, T>`, `GetDocument`, `GetDocumentCollection`. The implementation is `FileDatabase`, because a type named `Database` would clash with the `GroveGames.Database` namespace.
- **Not thread-safe.** Each database is used from one thread.

## Agent Skills

- The rules for game code that uses this package are an agent skill. Its source is `skills/grovegames-database/`: `SKILL.md` holds the rules that apply everywhere, `unity.md` and `godot.md` hold only what differs in that engine. An engine file is optional.
- The release writes the skill each engine package ships, the same way it copies the README and the license: `SKILL.md` followed by the engine file, when there is one. Never edit the copies under `Skills~/` or `addons/`; the next release replaces them.
- The NuGet package ships `skills/grovegames-database/SKILL.md` as it is.
