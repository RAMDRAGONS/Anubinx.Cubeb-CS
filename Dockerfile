FROM ubuntu:24.04

RUN apt-get update && \
    apt-get install -y dotnet-sdk-10.0 python3 git build-essential

WORKDIR /tmp
COPY .config/dotnet-tools.json .config/dotnet-tools.json
COPY global.json global.json

# Downloads the native libclang and libClangSharp that ClangSharpPInvokeGenerator loads.
RUN printf '%s\n' \
        '<Project Sdk="Microsoft.NET.Sdk">' \
        '  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>' \
        '  <ItemGroup>' \
        '    <PackageReference Include="libclang" Version="22.1.8" />' \
        '    <PackageReference Include="libClangSharp" Version="22.1.8.2" />' \
        '  </ItemGroup>' \
        '</Project>' > clang-runtime.csproj && \
    dotnet tool restore && \
    dotnet restore --ucr clang-runtime.csproj

WORKDIR /
RUN echo '#!/bin/bash' >> entrypoint.sh && \
    echo 'export LD_LIBRARY_PATH="$(echo ~/.nuget/packages/libclang.runtime.*/*/runtimes/*/native):$(echo ~/.nuget/packages/libclangsharp.runtime.*/*/runtimes/*/native):${LD_LIBRARY_PATH:-}"' >> entrypoint.sh && \
    echo 'export CPLUS_INCLUDE_PATH="$(echo /usr/lib/gcc/*/*/include):/usr/include:${CPLUS_INCLUDE_PATH:-}"' >> entrypoint.sh && \
    echo 'python3 Cubeb-CS/generate_bindings.py "$@"' >> entrypoint.sh && \
    chmod +x entrypoint.sh

ENTRYPOINT ["/entrypoint.sh"]
