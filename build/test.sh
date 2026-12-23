#!/usr/bin/env bash
# test.sh — the suites of the shop: the kernel (Commerce.Domain) under .NET and as WebAssembly GC with the same results, and the storefront (a TEA application on the gui) under .NET.
#
#   bash build/test.sh            both
#   bash build/test.sh dotnet     only the .NET run
#   bash build/test.sh wasm       only the WasmGC run of the kernel (needs a compiler, wasm-tools and a checkout of fsharp-wasm for the runner)
HERE="$(cd "$(dirname "$0")" && pwd)"
export FW_ROOT="$HERE/.."
MODE="${1:-both}"
bash "$HERE/../lib/fsharp-wasm-core/tools/fw/test.sh" tests/Commerce.Tests tests/Commerce.WasmTests "$MODE" || exit 1
[ "$MODE" = wasm ] || bash "$HERE/../lib/fsharp-wasm-core/tools/fw/test.sh" tests/Storefront.Tests - dotnet
