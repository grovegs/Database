namespace GroveGames.Database.Generator.Models;

internal sealed record MigrationModel
{
    private readonly string _fullName;
    private readonly string _name;
    private readonly string _targetFullName;
    private readonly string _targetName;
    private readonly int? _fromVersion;
    private readonly bool _canBeCreated;
    private readonly bool _isTargetInAssembly;
    private readonly LocationInfo? _location;

    public string FullName => _fullName;
    public string Name => _name;
    public string TargetFullName => _targetFullName;
    public string TargetName => _targetName;
    public int? FromVersion => _fromVersion;
    public bool CanBeCreated => _canBeCreated;
    public bool IsTargetInAssembly => _isTargetInAssembly;
    public LocationInfo? Location => _location;

    public MigrationModel(string fullName, string name, string targetFullName, string targetName, int? fromVersion, bool canBeCreated, bool isTargetInAssembly, LocationInfo? location)
    {
        _fullName = fullName;
        _name = name;
        _targetFullName = targetFullName;
        _targetName = targetName;
        _fromVersion = fromVersion;
        _canBeCreated = canBeCreated;
        _isTargetInAssembly = isTargetInAssembly;
        _location = location;
    }
}
