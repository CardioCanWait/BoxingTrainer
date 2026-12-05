using Android.Content.Res;
using Android.Media;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio.Output;

/// <summary>
/// A recording unpacked into 16 bit PCM samples, which <see cref="ContinuousAudioStream"/> can feed to the device without any further preparation.
/// <see cref="Decode"/> unpacks it with the platform's media extractor and codec.
/// </summary>
/// <param name="Samples">Interleaved 16 bit PCM.</param>
/// <param name="SampleRate">Frames per second.</param>
/// <param name="Channels">1 for mono, 2 for stereo.</param>
internal sealed record DecodedSound(byte[] Samples, int SampleRate, int Channels)
{
    private const long CodecTimeoutMicroseconds = 10_000;
    private static readonly TimeSpan LongestDecode = TimeSpan.FromSeconds(5);

    /// <summary>Bytes of one frame: one 16 bit sample for each channel.</summary>
    public int FrameBytes => Channels * 2;

    /// <summary>Unpacks the recording behind <paramref name="source"/>, which stays open and owned by the caller.</summary>
    /// <exception cref="InvalidOperationException">The recording cannot be unpacked.</exception>
    public static DecodedSound Decode(AssetFileDescriptor source)
    {
        using var extractor = new MediaExtractor();
        if (source.Length < 0)
        {
            extractor.SetDataSource(source.FileDescriptor!);
        }
        else
        {
            extractor.SetDataSource(source.FileDescriptor!, source.StartOffset, source.Length);
        }

        var (track, format, mime) = AudioTrackOf(extractor);
        extractor.SelectTrack(track);
        using var codec = MediaCodec.CreateDecoderByType(mime);
        codec.Configure(format, null, null, MediaCodecConfigFlags.None);
        codec.Start();
        try
        {
            return Read(extractor, codec, format);
        }
        finally
        {
            codec.Stop();
            codec.Release();
        }
    }

    private static (int Track, MediaFormat Format, string Mime) AudioTrackOf(MediaExtractor extractor)
    {
        for (var track = 0; track < extractor.TrackCount; track++)
        {
            var format = extractor.GetTrackFormat(track);
            if (format.GetString(MediaFormat.KeyMime) is { } mime && mime.StartsWith("audio/", StringComparison.Ordinal))
            {
                return (track, format, mime);
            }
        }

        throw new InvalidOperationException("The recording holds no audio.");
    }

    private static DecodedSound Read(MediaExtractor extractor, MediaCodec codec, MediaFormat input)
    {
        var sampleRate = input.GetInteger(MediaFormat.KeySampleRate);
        var channels = input.GetInteger(MediaFormat.KeyChannelCount);
        using var samples = new MemoryStream();
        using var info = new MediaCodec.BufferInfo();
        var started = System.Diagnostics.Stopwatch.StartNew();
        var fed = false;
        while (started.Elapsed < LongestDecode)
        {
            if (!fed)
            {
                fed = Feed(extractor, codec);
            }

            var index = codec.DequeueOutputBuffer(info, CodecTimeoutMicroseconds);
            if (index == (int)MediaCodecInfoState.OutputFormatChanged)
            {
                var output = codec.OutputFormat;
                sampleRate = output.GetInteger(MediaFormat.KeySampleRate);
                channels = output.GetInteger(MediaFormat.KeyChannelCount);
            }
            else if (index >= 0)
            {
                Append(samples, codec, index, info);
                if ((info.Flags & MediaCodecBufferFlags.EndOfStream) != 0)
                {
                    return channels is 1 or 2
                        ? new DecodedSound(samples.ToArray(), sampleRate, channels)
                        : throw new InvalidOperationException($"The recording has {channels} channels.");
                }
            }
        }

        throw new InvalidOperationException("The recording took too long to unpack.");
    }

    /// <summary>Hands the codec the next piece of the recording; true once its end has been handed over.</summary>
    private static bool Feed(MediaExtractor extractor, MediaCodec codec)
    {
        var index = codec.DequeueInputBuffer(CodecTimeoutMicroseconds);
        if (index < 0)
        {
            return false;
        }

        using var buffer = codec.GetInputBuffer(index)!;
        var size = extractor.ReadSampleData(buffer, 0);
        if (size < 0)
        {
            codec.QueueInputBuffer(index, 0, 0, 0, MediaCodecBufferFlags.EndOfStream);
            return true;
        }

        codec.QueueInputBuffer(index, 0, size, extractor.SampleTime, MediaCodecBufferFlags.None);
        extractor.Advance();
        return false;
    }

    private static void Append(MemoryStream samples, MediaCodec codec, int index, MediaCodec.BufferInfo info)
    {
        if (info.Size > 0)
        {
            using var buffer = codec.GetOutputBuffer(index)!;
            var piece = new byte[info.Size];
            buffer.Position(info.Offset);
            buffer.Get(piece, 0, piece.Length);
            samples.Write(piece, 0, piece.Length);
        }

        codec.ReleaseOutputBuffer(index, false);
    }
}
