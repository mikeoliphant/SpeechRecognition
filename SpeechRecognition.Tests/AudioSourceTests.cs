using System.Buffers.Binary;
using System.Speech.AudioFormat;
using System.Speech.Internal;
using System.Speech.Recognition;
using Xunit;

namespace SpeechRecognition.Tests;

public class AudioSourceTests
{
    private const int SampleRate = 16000;

    [Fact]
    public void WrittenAudioIsReadBackInOrderAcrossTheBufferEnd()
    {
        using SpeechAudioSource source = new(SampleRate);
        using SourceAudioInput input = new(source, ownsSource: false);
        input.Start();

        // More than the source's buffer holds in total, in blocks that don't divide it evenly.
        short[] block = new short[1777];
        short nextWritten = 0;
        short nextRead = 0;

        for (int pass = 0; pass < 200; pass++)
        {
            for (int i = 0; i < block.Length; i++)
            {
                block[i] = nextWritten++;
            }

            source.Write(block);

            int count;
            while ((count = input.Read()) > 0)
            {
                for (int offset = 0; offset < count; offset += 2)
                {
                    Assert.Equal(nextRead++, BinaryPrimitives.ReadInt16LittleEndian(input.Buffer.AsSpan(offset)));
                }
            }

            Assert.Equal(AudioInput.NoData, count);
        }

        Assert.True((ushort)(nextWritten - nextRead) < SampleRate / 10);
    }

    [Fact]
    public void FloatsAreScaledAndClamped()
    {
        using SpeechAudioSource source = new(SampleRate);
        source.Start();

        source.Write([0.0f, 1.0f, -1.0f, 2.0f, -2.0f]);

        short[] samples = new short[5];

        Assert.Equal(5, source.Read(samples));
        Assert.Equal<short>([0, 32767, -32767, 32767, -32767], samples);
    }

    [Fact]
    public void AudioIsIgnoredUnlessListening()
    {
        using SpeechAudioSource source = new(SampleRate);

        source.Write(new float[100]);
        Assert.Equal(0, source.Available);

        source.Start();
        source.Write(new float[100]);
        Assert.Equal(100, source.Available);

        source.Stop();
        source.Write(new float[100]);
        Assert.Equal(100, source.Available);

        // Starting again drops what the last run left.
        source.Start();
        Assert.Equal(0, source.Available);
    }

    [Fact]
    public void AudioThatDoesNotFitIsDropped()
    {
        using SpeechAudioSource source = new(SampleRate);
        source.Start();

        for (int second = 0; second < 10; second++)
        {
            source.Write(new float[SampleRate]);
        }

        Assert.InRange(source.Available, SampleRate, 9 * SampleRate);
    }

    [Fact]
    public void GrammarKeepsApostrophes()
    {
        // Vosk doesn't decode \u escapes, and would drop the word.
        Assert.Equal("[\"play don't cry\"]", SpeechRecognitionEngine.ToVoskJson(["play don't cry"]));
    }
}
