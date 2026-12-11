#!/bin/bash
# Copyright (c) Anubinx. Licensed under the MIT Licence.
# See the LICENCE file in the repository root for full licence text.

# Builds cubeb as a shared library for one runtime identifier and copies it to native/$NAME.
#   NAME        runtime identifier, such as win-x64, linux-arm64 or osx-arm64
#   FLAGS       extra CMake arguments, such as the generator platform or macOS architecture
#   BUILD_TYPE  CMake build type, Release by default

set -euo pipefail

cd "$(dirname "$0")"

if [[ -z ${NAME:-} ]]; then
    echo "NAME must be set to the runtime identifier to build."
    exit 1
fi

BUILD_TYPE=${BUILD_TYPE:-Release}
read -r -a extra_flags <<< "${FLAGS:-}"

build_dir="$PWD/build/$NAME"
install_dir="$PWD/install/$NAME"
native_dir="$PWD/../native/$NAME"

platform_flags=()

case $NAME in
    win-*)
        library=bin/cubeb.dll
        ;;
    linux-*)
        library=lib/libcubeb.so
        # Linux distributions ship different libstdc++ versions, and an older one can't load a library
        # built against a newer one.
        platform_flags+=(-DCMAKE_SHARED_LINKER_FLAGS="-static-libstdc++ -static-libgcc")
        ;;
    osx-*)
        library=lib/libcubeb.dylib
        ;;
    *)
        echo "Unknown runtime identifier $NAME."
        exit 1
        ;;
esac

rm -rf "$build_dir" "$install_dir"

cubeb_cs_cmake="$PWD/cubeb-cs/cubeb-cs.cmake"

# Git Bash on Windows only converts whole arguments that are paths, not a path inside a -D value.
if command -v cygpath > /dev/null; then
    cubeb_cs_cmake=$(cygpath -m "$cubeb_cs_cmake")
fi

# cubeb-cs.cmake adds the Cubeb-CS additions in cubeb-cs/ to the library.
# LAZY_LOAD_LIBS makes the Linux backends load PulseAudio, ALSA, JACK and sndio when they are
# initialized, so the library starts on systems that lack some of them. The bundled speex resampler
# avoids depending on a system speexdsp.
# macOS ships bash 3.2, where expanding an empty array under set -u fails, hence the ${a[@]+...} form.
cmake -S cubeb -B "$build_dir" ${extra_flags[@]+"${extra_flags[@]}"} ${platform_flags[@]+"${platform_flags[@]}"} \
    -DCMAKE_PROJECT_cubeb_INCLUDE="$cubeb_cs_cmake" \
    -DCMAKE_BUILD_TYPE="$BUILD_TYPE" \
    -DCMAKE_INSTALL_LIBDIR=lib \
    -DBUILD_SHARED_LIBS=ON \
    -DBUILD_TESTS=OFF \
    -DBUILD_TOOLS=OFF \
    -DBUILD_RUST_LIBS=OFF \
    -DUSE_SANITIZERS=OFF \
    -DBUNDLE_SPEEX=ON \
    -DLAZY_LOAD_LIBS=ON \
    -DUSE_STATIC_MSVC_RUNTIME=ON

cmake --build "$build_dir" --config "$BUILD_TYPE" --parallel
cmake --install "$build_dir" --prefix "$install_dir" --config "$BUILD_TYPE"

mkdir -p "$native_dir"
# The installed Linux and macOS names are symlinks to the versioned library.
cp -L "$install_dir/$library" "$native_dir/"

if [[ $NAME == linux-* ]]; then
    unexpected=$(readelf -d "$native_dir/libcubeb.so" | sed -n 's/.*(NEEDED).*\[\(.*\)\]/\1/p' |
        grep -v -E '^(libc|libm|libdl|libpthread|librt)\.so\.[0-9]+$|^ld-linux' || true)

    if [[ -n $unexpected ]]; then
        echo "libcubeb.so links libraries that not every system has:"
        echo "$unexpected"
        exit 1
    fi
fi

echo "Built $native_dir/$(basename "$library")"
