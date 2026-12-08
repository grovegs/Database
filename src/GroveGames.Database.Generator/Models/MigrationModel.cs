namespace GroveGames.Database.Generator.Models;

internal sealed record MigrationModel(string FullName, string Name, string TargetFullName, string TargetName, int? FromVersion, bool CanBeCreated, bool IsTargetInAssembly, LocationInfo? Location);
