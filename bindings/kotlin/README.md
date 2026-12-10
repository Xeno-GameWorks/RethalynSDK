# Kotlin binding (planned)

Kotlin/Native will import `abi/include/rethalyn.h` through `cinterop` (`rethalyn.def`) and
build a shared library with `binaries { sharedLib { ... } }`. A small exported C shim
provides `rethalyn_module_init`, since Kotlin/Native cannot choose the exact symbol name
of a top-level function itself.

Status: not started. Next after the Rust/C++/Zig bindings are verified in Unity.
