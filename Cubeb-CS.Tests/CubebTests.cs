// Copyright (c) Anubinx. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using NUnit.Framework;
using static Cubeb.Libcubeb;

namespace Cubeb.Tests
{
    [TestFixture]
    public unsafe class CubebTests
    {
        private const uint Channels = 2;

        private static long _framesRequested;
        private static long _largestRequest;
        private static int _drained;
        private static int _logMessages;
        private static int _emptyLogMessages;

        [Test]
        public void BackendNamesIncludeThePlatformBackend()
        {
            string[] names = cubeb_get_backend_names().ToArray();

            string expected = OperatingSystem.IsWindows() ? "wasapi" : OperatingSystem.IsMacOS() ? "audiounit" : "pulse";

            Assert.That(names, Does.Contain(expected));
        }

        [Test]
        public void ContextReportsItsBackendAndDevices()
        {
            cubeb* context = InitContext();

            try
            {
                string? backend = cubeb_get_backend_id(context);

                Assert.That(cubeb_get_backend_names().ToArray(), Does.Contain(backend));

                cubeb_device_collection collection;

                if (cubeb_enumerate_devices(context, cubeb_device_type.CUBEB_DEVICE_TYPE_OUTPUT, &collection) == CUBEB_OK)
                {
                    foreach (ref readonly cubeb_device_info device in collection.AsSpan())
                    {
                        Assert.That(device.type, Is.EqualTo(cubeb_device_type.CUBEB_DEVICE_TYPE_OUTPUT));
                        Assert.That(device.DeviceId, Is.Not.Null);
                    }

                    Assert.That(cubeb_device_collection_destroy(context, &collection), Is.EqualTo(CUBEB_OK));
                }
            }
            finally
            {
                cubeb_destroy(context);
            }
        }

        [Test]
        public void OutputStreamPullsFramesThroughTheDataCallback()
        {
            cubeb* context = InitContext();
            cubeb_stream* stream = null;

            try
            {
                uint rate;

                if (cubeb_get_preferred_sample_rate(context, &rate) != CUBEB_OK)
                {
                    rate = 48000;
                }

                cubeb_stream_params parameters = new()
                {
                    format = cubeb_sample_format.CUBEB_SAMPLE_FLOAT32NE,
                    rate = rate,
                    channels = Channels,
                    layout = CUBEB_LAYOUT_STEREO,
                    prefs = cubeb_stream_prefs.CUBEB_STREAM_PREF_NONE,
                };

                uint latency;

                if (cubeb_get_min_latency(context, &parameters, &latency) != CUBEB_OK)
                {
                    latency = rate / 100;
                }

                _framesRequested = 0;
                _largestRequest = 0;
                _drained = 0;

                int result = cubeb_stream_init(context, &stream, "Cubeb-CS test", IntPtr.Zero, null, IntPtr.Zero, &parameters,
                                               latency, &DataCallback, &StateCallback, IntPtr.Zero);

                if (result != CUBEB_OK)
                {
                    Assert.Ignore($"No output device could be opened ({result}).");
                }

                Assert.That(cubeb_stream_set_name(stream, "Cubeb-CS test stream"), Is.AnyOf(CUBEB_OK, CUBEB_ERROR_NOT_SUPPORTED));
                Assert.That(cubeb_stream_start(stream), Is.EqualTo(CUBEB_OK));

                uint sampleRate = rate;

                SpinWait.SpinUntil(() => Interlocked.Read(ref _framesRequested) >= sampleRate / 10, TimeSpan.FromSeconds(5));

                Assert.That(cubeb_stream_stop(stream), Is.EqualTo(CUBEB_OK));

                Assert.Multiple(() =>
                {
                    Assert.That(Interlocked.Read(ref _framesRequested), Is.GreaterThanOrEqualTo(sampleRate / 10));
                    // A frame count read with the wrong width for C long would not fit in a second of audio.
                    Assert.That(Interlocked.Read(ref _largestRequest), Is.InRange(1, sampleRate));
                    Assert.That(_drained, Is.Zero);
                });
            }
            finally
            {
                if (stream != null)
                {
                    cubeb_stream_destroy(stream);
                }

                cubeb_destroy(context);
            }
        }

        [Test]
        public void LogCallbackReceivesFormattedMessages()
        {
            _logMessages = 0;
            _emptyLogMessages = 0;

            Assert.That(cubeb_cs_set_log_callback(cubeb_log_level.CUBEB_LOG_NORMAL, &LogCallback), Is.EqualTo(CUBEB_OK));
            // A second callback replaces the first, where cubeb_set_log_callback refuses to.
            Assert.That(cubeb_cs_set_log_callback(cubeb_log_level.CUBEB_LOG_VERBOSE, &LogCallback), Is.EqualTo(CUBEB_OK));

            try
            {
                // Backends log the lifetime of their streams.
                cubeb* context = InitContext();
                cubeb_stream* stream = null;

                cubeb_stream_params parameters = new()
                {
                    format = cubeb_sample_format.CUBEB_SAMPLE_FLOAT32NE,
                    rate = 48000,
                    channels = Channels,
                    layout = CUBEB_LAYOUT_STEREO,
                    prefs = cubeb_stream_prefs.CUBEB_STREAM_PREF_NONE,
                };

                int result = cubeb_stream_init(context, &stream, "Cubeb-CS log test", IntPtr.Zero, null, IntPtr.Zero, &parameters,
                                               parameters.rate / 10, &DataCallback, &StateCallback, IntPtr.Zero);

                if (result == CUBEB_OK)
                {
                    cubeb_stream_destroy(stream);
                }

                cubeb_destroy(context);

                if (result != CUBEB_OK)
                {
                    Assert.Ignore($"No output device could be opened ({result}).");
                }

                SpinWait.SpinUntil(() => Volatile.Read(ref _logMessages) > 0, TimeSpan.FromSeconds(5));

                Assert.Multiple(() =>
                {
                    Assert.That(Volatile.Read(ref _logMessages), Is.GreaterThan(0));
                    Assert.That(Volatile.Read(ref _emptyLogMessages), Is.Zero);
                });
            }
            finally
            {
                Assert.That(cubeb_cs_set_log_callback(cubeb_log_level.CUBEB_LOG_DISABLED, null), Is.EqualTo(CUBEB_OK));
            }
        }

        private static cubeb* InitContext()
        {
            cubeb* context;

            int result = cubeb_init(&context, "Cubeb-CS tests", null);

            if (result != CUBEB_OK)
            {
                Assert.Ignore($"No audio backend could be initialized ({result}).");
            }

            return context;
        }

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static CLong DataCallback(cubeb_stream* stream, IntPtr userPtr, IntPtr inputBuffer, IntPtr outputBuffer, CLong frameCount)
        {
            long frames = frameCount.Value;

            new Span<float>((void*)outputBuffer, checked((int)(frames * Channels))).Clear();

            Interlocked.Add(ref _framesRequested, frames);

            long largest;

            do
            {
                largest = Interlocked.Read(ref _largestRequest);
            }
            while (frames > largest && Interlocked.CompareExchange(ref _largestRequest, frames, largest) != largest);

            return frameCount;
        }

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void LogCallback(byte* message)
        {
            Interlocked.Increment(ref string.IsNullOrEmpty(PtrToStringUTF8(message)) ? ref _emptyLogMessages : ref _logMessages);
        }

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void StateCallback(cubeb_stream* stream, IntPtr userPtr, cubeb_state state)
        {
            if (state == cubeb_state.CUBEB_STATE_DRAINED)
            {
                Interlocked.Exchange(ref _drained, 1);
            }
        }
    }
}
