using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace GroveGames.Database.Generator.Models;

internal sealed record LocationInfo
{
    private readonly string _filePath;
    private readonly TextSpan _span;
    private readonly LinePositionSpan _lineSpan;

    public string FilePath => _filePath;
    public TextSpan Span => _span;
    public LinePositionSpan LineSpan => _lineSpan;

    public LocationInfo(string filePath, TextSpan span, LinePositionSpan lineSpan)
    {
        _filePath = filePath;
        _span = span;
        _lineSpan = lineSpan;
    }

    public static LocationInfo? From(Location? location)
    {
        if (location == null || location.SourceTree == null)
        {
            return null;
        }

        return new LocationInfo(location.SourceTree.FilePath, location.SourceSpan, location.GetLineSpan().Span);
    }

    public Location ToLocation()
    {
        return Location.Create(FilePath, Span, LineSpan);
    }
}
