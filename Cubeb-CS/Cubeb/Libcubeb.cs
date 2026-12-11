// Copyright (c) Anubinx. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Runtime.InteropServices;

namespace Cubeb
{
    public static unsafe partial class Libcubeb
    {
        /// <summary>
        /// Copies a null-terminated UTF-8 string into a managed string.
        /// </summary>
        /// <param name="ptr">The address of the first character, or <c>null</c>.</param>
        /// <returns>The managed copy, or <c>null</c> if <paramref name="ptr"/> is <c>null</c>.</returns>
        public static string? PtrToStringUTF8(byte* ptr) => Marshal.PtrToStringUTF8((IntPtr)ptr);

        /// <summary>
        /// Returns the name of the backend the context uses.
        /// </summary>
        public static string? cubeb_get_backend_id(cubeb* context) => PtrToStringUTF8(Unsafe_cubeb_get_backend_id(context));

        /// <summary>
        /// Initializes an application context, choosing a backend by name, or the default order for <c>null</c>.
        /// </summary>
        public static int cubeb_init(cubeb** context, string? context_name, string? backend_name)
        {
            IntPtr contextName = Marshal.StringToCoTaskMemUTF8(context_name);
            IntPtr backendName = Marshal.StringToCoTaskMemUTF8(backend_name);

            try
            {
                return cubeb_init(context, (byte*)contextName, (byte*)backendName);
            }
            finally
            {
                Marshal.FreeCoTaskMem(contextName);
                Marshal.FreeCoTaskMem(backendName);
            }
        }

        /// <summary>
        /// Initializes a stream associated with the context.
        /// </summary>
        public static int cubeb_stream_init(cubeb* context, cubeb_stream** stream, string? stream_name,
                                            IntPtr input_device, cubeb_stream_params* input_stream_params,
                                            IntPtr output_device, cubeb_stream_params* output_stream_params,
                                            uint latency_frames,
                                            delegate* unmanaged[Cdecl]<cubeb_stream*, IntPtr, IntPtr, IntPtr, CLong, CLong> data_callback,
                                            delegate* unmanaged[Cdecl]<cubeb_stream*, IntPtr, cubeb_state, void> state_callback,
                                            IntPtr user_ptr)
        {
            IntPtr streamName = Marshal.StringToCoTaskMemUTF8(stream_name);

            try
            {
                return cubeb_stream_init(context, stream, (byte*)streamName,
                                         input_device, input_stream_params,
                                         output_device, output_stream_params,
                                         latency_frames, data_callback, state_callback, user_ptr);
            }
            finally
            {
                Marshal.FreeCoTaskMem(streamName);
            }
        }

        /// <summary>
        /// Changes the name of the stream.
        /// </summary>
        public static int cubeb_stream_set_name(cubeb_stream* stream, string? stream_name)
        {
            IntPtr streamName = Marshal.StringToCoTaskMemUTF8(stream_name);

            try
            {
                return cubeb_stream_set_name(stream, (byte*)streamName);
            }
            finally
            {
                Marshal.FreeCoTaskMem(streamName);
            }
        }
    }

    public unsafe partial struct cubeb_backend_names
    {
        /// <summary>
        /// Copies the backend names into managed strings.
        /// </summary>
        public readonly string[] ToArray()
        {
            string[] result = new string[checked((int)count)];

            for (int i = 0; i < result.Length; i++)
            {
                result[i] = Libcubeb.PtrToStringUTF8(names[i]) ?? string.Empty;
            }

            return result;
        }
    }

    public unsafe partial struct cubeb_device_collection
    {
        /// <summary>
        /// The devices in the collection, valid until <see cref="Libcubeb.cubeb_device_collection_destroy"/>.
        /// </summary>
        public readonly ReadOnlySpan<cubeb_device_info> AsSpan() => new(device, checked((int)count));
    }

    public unsafe partial struct cubeb_device_info
    {
        public readonly string? DeviceId => Libcubeb.PtrToStringUTF8(device_id);

        public readonly string? FriendlyName => Libcubeb.PtrToStringUTF8(friendly_name);

        public readonly string? GroupId => Libcubeb.PtrToStringUTF8(group_id);

        public readonly string? VendorName => Libcubeb.PtrToStringUTF8(vendor_name);
    }
}
