# Rethalyn SDK

Write game engine gameplay code in the language you want. Rethalyn defines one small,
stable **C ABI** ([abi/include/rethalyn.h](abi/include/rethalyn.h)) between an engine (the
*host*) and native *modules*. Any language that can export a C function can be a module.

The first host is **Unity**.

```
 Unity (C#)  ──RthHostApi──▶  module.so / .dll / .dylib
  RethalynBehaviour  ◀──RthModule──   Rust · C · C++ · Zig · Kotlin/Native · ...
                                     Python / WASM via adapter modules (planned)
```

## How it works

1. The host loads a library and calls `rethalyn_module_init(host, &module)`.
2. `host` is a table of engine functions: log, find entity, get or set position and rotation, time.
3. The module fills `module` with its name and its callbacks.
4. Each library loads once. Every GameObject that uses it gets its own instance from
   `create_instance`. The instance then receives `on_start`, `on_update` and `on_destroy`,
   and `on_destroy` frees it. `on_unload` runs when the last user of the library is gone.
5. Every struct starts with `size` and `abi_version`, so the ABI can grow without breaking
   modules that are already built.

## Layout

| Path | What |
|---|---|
| `abi/include/rethalyn.h` | The ABI. This is the source of truth. |
| `unity/com.rethalyn.sdk` | Unity package (UPM). Add a `RethalynBehaviour` to a GameObject and set its module path. |
| `bindings/rust` | `rethalyn` crate: the `Behaviour` trait and the `module!` macro. Panics never cross the ABI. |
| `bindings/cpp` | Header-only `rethalyn.hpp`: subclass `rethalyn::Behaviour`, then `RETHALYN_MODULE(...)`. |
| `bindings/zig` | `rethalyn.zig`: `@cImport`s the header, then `exportModule(T, "name")`. |
| `bindings/kotlin` | Planned (Kotlin/Native cinterop). |
| `examples/*` | One small module in each language. |
| `tools/testhost` | Headless fake engine, so modules can be tested without Unity. |

## Build and test

```sh
make test     # builds the C, C++, Rust and Zig examples; rth-testhost runs each on two objects
```

## Using it in Unity

1. Add `unity/com.rethalyn.sdk` through *Package Manager → Add package from disk*.
2. Put a built module at `Assets/StreamingAssets/Rethalyn/libyourmodule.so` (or `.dll`/`.dylib`).
3. Add **Rethalyn Behaviour** to a GameObject and set *Module Path* to the file name.

Unity loads modules with `dlopen`/`LoadLibrary` rather than `[DllImport]`, so a module can be
unloaded. That makes hot reload possible later.

## Roadmap

- [x] C ABI v1, Unity host, C/C++/Rust/Zig bindings, headless test host
- [x] One module instance per GameObject, shared library loading, CI
- [ ] Verify in the Unity Editor (Mono and IL2CPP)
- [ ] Hot reload in the Editor (watch the file, unload, reload)
- [ ] More host API: components, input, physics raycasts, instantiate/destroy
- [ ] Kotlin/Native binding
- [ ] WASM adapter module (wasmtime): sandboxed modules from any language that targets WASM
- [ ] Python adapter module (embedded CPython)
- [ ] Hosts for other engines (Godot GDExtension, custom engines)
