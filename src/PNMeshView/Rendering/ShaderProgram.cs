namespace PNMeshView.Rendering;

/// <summary>
/// Compiles and links GLSL vertex + fragment shaders into a program.
/// </summary>
public class ShaderProgram
{
    public int ProgramId { get; private set; }

    // Uniform locations (cached)
    public int LocModel { get; private set; }
    public int LocView { get; private set; }
    public int LocProjection { get; private set; }
    public int LocObjectColor { get; private set; }
    public int LocOpacity { get; private set; }
    public int LocIsWireframe { get; private set; }
    public int LocClipPlane { get; private set; }
    public int LocClipEnabled { get; private set; }

    private const string VertexShaderSource = @"
#version 330 core
layout(location = 0) in vec3 aPosition;
layout(location = 1) in vec3 aNormal;

uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProjection;
uniform vec4 uClipPlane;
uniform int uClipEnabled;

out vec3 vNormalViewSpace;
out vec3 vFragPosViewSpace;

void main() {
    vec4 worldPos = uModel * vec4(aPosition, 1.0);
    vec4 viewPos = uView * worldPos;
    vFragPosViewSpace = viewPos.xyz;
    // Normal matrix = transpose(inverse(View * Model)) applied to normal
    mat3 normalMatrix = mat3(transpose(inverse(uView * uModel)));
    vNormalViewSpace = normalMatrix * aNormal;
    gl_Position = uProjection * viewPos;

    // Clip distance: positive = keep, negative = discard
    if (uClipEnabled == 1) {
        gl_ClipDistance[0] = dot(worldPos, uClipPlane);
    } else {
        gl_ClipDistance[0] = 1.0;
    }
}
";

    private const string FragmentShaderSource = @"
#version 330 core
in vec3 vNormalViewSpace;
in vec3 vFragPosViewSpace;

uniform vec3 uObjectColor;
uniform float uOpacity;
uniform int uIsWireframe;

out vec4 FragColor;

void main() {
    if (uIsWireframe == 1) {
        FragColor = vec4(uObjectColor, uOpacity);
        return;
    }

    vec3 normal = normalize(vNormalViewSpace);

    // Headlight: light at camera position (origin in view space)
    vec3 lightDir = normalize(-vFragPosViewSpace);

    // Ambient
    float ambient = 0.15;

    // Diffuse
    float diff = max(dot(normal, lightDir), 0.0);
    // Also light back faces slightly
    float backDiff = max(dot(-normal, lightDir), 0.0) * 0.3;

    // Specular (Blinn-Phong)
    vec3 viewDir = normalize(-vFragPosViewSpace);
    vec3 halfwayDir = normalize(lightDir + viewDir);
    float spec = pow(max(dot(normal, halfwayDir), 0.0), 64.0);

    vec3 result = (ambient + (diff + backDiff) * 0.7 + spec * 0.25) * uObjectColor;
    FragColor = vec4(result, uOpacity);
}
";

    public void Compile(GlExtensions gl)
    {
        int vs = CompileShader(gl, GlExtensions.GL_VERTEX_SHADER, VertexShaderSource);
        int fs = CompileShader(gl, GlExtensions.GL_FRAGMENT_SHADER, FragmentShaderSource);

        ProgramId = gl.CreateProgram();
        gl.AttachShader(ProgramId, vs);
        gl.AttachShader(ProgramId, fs);
        gl.LinkProgram(ProgramId);

        if (!gl.GetProgramLinkStatus(ProgramId))
        {
            var log = gl.GetProgramInfoLog(ProgramId);
            throw new InvalidOperationException($"Shader program linking failed:\n{log}");
        }

        gl.DeleteShader(vs);
        gl.DeleteShader(fs);

        // Cache uniform locations
        LocModel = gl.GetUniformLocation(ProgramId, "uModel");
        LocView = gl.GetUniformLocation(ProgramId, "uView");
        LocProjection = gl.GetUniformLocation(ProgramId, "uProjection");
        LocObjectColor = gl.GetUniformLocation(ProgramId, "uObjectColor");
        LocOpacity = gl.GetUniformLocation(ProgramId, "uOpacity");
        LocIsWireframe = gl.GetUniformLocation(ProgramId, "uIsWireframe");
        LocClipPlane = gl.GetUniformLocation(ProgramId, "uClipPlane");
        LocClipEnabled = gl.GetUniformLocation(ProgramId, "uClipEnabled");
    }

    public void Use(GlExtensions gl)
    {
        gl.UseProgram(ProgramId);
    }

    public void Dispose(GlExtensions gl)
    {
        if (ProgramId != 0)
        {
            gl.DeleteProgram(ProgramId);
            ProgramId = 0;
        }
    }

    private static int CompileShader(GlExtensions gl, int type, string source)
    {
        int shader = gl.CreateShader(type);
        gl.ShaderSource(shader, source);
        gl.CompileShader(shader);

        if (!gl.GetShaderCompileStatus(shader))
        {
            var log = gl.GetShaderInfoLog(shader);
            string typeName = type == GlExtensions.GL_VERTEX_SHADER ? "vertex" : "fragment";
            throw new InvalidOperationException($"Failed to compile {typeName} shader:\n{log}");
        }

        return shader;
    }
}
