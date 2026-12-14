using Android.Content;
using Android.Media;
using Android.OS;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio.Output;

/// <summary>
/// One audio stream to the device that keeps running between recordings, so a recording starts within a few hundredths of a second of being asked for
/// instead of the few hundred milliseconds a new player takes. A dedicated thread owns the <see cref="AudioTrack"/>: it writes the recording handed to
/// <see cref="Start"/>, otherwise just enough silence to keep the stream going, and completes the recording once the device has taken its last frame.
/// A new recording, a different format or <see cref="Stop"/> take effect at once. After a few quiet seconds the stream and the partial wake lock that
/// keeps the CPU running through a locked screen are released; the next recording opens them again.
/// </summary>
internal sealed class ContinuousAudioStream
{
    // Longer than the longest silence a workout leaves between two recordings it times itself.
    private static readonly TimeSpan IdleBeforeClosing = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Stalled = TimeSpan.FromSeconds(2);
    private const int PieceMilliseconds = 20;
    // Silence kept queued ahead of the device: the delay a new recording starts with.
    private const int QueuedSilenceMilliseconds = 40;
    private const int BufferPerMinimum = 2;

    private readonly AudioAttributes _attributes;
    private readonly PowerManager.WakeLock _wakeLock;
    private readonly object _gate = new();
    private Request? _pending;
    private Request? _current;
    private bool _running;

    private AudioTrack? _track;
    private (int SampleRate, int Channels) _format;
    private float _speed;
    private long _written;
    private int _bufferFrames;
    private byte[] _silence = [];
    private long _lastHead;
    private readonly System.Diagnostics.Stopwatch _sinceMoved = new();

    public ContinuousAudioStream(Context context, AudioAttributes attributes)
    {
        _attributes = attributes;
        var power = (PowerManager)context.GetSystemService(Context.PowerService)!;
        _wakeLock = power.NewWakeLock(WakeLockFlags.Partial, "ccw:coach-voice")!;
        _wakeLock.SetReferenceCounted(false);
    }

    /// <summary>
    /// Plays <paramref name="sound"/> at <paramref name="speed"/> with unchanged pitch, cutting off whatever still plays. <paramref name="completion"/>
    /// succeeds when the device has taken the whole recording or it was stopped, and fails when the stream cannot play it.
    /// </summary>
    public void Start(DecodedSound sound, double speed, TaskCompletionSource completion)
    {
        lock (_gate)
        {
            _pending?.Completion.TrySetResult();
            _pending = new Request(sound, (float)speed, completion);
            if (!_running)
            {
                _running = true;
                new Thread(Run) { IsBackground = true, Name = "CoachVoice", Priority = System.Threading.ThreadPriority.Highest }.Start();
            }

            Monitor.PulseAll(_gate);
        }
    }

    /// <summary>Cuts off the recording belonging to <paramref name="completion"/> if it still waits or plays.</summary>
    public void Stop(TaskCompletionSource completion)
    {
        lock (_gate)
        {
            if (_pending?.Completion == completion)
            {
                _pending = null;
            }

            if (_current?.Completion == completion)
            {
                _current.Stopped = true;
            }
        }

        completion.TrySetResult();
    }

