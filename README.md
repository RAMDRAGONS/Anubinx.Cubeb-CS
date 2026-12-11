# Cubeb-CS

C# bindings for [cubeb](https://github.com/mozilla/cubeb), Mozilla's cross-platform audio library, generated with ClangSharp.

| Package | Usage |
|---|---|
| [`Anubinx.Cubeb-CS`](https://www.nuget.org/packages/Anubinx.Cubeb-CS) | `dotnet add package Anubinx.Cubeb-CS` |

## Usage

The bindings mirror the C API in the `Cubeb` namespace, with the functions in the `Libcubeb` class. Functions that take strings also have overloads for managed strings, and `cubeb_get_backend_id` returns one.

- Callbacks are unmanaged function pointers, so they are static methods marked `[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]`. The data callback takes and returns `CLong`, as C `long` is 32 bits on Windows and 64 bits elsewhere.
- cubeb's log callback is variadic, which C# can't implement, so `cubeb_set_log_callback` takes it as an `IntPtr`. Use `cubeb_cs_set_log_callback` instead: the library includes it to format each message and pass it to a callback taking a `byte*` string. Unlike `cubeb_set_log_callback`, it replaces a callback set before.
- On Windows, every thread that calls cubeb must have COM initialized in the multithreaded apartment. Threads created by .NET are, but UI threads usually are not, so call cubeb from a thread of your own.

## Platform support

| `win-x64` | `win-arm64` | `linux-x64` | `linux-arm64` | `osx-x64` | `osx-arm64` |
|---|---|---|---|---|---|
| WASAPI, WinMM | WASAPI, WinMM | PulseAudio, ALSA, JACK, sndio, OSS | PulseAudio, ALSA, JACK, sndio, OSS | AudioUnit | AudioUnit |

The Linux backends load their libraries only when cubeb tries them, so the library starts on systems that lack some of them. It links libstdc++ statically, and is built on Ubuntu 22.04 to load on distributions with older glibc versions.

## How to update cubeb

1. Ensure the submodule is initialised. cubeb's own submodules hold its tests and Rust backends, which aren't needed:
   ```sh
   git submodule update --init External/cubeb
   ```
2. Check out `External/cubeb` at the new upstream commit and commit the submodule.
3. Regenerate the C# bindings:
   ```sh
   docker build -t cubeb-gen .
   docker run --rm -v .:/app -w /app cubeb-gen
   ```
4. Push, then run the "Build Native" (`.github/workflows/build.yml`) workflow on the GitHub mirror. It opens an "Update native binaries" pull request here on the forge.

To build cubeb for this machine, for example to run the tests, run `NAME=linux-x64 External/build.sh` with the runtime identifier of the machine.

## How to release

Push a tag named after the version, such as `2026.1210.0`. The forge mirrors it to GitHub, where the "Deploy" (`.github/workflows/deploy.yml`) workflow packs `Anubinx.Cubeb-CS` at that version and publishes it to nuget.org through Trusted Publishing. Packing fails if any native library is missing.

## License

The bindings are released under [MIT](LICENCE). cubeb and the speex resampler it includes have their own licenses, listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
