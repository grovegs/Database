using GroveGames.Serialization;

namespace GroveGames.Database.Tests;

[Formatter]
public sealed class FragileValueFormatter : IFormatter<FragileValue>
{
    public static bool FailWrites;

    public void Write<TWriter>(ref TWriter writer, FragileValue? value) where TWriter : struct, IFormatWriter
    {
        if (FailWrites)
        {
            throw new InvalidOperationException("The write failed.");
        }

        writer.WriteInt64(value?.Gold ?? 0);
    }

    public FragileValue? Read<TReader>(ref TReader reader) where TReader : struct, IFormatReader
    {
        return new FragileValue { Gold = reader.ReadInt64() };
    }

    public void Transcode<TReader, TWriter>(ref TReader reader, ref TWriter writer)
        where TReader : struct, IFormatReader
        where TWriter : struct, IFormatWriter
    {
        writer.WriteInt64(reader.ReadInt64());
    }
}
