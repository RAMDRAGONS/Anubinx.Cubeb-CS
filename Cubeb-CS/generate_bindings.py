# Copyright (c) Anubinx. Licensed under the MIT Licence.
# See the LICENCE file in the repository root for full licence text.

"""
Generates C# bindings for cubeb using ClangSharp.

Prerequisites:
- run `dotnet tool restore` (to install ClangSharpPInvokeGenerator)

This script should be run manually, usually through the Dockerfile in the repository root.
"""

import pathlib
import re
import subprocess
import sys

repository_root = pathlib.Path(__file__).resolve().parents[1]
csproj_root = repository_root / "Cubeb-CS"

cubeb_include = repository_root / "External" / "cubeb" / "include"
cubeb_cs_include = repository_root / "External" / "cubeb-cs"
output_directory = csproj_root / "Cubeb" / "ClangSharp"


def get_command(file_directory, input_header, output_file, license_header):
    return [
        "dotnet", "tool", "run", "ClangSharpPInvokeGenerator",
        "--header-file", license_header,

        "--config",
        "codegen=latest",
        "types=unix",

        "--generate",
        "macro-bindings",
        "funcs-with-body=false",

        # Builtin headers come from the system compiler's include path instead.
        "--no-resource-directory-detection",

        "--file-directory", file_directory,
        "--file", input_header,
        "--include-directory", cubeb_include,
        "--include-directory", cubeb_cs_include,
        # Stands in for the cubeb_export.h that cubeb's CMake build generates.
        "--include-directory", csproj_root / "include",
        "--namespace", "Cubeb",
        "--library-path", "cubeb",
        "--method-class-name", "Libcubeb",
        "--output", output_file,

        "--remap",
        "void*=IntPtr",
        "char=byte",
        # long is 32 bits on Windows and 64 bits elsewhere, which only CLong models.
        "long=CLong",
        "unsigned long=CULong",
        # The log callback is variadic, which C# function pointers cannot express.
        "cubeb_log_callback=IntPtr",
        "cubeb_devid=IntPtr",
        # Frees the name for the overload in Libcubeb.cs that returns a managed string.
        "cubeb_get_backend_id=Unsafe_cubeb_get_backend_id",

        "--with-type",
        "*=int",

        "--define-macro",
        "CUBEB_EXPORT=",
    ]


# cubeb_cs.h declares the additions that External/cubeb-cs builds into the library.
headers = [
    (cubeb_include, "cubeb/cubeb.h", output_directory / "cubeb.g.cs", csproj_root / "cubeb-license-header.txt"),
    (cubeb_cs_include, "cubeb_cs.h", output_directory / "cubeb_cs.g.cs", csproj_root / "cubeb-cs-license-header.txt"),
]


layout_constant_regex = re.compile(r"^(\s*public const )int( CUBEB_LAYOUT_\w+ = )(.*);$", re.MULTILINE)
channel_regex = re.compile(r"\b(CHANNEL_\w+)")


def fix_layout_constants(text):
    """
    The CUBEB_LAYOUT_ values come from an anonymous enum built out of cubeb_channel members, which
    ClangSharp emits as int constants without the casts C# needs. They are stored in the uint layout
    field of cubeb_stream_params, so they become uint.
    """

    def replace(match):
        value = channel_regex.sub(r"(uint)\1", match.group(3))
        return f"{match.group(1)}uint{match.group(2)}{value};"

    return layout_constant_regex.sub(replace, text)


def main():
    for file_directory, input_header, output_file, license_header in headers:
        result = subprocess.run(get_command(file_directory, input_header, output_file, license_header))
        if result.returncode != 0:
            sys.exit(result.returncode)

        text = fix_layout_constants(output_file.read_text(encoding="utf-8"))
        output_file.write_text(text, encoding="utf-8")

        # Every exported function must make it into the bindings.
        header = (file_directory / input_header).read_text(encoding="utf-8")
        exported = re.findall(r"CUBEB_EXPORT\s+[\w\s\*]+?\b(cubeb_\w+)\s*\(", header)
        missing = [name for name in exported if f"{name}(" not in text]

        if missing:
            print("Functions missing from the generated bindings:", *missing)
            sys.exit(1)


if __name__ == "__main__":
    main()
