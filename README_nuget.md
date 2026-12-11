C# bindings for [cubeb](https://github.com/mozilla/cubeb), Mozilla's cross-platform audio library, generated with ClangSharp.

| Package | Usage |
|---|---|
| [`Anubinx.Cubeb-CS`](https://www.nuget.org/packages/Anubinx.Cubeb-CS) | `dotnet add package Anubinx.Cubeb-CS` |

The package includes cubeb built for `win-x64`, `win-arm64`, `linux-x64`, `linux-arm64`, `osx-x64` and `osx-arm64`. On Linux, cubeb loads PulseAudio, ALSA, JACK and sndio only when it uses them, so it starts on systems that lack some of them.

On Windows, every thread that calls cubeb must have COM initialized in the multithreaded apartment. Threads created by .NET are, but UI threads usually are not.
