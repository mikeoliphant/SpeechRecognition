# SpeechRecognition

A drop-in replacement for Microsoft's `System.Speech.Recognition` API, built on [Vosk](https://github.com/alphacep/vosk-api). It uses the same namespaces and types, so existing code only needs its reference switched to this project.

Requires .NET 10. The Vosk package supplies native libraries for Windows x64, Linux x64 and macOS.

## Audio input

Wave files and streams work as in `System.Speech`. For live audio there are two ways:

- **The default microphone (Windows):** reference the `SpeechRecognition.NAudio` project too, and call this once before `SetInputToDefaultAudioDevice()` or creating a `SpeechRecognizer`:

  ```csharp
  NAudioMicrophone.UseAsDefaultAudioDevice();
  ```

- **Your own audio (any platform):** push mono samples into a `SpeechAudioSource`. `Write` never blocks or allocates, so it can be called from an audio callback.

  ```csharp
  SpeechAudioSource source = new(sampleRate);
  engine.SetInputToAudioSource(source);

  // In the audio callback
  source.Write(samples);
  ```

## Models

Download a model from <https://alphacephei.com/vosk/models> (the small models work best with grammars). Models are found in:

- the folder(s) listed in `VOSK_MODEL_PATH`
- a `models` folder next to the application
- `%LOCALAPPDATA%\vosk`
- `~/.cache/vosk`

Or pass a model folder directly: `new SpeechRecognitionEngine(path)`.

## Differences from System.Speech

- `SetInputToDefaultAudioDevice` and `SpeechRecognizer` need a default audio device set up first (see "Audio input").
- `SrgsDocument` is not implemented. SRGS `.grxml` files and streams load, with literal tags only.
- Phrases containing words the model doesn't know can never match, so write numbers as words ("five", not "5").
- `MaxAlternates` defaults to 1, because Vosk only reports per-word confidence for single results.
- `EndSilenceTimeout`, `EndSilenceTimeoutAmbiguous` and `PauseRecognizerOnRecognition` have no effect.
- `AudioSignalProblemOccurred` is never raised.
- `SpeechHypothesized` reports raw partial text, not filtered by grammars.

## Demo

`MicrophoneTest` is a voice-driven menu. Add `--wave file.wav` to use a file instead of the microphone:

```
dotnet run --project MicrophoneTest -- <model-folder>
```

## AI Disclaimer

This repository was created almost entirely using Claude Code. I claim no engineering credit (or responsibility) for any of it.
