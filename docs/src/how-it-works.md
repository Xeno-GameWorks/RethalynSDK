# How it works

```text
 Unity (C#)  ──RthHostApi──▶  module.so / .dll / .dylib
  RethalynBehaviour  ◀──RthModule──   Rust · C · C++ · Zig · ...
```

There are two sides: the **host** (the engine) and the **module** (your code). They
share exactly one header, [`rethalyn.h`](abi.md).

## Loading

1. A `RethalynBehaviour` wakes up and asks for its module.
2. If no other object has loaded that library yet, the host opens it with `dlopen` or
   `LoadLibrary` and calls `rethalyn_module_init(host, &module)`.
3. `host` is a table of engine functions. The module keeps a pointer to it.
4. The module fills `module` with its name and its callbacks.

## Lifecycle of an object

| Unity event | Module call |
|---|---|
| `Awake` | `create_instance(user, self)` returns the object's own state |
| `Start` | `on_start(instance, self)` |
| `Update` | `on_update(instance, self, dt)` |
| `OnDestroy` | `on_destroy(instance, self)` frees the state |
| last object gone | `on_unload(user)`, then the library closes |

## Why `dlopen` instead of `[DllImport]`?

Unity never unloads a library loaded through `[DllImport]`. Loading it by hand means
it can be closed again, which is what hot reload will need.

## Entities

The engine hands modules an `RthEntity`, a 64-bit handle. `0` means "none". Handles stay
valid while the object lives; using a handle after its object is destroyed is safe and
returns an error code instead of crashing.

## ABI stability

Every struct begins with `size` and `abi_version`. New fields are only ever added at the
end, so a module built against an older header keeps working.
