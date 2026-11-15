namespace Ccw.Sports.BoxingTrainer.Maui.iOS.Features.Audio;

/// <summary>Builds one second of silent 8 kHz mono 16-bit PCM as a WAV file in memory, used as the background keep-alive loop so no sound asset is shipped.</summary>
internal static class SilentWav
{
    private const int SampleRate = 8000;
    private const int DataBytes = SampleRate * 2;

    public static byte[] Create()
    {
        using var stream = new MemoryStream(44 + DataBytes);
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF"u8);
        writer.Write(36 + DataBytes);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(SampleRate);
        writer.Write(SampleRate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(DataBytes);
        writer.Write(new byte[DataBytes]);
        writer.Flush();
        return stream.ToArray();
    }
}
