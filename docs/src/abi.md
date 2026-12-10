# ABI reference

The whole contract between engine and module is one header,
`abi/include/rethalyn.h`. It uses plain C types only.

## Rules

- **One export.** A module exports `rethalyn_module_init`. Return `0` to load, or any
  other value to refuse.
- **Check the version.** Refuse to load if `host->abi_version != RTH_ABI_VERSION`.
- **No ownership crosses the boundary.** Strings the host passes are only valid during
  the call. Strings the module returns (like `name`) must live as long as the library.
- **Callbacks may be `NULL`.** The host skips any callback that isn't set.
- **Don't unwind.** Panics and exceptions must never escape a callback.
- **Main thread only.** Every callback runs on the engine's main thread.

## Return codes

Host functions that return `int32_t` give `0` on success and `-1` when the entity
no longer exists.

## The header

```c
{{#include ../../abi/include/rethalyn.h}}
```
