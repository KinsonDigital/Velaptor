# Velaptor — Major Features

> 2D game development framework in modern C#/.NET. Free, open source (MIT), powered by WebGPU.
> Docs: https://docs.velaptor.io · GitHub: https://github.com/KinsonDigital/Velaptor

## Core
- **Modern C# / .NET** — build games and multimedia apps with the language and tooling you already know
- **Cross-platform** — one codebase runs on Windows, Linux, and macOS (mobile & WASM on the roadmap)
- **WebGPU rendering** — fast, modern GPU-accelerated pipeline built on Silk.NET and CASL
- **Dead-simple game loop** — Initialize / Update / Draw delegates on a game window, with FPS tracking and configurable update frequency

## Rendering
- **Sprites & textures** — render with position, rotation, scale, color tint, and flip effects
- **Render layers** — depth ordering handled for you
- **Primitives** — rectangles (with rounded corners), circles, and lines with solid colors or gradients
- **Text that just works** — TrueType font rendering via FreeType: any size, weight, and style; text measurement; rotation & tinting; embedded fallback fonts included
- **Texture atlases** — built-in atlas loading (Aseprite-friendly) with easy sub-texture access
- **Batched rendering** — automatic batching for performance

## Camera & Scenes
- **2D camera** — pan, zoom, and rotate your world
- **Scene system** — split your game into scenes with automatic or manual loading, unloading, updating, and rendering

## Content Pipeline
- **Flexible content loading** — first-class loaders for textures, audio, fonts, and atlases
- **Content caching** — assets cached in memory; no redundant disk I/O mid-game
- **Extensible** — write custom content loaders with a simple, documented API

## Audio
- **Full playback control** — play, pause, stop, loop, volume, playback speed (0.25×–2×), seek / rewind / fast-forward

## Input
- **Keyboard & mouse** — key states, mouse movement, buttons, and scroll wheel
- **Game controllers** — rumble, triggers, thumbsticks, and gyro support landing now (SDL-based, with a device mapping database)

## UI & System
- **Velum UI toolkit** — buttons, labels, checkboxes, sliders, dropdowns & layout — in development alongside the engine
- **Windowing** — fullscreen / windowed / borderless, custom borders, cursor visibility, resize events
- **Hardware & display info** — multi-monitor details plus CPU/GPU introspection
- **Opt-in telemetry & logging** — help improve the framework, or turn it off

## Ecosystem
- **Project templates** — `dotnet new` templates get a working game in minutes
- **Docs, guides & samples** — https://docs.velaptor.io with a full quick start
- **Highly tested** — extensive unit tests, high code coverage, CI on every PR
- **Community driven** — MIT licensed, active Discord, early-preview 1.0.0 (preview.48)

---

## Short list (fits a single post)

Velaptor — a 2D game dev framework in modern C#/.NET 🎮

✅ Cross-platform (Win/Linux/macOS)
✅ WebGPU-accelerated rendering
✅ Sprites: rotate, scale, tint, flip + render layers
✅ Text, rects, circles, lines & gradients
✅ Texture atlas support
✅ 2D camera: pan/zoom/rotate
✅ Scene system
✅ Audio: loops, volume, playback speed, seeking
✅ Keyboard, mouse + game controllers (new!)
✅ Content caching & custom loaders
✅ Project templates + full docs & guides

Free & open source (MIT)
https://docs.velaptor.io
