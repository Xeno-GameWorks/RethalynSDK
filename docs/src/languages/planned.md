# Kotlin, Python and WASM

These are planned and not started yet.

## Kotlin/Native

Kotlin/Native will import `rethalyn.h` through `cinterop` and build a shared library.
A small C shim will export `rethalyn_module_init`, because Kotlin/Native can't pick the
exact symbol name of a top-level function.

## WASM

A **WASM adapter module** will be a normal Rethalyn module, written in Rust on top of
wasmtime, that loads a `.wasm` file and forwards the callbacks to it. Any language that
compiles to WASM then works, in a sandbox.

## Python

A **Python adapter module** will embed CPython the same way: one native module that runs
`.py` scripts and exposes the host API as a Python package.

Adapters keep the engine side simple. Unity only ever sees native modules.
