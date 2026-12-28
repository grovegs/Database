namespace GroveGames.Database.Generator.Models;

internal sealed record TargetModel
{
    private readonly string _assemblyName;
    private readonly bool _hasUnityEngine;
    private readonly bool _hasUnityEditor;
    private readonly bool _hasModuleInitializer;
    private readonly bool _needsAlwaysLinkAssembly;
    private readonly bool _hasPreserve;

    public string AssemblyName => _assemblyName;
    public bool HasUnityEngine => _hasUnityEngine;
    public bool HasUnityEditor => _hasUnityEditor;
    public bool HasModuleInitializer => _hasModuleInitializer;
    public bool NeedsAlwaysLinkAssembly => _needsAlwaysLinkAssembly;
    public bool HasPreserve => _hasPreserve;

    public TargetModel(string assemblyName, bool hasUnityEngine, bool hasUnityEditor, bool hasModuleInitializer, bool needsAlwaysLinkAssembly, bool hasPreserve)
    {
        _assemblyName = assemblyName;
        _hasUnityEngine = hasUnityEngine;
        _hasUnityEditor = hasUnityEditor;
        _hasModuleInitializer = hasModuleInitializer;
        _needsAlwaysLinkAssembly = needsAlwaysLinkAssembly;
        _hasPreserve = hasPreserve;
    }
}
