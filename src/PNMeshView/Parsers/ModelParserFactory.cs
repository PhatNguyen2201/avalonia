using PNMeshView.Models;

namespace PNMeshView.Parsers;

public static class ModelParserFactory
{
    public static MeshData Parse(string filePath)
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        return ext switch
        {
            ".stl" => StlParser.Parse(filePath),
            ".obj" => ObjParser.Parse(filePath),
            ".ply" => PlyParser.Parse(filePath),
            _ => throw new NotSupportedException($"Unsupported file format: {ext}")
        };
    }

    public static string GetFileFilter()
    {
        return "3D Files (*.stl;*.obj;*.ply)|*.stl;*.obj;*.ply|STL Files (*.stl)|*.stl|OBJ Files (*.obj)|*.obj|PLY Files (*.ply)|*.ply|All Files (*.*)|*.*";
    }

    public static readonly string[] SupportedExtensions = { ".stl", ".obj", ".ply" };
}
