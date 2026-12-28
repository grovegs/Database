using GroveGames.Serialization;

namespace GroveGames.Database.Tests;

public sealed class DocumentAudioRenameVolume : IMigration<DocumentAudio>
{
    public static int Applied;

    public int FromVersion => 1;

    public void Apply(DataValue root)
    {
        Applied++;
        root.AsObject.Rename("volume", "master");
    }
}
