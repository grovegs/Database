namespace GroveGames.Database.Generator.Models;

internal sealed record TargetModel(string AssemblyName, bool HasUnityEngine, bool HasUnityEditor, bool HasModuleInitializer, bool NeedsAlwaysLinkAssembly, bool HasPreserve);
