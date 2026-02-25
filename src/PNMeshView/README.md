# PNMeshView

A desktop 3D model preview application for Linux built with **C# .NET 10** and **Avalonia UI**.

## Features

- **File Formats**: STL (ASCII/Binary), OBJ, PLY (ASCII/Binary)
- **Multi-object**: Load and manage multiple 3D objects simultaneously
- **Per-object controls**: Color, transparency, visibility, remove
- **Wireframe mode**: Toggle wireframe rendering
- **Headlight**: Light source always follows camera perspective
- **Trackball camera**: Free rotation, pan, zoom with quaternion-based trackball
- **Dark/Light theme**: Toggle between dark and light UI themes
- **Command-line**: Open files directly from file browser or terminal

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Linux with OpenGL 3.3+ support

## Build & Run

```bash
# Debug
dotnet run

# Release build
dotnet build -c Release

# Publish self-contained
dotnet publish -c Release --self-contained -r linux-x64
```

## Usage

### Open from terminal
```bash
# Launch empty
dotnet run

# Open file(s) directly
dotnet run -- /path/to/model.stl
dotnet run -- file1.stl file2.obj file3.ply
```

### Mouse Controls

| Action | Mouse |
|--------|-------|
| Rotate (trackball) | Left-drag |
| Pan | Middle-drag or Right-drag |
| Zoom | Scroll wheel |

### Toolbar

| Button | Function |
|--------|----------|
| 📂 Open File | Load STL/OBJ/PLY files (multi-select) |
| 🔲 Wireframe | Toggle wireframe rendering |
| 🎯 Reset View | Fit camera to all visible objects |
| 🌙/☀️ Theme | Switch Dark/Light theme |

### Sidebar

Each loaded object shows:
- **Color button** — opens color picker (presets + RGB sliders)
- **👁 Visibility** — show/hide object
- **Opacity slider** — 0%–100% transparency
- **✕ Remove** — delete object from scene

## Architecture

```
PNMeshView/
├── Models/
│   ├── MeshData.cs          # Vertex/index data with bounds
│   └── SceneObject.cs       # Object properties (color, opacity, visibility)
├── Parsers/
│   ├── StlParser.cs         # ASCII + Binary STL
│   ├── ObjParser.cs         # OBJ with normals, fan triangulation
│   ├── PlyParser.cs         # ASCII + Binary (LE/BE) PLY
│   └── ModelParserFactory.cs
├── Rendering/
│   ├── GlExtensions.cs      # OpenGL function pointer wrapper
│   ├── ShaderProgram.cs     # GLSL 330, Blinn-Phong headlight
│   ├── GlMesh.cs            # VAO/VBO/EBO management
│   ├── Camera.cs            # Quaternion trackball camera
│   └── Viewport3DControl.cs # Avalonia OpenGlControlBase subclass
├── ViewModels/
│   ├── MainViewModel.cs     # Scene management, file loading
│   └── SceneObjectViewModel.cs
└── Views/
    ├── MainWindow.axaml/.cs  # Main UI layout
    └── ColorPickerWindow.axaml/.cs
```

## Tech Stack

| Component | Technology |
|-----------|-----------|
| UI Framework | Avalonia UI 11.3 |
| Language | C# / .NET 10 |
| 3D Rendering | OpenGL 3.3 via Avalonia OpenGlControlBase |
| Math | OpenTK.Mathematics |
| MVVM | CommunityToolkit.Mvvm |

## License

MIT
