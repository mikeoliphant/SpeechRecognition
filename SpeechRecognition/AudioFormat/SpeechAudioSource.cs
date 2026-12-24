namespace System.Speech.AudioFormat;

/// <summary>
/// Live mono audio, pushed in as it arrives: from an audio callback, or from a capture device by a derived class.
/// Pass it to SpeechRecognitionEngine.SetInputToAudioSource. Not part of System.Speech.
/// </summary>
/// <remarks>
/// Write never blocks or allocates, so it can be called from a real-time audio thread. One thread writes at a time, and
/// one engine reads. Audio written while the engine isn't recognizing is ignored.
/// </remarks>
public class SpeechAudioSource : IDisposable
{
    private const int BufferSeconds = 5;

    private readonly short[] buffer;

    // Total samples written and read; the position in the buffer is the remainder.
    private long written;
    private long read;
    private volatile bool isListening;

    public SpeechAudioSource(int sampleRate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);

        SampleRate = sampleRate;
        buffer = new short[sampleRate * BufferSeconds];
    }

    public int SampleRate { get; }

    /// <summary>Whether an engine is recognizing from this source, so that written audio is used.</summary>
    public bool IsListening => isListening;

    /// <summary>Adds samples from -1 to 1. Samples that don't fit, because recognition has fallen behind, are dropped.</summary>
    public void Write(ReadOnlySpan<float> samples)
    {
        if (!isListening)
        {
            return;
        }

        long start = written;
        int count = GetWritableCount(samples.Length);

        for (int i = 0; i < count; i++)
        {
            buffer[(start + i) % buffer.Length] = (short)(Math.Clamp(samples[i], -1.0f, 1.0f) * short.MaxValue);
        }

        Volatile.Write(ref written, start + count);
    }

    /// <summary>Adds 16-bit samples. Samples that don't fit, because recognition has fallen behind, are dropped.</summary>
    public void Write(ReadOnlySpan<short> samples)
    {
        if (!isListening)
        {
            return;
        }

        long start = written;
        int count = GetWritableCount(samples.Length);

        for (int i = 0; i < count; i++)
        {
            buffer[(start + i) % buffer.Length] = samples[i];
        }

        Volatile.Write(ref written, start + count);
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Called when recognition starts: a capture device starts recording here.</summary>
    protected virtual void OnStart()
    {
    }

    /// <summary>Called when recognition stops.</summary>
    protected virtual void OnStop()
    {
    }

    protected virtual void Dispose(bool disposing)
    {
    }

    internal void Start()
    {
        // Anything left over is from an earlier run.
        Volatile.Write(ref read, Volatile.Read(ref written));
        isListening = true;

        try
        {
            OnStart();
        }
        catch
        {
            isListening = false;

            throw;
        }
    }

    internal void Stop()
    {
        isListening = false;

        OnStop();
    }

    internal int Available => (int)(Volatile.Read(ref written) - read);

    internal int Read(Span<short> destination)
    {
        int count = Math.Min(Available, destination.Length);

        for (int i = 0; i < count; i++)
        {
            destination[i] = buffer[(read + i) % buffer.Length];
        }

        Volatile.Write(ref read, read + count);

        return count;
    }

    private int GetWritableCount(int count)
    {
        int free = buffer.Length - (int)(written - Volatile.Read(ref read));

        return Math.Min(count, free);
    }
}