    private void Run()
    {
        var quietSince = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            Request? request;
            var cutOff = false;
            lock (_gate)
            {
                if (_current is { Stopped: true })
                {
                    _current = null;
                    cutOff = true;
                }

                if (_pending is not null)
                {
                    cutOff |= _current is not null;
                    _current?.Completion.TrySetResult();
                    _current = _pending;
                    _pending = null;
                }

                request = _current;
                if (request is not null)
                {
                    quietSince.Restart();
                }
                else if (quietSince.Elapsed >= IdleBeforeClosing)
                {
                    Close();
                    _running = false;
                    return;
                }
            }

            try
            {
                // Releasing the track is what silences the frames already queued in it.
                if (cutOff)
                {
                    Close();
                }

                if (request is null && _track is null)
                {
                    lock (_gate)
                    {
                        if (_pending is null)
                        {
                            Monitor.Wait(_gate, TimeSpan.FromMilliseconds(PieceMilliseconds));
                        }
                    }

                    continue;
                }

                var track = request is null ? _track! : Open(request.Sound);
                var head = MovingHead(track);

                if (request is not null && request.EndFrame is { } end && head >= end)
                {
                    lock (_gate)
                    {
                        _current = null;
                    }

                    request.Completion.TrySetResult();
                    continue;
                }

                if (request is not null && request.EndFrame is null)
                {
                    WriteRecording(track, request);
                }
                else
                {
                    KeepRunning(track, head);
                }
            }
            catch (Exception ex) when (ex is Java.Lang.Exception or InvalidOperationException or ArgumentException)
            {
                global::Android.Util.Log.Warn(nameof(ContinuousAudioStream), $"Audio stream failed: {ex.Message}");
                lock (_gate)
                {
                    _current = null;
                }

                request?.Completion.TrySetException(new InvalidOperationException("The recording could not be played.", ex));
                Close();
            }
        }
    }

    /// <summary>The frames the device has taken from the stream; fails when that number has stood still for too long.</summary>
    private long MovingHead(AudioTrack track)
    {
        long head = unchecked((uint)track.PlaybackHeadPosition);
        if (head != _lastHead)
        {
            _lastHead = head;
            _sinceMoved.Restart();
        }
        else if (_sinceMoved.Elapsed > Stalled)
        {
            throw new InvalidOperationException("The audio stream stopped moving.");
        }

        return head;
    }

    private void WriteRecording(AudioTrack track, Request request)
    {
        if (_speed != request.Speed)
        {
            using var parameters = new PlaybackParams();
            parameters.SetSpeed(request.Speed);
            parameters.SetPitch(1);
            track.PlaybackParams = parameters;
            _speed = request.Speed;
        }

        var sound = request.Sound;
        var piece = Math.Min(sound.SampleRate * PieceMilliseconds / 1000 * sound.FrameBytes, sound.Samples.Length - request.Offset);
        if (piece > 0)
        {
            request.Offset += Write(track, sound.Samples, request.Offset, piece);
        }

        if (request.Offset >= sound.Samples.Length)
        {
            request.EndFrame = _written;
        }
    }

    /// <summary>Tops the queue up with silence. A stream only starts moving once its buffer has been filled, so until then all of it is filled.</summary>
    private void KeepRunning(AudioTrack track, long head)
    {
        var wanted = head == 0 ? _bufferFrames : (long)(_format.SampleRate * QueuedSilenceMilliseconds / 1000 * Math.Max(1, _speed));
        if (_written - head < wanted)
        {
            Write(track, _silence, 0, _silence.Length);
        }
        else
        {
            Thread.Sleep(PieceMilliseconds / 4);
        }
    }

    private int Write(AudioTrack track, byte[] samples, int offset, int count)
    {
        var written = track.Write(samples, offset, count);
        if (written < 0)
        {
            throw new InvalidOperationException($"Writing to the audio stream failed ({written}).");
        }

        _written += written / (_format.Channels * 2);
        return written;
    }

    private AudioTrack Open(DecodedSound sound)
    {
        if (_track is not null && _format == (sound.SampleRate, sound.Channels))
        {
            return _track;
        }

        Close();
        var channels = sound.Channels == 1 ? ChannelOut.Mono : ChannelOut.Stereo;
        var minimum = AudioTrack.GetMinBufferSize(sound.SampleRate, channels, global::Android.Media.Encoding.Pcm16bit);
        if (minimum <= 0)
        {
            throw new InvalidOperationException($"The device does not play {sound.SampleRate} Hz audio.");
        }

        using var formatBuilder = new AudioFormat.Builder();
        var format = formatBuilder.SetEncoding(global::Android.Media.Encoding.Pcm16bit)!.SetSampleRate(sound.SampleRate)!.SetChannelMask(channels)!.Build()!;
        using var builder = new AudioTrack.Builder();
        // Twice the minimum leaves room for playing faster than recorded.
        var track = builder.SetAudioAttributes(_attributes)
            .SetAudioFormat(format)
            .SetBufferSizeInBytes(minimum * BufferPerMinimum)
            .SetTransferMode(AudioTrackMode.Stream)
            .Build();
        _track = track;
        _format = (sound.SampleRate, sound.Channels);
        _speed = 1;
        _written = 0;
        _bufferFrames = track.BufferSizeInFrames;
        _lastHead = -1;
        _silence = new byte[sound.SampleRate * PieceMilliseconds / 1000 * sound.FrameBytes];
        _wakeLock.Acquire();
        track.Play();
        return track;
    }

    private void Close()
    {
        if (_track is { } track)
        {
            _track = null;
            track.Pause();
            track.Flush();
            track.Release();
            track.Dispose();
        }

        if (_wakeLock.IsHeld)
        {
            _wakeLock.Release();
        }
    }

    private sealed class Request(DecodedSound sound, float speed, TaskCompletionSource completion)
    {
        public DecodedSound Sound { get; } = sound;

        public float Speed { get; } = speed;

        public TaskCompletionSource Completion { get; } = completion;

        public bool Stopped { get; set; }

        public int Offset { get; set; }

        /// <summary>The frame of the stream the recording ends at, once all of it has been written.</summary>
        public long? EndFrame { get; set; }
    }
}
