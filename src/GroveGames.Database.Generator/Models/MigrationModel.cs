namespace GroveGames.Database.Generator.Models;

internal sealed record MigrationModel(string FullName, string Name, string TargetFullName, string TargetName, int? FromVersion, bool CanBeCreated, EquatableArray<string> Services, bool IsTargetInAssembly, LocationInfo? Location);
