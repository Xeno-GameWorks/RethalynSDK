# Getting started

## 1. Add the Unity package

In Unity, open **Window → Package Manager → + → Add package from disk…** and pick
`unity/com.rethalyn.sdk/package.json` from a clone of the repository.

```sh
git clone https://github.com/Xeno-GameWorks/RethalynSDK.git
```

## 2. Build a module

Pick a language. Rust is shown here; each language has its own page under **Languages**.

```sh
cargo new --lib my_module && cd my_module
```

```toml
# Cargo.toml
[lib]
crate-type = ["cdylib"]

[dependencies]
rethalyn = { git = "https://github.com/Xeno-GameWorks/RethalynSDK" }
```

```sh
cargo build --release
```

The output is `target/release/libmy_module.so` on Linux, `my_module.dll` on Windows
and `libmy_module.dylib` on macOS.

## 3. Put it in the project

Copy the library to:

```text
Assets/StreamingAssets/Rethalyn/libmy_module.so
```

## 4. Attach it

Add a **Rethalyn Behaviour** component to a GameObject and set **Module Path** to the
file name, `libmy_module.so`. Press Play.

Messages your module logs show up in the Unity console with a `[Rethalyn]` prefix.

> **Tip:** Module Path can also be an absolute path. That's handy while developing,
> because you can point it straight at your build output.
