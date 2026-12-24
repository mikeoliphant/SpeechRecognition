using System.Runtime.InteropServices;
using System.Speech.AudioFormat;
using System.Speech.Recognition;
using NAudio.Wave;

namespace SpeechRecognition.NAudio;

/// <summary>A Windows recording device, recording while the engine recognizes.</summary>
public class NAudioMicrophone : SpeechAudioSource
{
    public const int DefaultDevice = -1;

    private const int MicrophoneSampleRate = 16000;

    private readonly int deviceNumber;
    private WaveInEvent? waveIn;

    /// <param name="deviceNumber">A WinMM device number, or <see cref="DefaultDevice"/>.</param>
    public NAudioMicrophone(int deviceNumber = DefaultDevice)
        : base(MicrophoneSampleRate)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("NAudioMicrophone records through WinMM, which is only on Windows.");
        }

        if (WaveInEvent.DeviceCount == 0)
        {
            throw new InvalidOperationException("No audio input device is available.");
        }

        this.deviceNumber = deviceNumber;
    }

    /// <summary>Makes SetInputToDefaultAudioDevice, and SpeechRecognizer, use the default recording device.</summary>
    public static void UseAsDefaultAudioDevice()
    {
        SpeechRecognitionEngine.DefaultAudioDeviceFactory = () => new NAudioMicrophone();
    }

    protected override void OnStart()
    {
        waveIn = new WaveInEvent
        {
            DeviceNumber = deviceNumber,
            WaveFormat = new WaveFormat(MicrophoneSampleRate, 16, 1),
            BufferMilliseconds = 100,
        };

        waveIn.DataAvailable += (_, args) => Write(MemoryMarshal.Cast<byte, short>(args.Buffer.AsSpan(0, args.BytesRecorded)));

        waveIn.StartRecording();
    }

    protected override void OnStop()
    {
        waveIn?.StopRecording();
        waveIn?.Dispose();
        waveIn = null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            OnStop();
        }

        base.Dispose(disposing);
    }
}
