using System.Runtime.InteropServices;
using Avalonia.OpenGL;

namespace PNMeshView.Rendering;

/// <summary>
/// Wraps OpenGL function pointers obtained from Avalonia's GlInterface.
/// Provides modern OpenGL (3.3+) functions needed for 3D rendering.
/// </summary>
public unsafe class GlExtensions
{
    // Constants
    public const int GL_FLOAT = 0x1406;
    public const int GL_UNSIGNED_INT = 0x1405;
    public const int GL_UNSIGNED_BYTE = 0x1401;
    public const int GL_TRIANGLES = 0x0004;
    public const int GL_LINES = 0x0001;
    public const int GL_ARRAY_BUFFER = 0x8892;
    public const int GL_ELEMENT_ARRAY_BUFFER = 0x8893;
    public const int GL_STATIC_DRAW = 0x88E4;
    public const int GL_VERTEX_SHADER = 0x8B31;
    public const int GL_FRAGMENT_SHADER = 0x8B30;
    public const int GL_COMPILE_STATUS = 0x8B81;
    public const int GL_LINK_STATUS = 0x8B82;
    public const int GL_TRUE = 1;
    public const int GL_FALSE = 0;
    public const int GL_COLOR_BUFFER_BIT = 0x4000;
    public const int GL_DEPTH_BUFFER_BIT = 0x0100;
    public const int GL_DEPTH_TEST = 0x0B71;
    public const int GL_BLEND = 0x0BE2;
    public const int GL_SRC_ALPHA = 0x0302;
    public const int GL_ONE_MINUS_SRC_ALPHA = 0x0303;
    public const int GL_FRONT_AND_BACK = 0x0408;
    public const int GL_LINE = 0x1B01;
    public const int GL_FILL = 0x1B02;
    public const int GL_CULL_FACE = 0x0B44;
    public const int GL_BACK = 0x0405;
    public const int GL_LESS = 0x0201;
    public const int GL_LEQUAL = 0x0203;
    public const int GL_INFO_LOG_LENGTH = 0x8B84;
    public const int GL_MULTISAMPLE = 0x809D;
    public const int GL_CLIP_DISTANCE0 = 0x3000;

    // Delegates
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlGenVertexArraysDelegate(int n, int* arrays);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlBindVertexArrayDelegate(int array);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlDeleteVertexArraysDelegate(int n, int* arrays);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlGenBuffersDelegate(int n, int* buffers);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlBindBufferDelegate(int target, int buffer);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlBufferDataDelegate(int target, IntPtr size, void* data, int usage);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlDeleteBuffersDelegate(int n, int* buffers);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlVertexAttribPointerDelegate(int index, int size, int type, int normalized, int stride, IntPtr pointer);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlEnableVertexAttribArrayDelegate(int index);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlDisableVertexAttribArrayDelegate(int index);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GlCreateShaderDelegate(int type);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlShaderSourceDelegate(int shader, int count, byte** strings, int* lengths);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlCompileShaderDelegate(int shader);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlGetShaderivDelegate(int shader, int pname, int* parameters);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlGetShaderInfoLogDelegate(int shader, int maxLength, int* length, byte* infoLog);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GlCreateProgramDelegate();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlAttachShaderDelegate(int program, int shader);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlLinkProgramDelegate(int program);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlGetProgramivDelegate(int program, int pname, int* parameters);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlGetProgramInfoLogDelegate(int program, int maxLength, int* length, byte* infoLog);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlUseProgramDelegate(int program);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlDeleteShaderDelegate(int shader);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlDeleteProgramDelegate(int program);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GlGetUniformLocationDelegate(int program, byte* name);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlUniform1fDelegate(int location, float v0);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlUniform3fDelegate(int location, float v0, float v1, float v2);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlUniform4fDelegate(int location, float v0, float v1, float v2, float v3);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlUniform1iDelegate(int location, int v0);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlUniformMatrix4fvDelegate(int location, int count, int transpose, float* value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlDrawElementsDelegate(int mode, int count, int type, IntPtr indices);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlPolygonModeDelegate(int face, int mode);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlEnableDelegate(int cap);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlDisableDelegate(int cap);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlBlendFuncDelegate(int sfactor, int dfactor);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlDepthMaskDelegate(int flag);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlDepthFuncDelegate(int func);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlClearDelegate(int mask);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlClearColorDelegate(float r, float g, float b, float a);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlViewportDelegate(int x, int y, int width, int height);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlLineWidthDelegate(float width);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlCullFaceDelegate(int mode);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GlGetErrorDelegate();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GlDrawArraysDelegate(int mode, int first, int count);

    // Function instances
    private GlGenVertexArraysDelegate _glGenVertexArrays = null!;
    private GlBindVertexArrayDelegate _glBindVertexArray = null!;
    private GlDeleteVertexArraysDelegate _glDeleteVertexArrays = null!;
    private GlGenBuffersDelegate _glGenBuffers = null!;
    private GlBindBufferDelegate _glBindBuffer = null!;
    private GlBufferDataDelegate _glBufferData = null!;
    private GlDeleteBuffersDelegate _glDeleteBuffers = null!;
    private GlVertexAttribPointerDelegate _glVertexAttribPointer = null!;
    private GlEnableVertexAttribArrayDelegate _glEnableVertexAttribArray = null!;
    private GlDisableVertexAttribArrayDelegate _glDisableVertexAttribArray = null!;
    private GlCreateShaderDelegate _glCreateShader = null!;
    private GlShaderSourceDelegate _glShaderSource = null!;
    private GlCompileShaderDelegate _glCompileShader = null!;
    private GlGetShaderivDelegate _glGetShaderiv = null!;
    private GlGetShaderInfoLogDelegate _glGetShaderInfoLog = null!;
    private GlCreateProgramDelegate _glCreateProgram = null!;
    private GlAttachShaderDelegate _glAttachShader = null!;
    private GlLinkProgramDelegate _glLinkProgram = null!;
    private GlGetProgramivDelegate _glGetProgramiv = null!;
    private GlGetProgramInfoLogDelegate _glGetProgramInfoLog = null!;
    private GlUseProgramDelegate _glUseProgram = null!;
    private GlDeleteShaderDelegate _glDeleteShader = null!;
    private GlDeleteProgramDelegate _glDeleteProgram = null!;
    private GlGetUniformLocationDelegate _glGetUniformLocation = null!;
    private GlUniform1fDelegate _glUniform1f = null!;
    private GlUniform3fDelegate _glUniform3f = null!;
    private GlUniform4fDelegate _glUniform4f = null!;
    private GlUniform1iDelegate _glUniform1i = null!;
    private GlUniformMatrix4fvDelegate _glUniformMatrix4fv = null!;
    private GlDrawElementsDelegate _glDrawElements = null!;
    private GlPolygonModeDelegate _glPolygonMode = null!;
    private GlEnableDelegate _glEnable = null!;
    private GlDisableDelegate _glDisable = null!;
    private GlBlendFuncDelegate _glBlendFunc = null!;
    private GlDepthMaskDelegate _glDepthMask = null!;
    private GlDepthFuncDelegate _glDepthFunc = null!;
    private GlClearDelegate _glClear = null!;
    private GlClearColorDelegate _glClearColor = null!;
    private GlViewportDelegate _glViewport = null!;
    private GlLineWidthDelegate _glLineWidth = null!;
    private GlCullFaceDelegate _glCullFace = null!;
    private GlGetErrorDelegate _glGetError = null!;
    private GlDrawArraysDelegate _glDrawArrays = null!;

    public void Initialize(GlInterface gl)
    {
        T GetProc<T>(string name) where T : Delegate
        {
            var ptr = gl.GetProcAddress(name);
            if (ptr == IntPtr.Zero)
                throw new InvalidOperationException($"Failed to load GL function: {name}");
            return Marshal.GetDelegateForFunctionPointer<T>(ptr);
        }

        _glGenVertexArrays = GetProc<GlGenVertexArraysDelegate>("glGenVertexArrays");
        _glBindVertexArray = GetProc<GlBindVertexArrayDelegate>("glBindVertexArray");
        _glDeleteVertexArrays = GetProc<GlDeleteVertexArraysDelegate>("glDeleteVertexArrays");
        _glGenBuffers = GetProc<GlGenBuffersDelegate>("glGenBuffers");
        _glBindBuffer = GetProc<GlBindBufferDelegate>("glBindBuffer");
        _glBufferData = GetProc<GlBufferDataDelegate>("glBufferData");
        _glDeleteBuffers = GetProc<GlDeleteBuffersDelegate>("glDeleteBuffers");
        _glVertexAttribPointer = GetProc<GlVertexAttribPointerDelegate>("glVertexAttribPointer");
        _glEnableVertexAttribArray = GetProc<GlEnableVertexAttribArrayDelegate>("glEnableVertexAttribArray");
        _glDisableVertexAttribArray = GetProc<GlDisableVertexAttribArrayDelegate>("glDisableVertexAttribArray");
        _glCreateShader = GetProc<GlCreateShaderDelegate>("glCreateShader");
        _glShaderSource = GetProc<GlShaderSourceDelegate>("glShaderSource");
        _glCompileShader = GetProc<GlCompileShaderDelegate>("glCompileShader");
        _glGetShaderiv = GetProc<GlGetShaderivDelegate>("glGetShaderiv");
        _glGetShaderInfoLog = GetProc<GlGetShaderInfoLogDelegate>("glGetShaderInfoLog");
        _glCreateProgram = GetProc<GlCreateProgramDelegate>("glCreateProgram");
        _glAttachShader = GetProc<GlAttachShaderDelegate>("glAttachShader");
        _glLinkProgram = GetProc<GlLinkProgramDelegate>("glLinkProgram");
        _glGetProgramiv = GetProc<GlGetProgramivDelegate>("glGetProgramiv");
        _glGetProgramInfoLog = GetProc<GlGetProgramInfoLogDelegate>("glGetProgramInfoLog");
        _glUseProgram = GetProc<GlUseProgramDelegate>("glUseProgram");
        _glDeleteShader = GetProc<GlDeleteShaderDelegate>("glDeleteShader");
        _glDeleteProgram = GetProc<GlDeleteProgramDelegate>("glDeleteProgram");
        _glGetUniformLocation = GetProc<GlGetUniformLocationDelegate>("glGetUniformLocation");
        _glUniform1f = GetProc<GlUniform1fDelegate>("glUniform1f");
        _glUniform3f = GetProc<GlUniform3fDelegate>("glUniform3f");
        _glUniform4f = GetProc<GlUniform4fDelegate>("glUniform4f");
        _glUniform1i = GetProc<GlUniform1iDelegate>("glUniform1i");
        _glUniformMatrix4fv = GetProc<GlUniformMatrix4fvDelegate>("glUniformMatrix4fv");
        _glDrawElements = GetProc<GlDrawElementsDelegate>("glDrawElements");
        _glPolygonMode = GetProc<GlPolygonModeDelegate>("glPolygonMode");
        _glEnable = GetProc<GlEnableDelegate>("glEnable");
        _glDisable = GetProc<GlDisableDelegate>("glDisable");
        _glBlendFunc = GetProc<GlBlendFuncDelegate>("glBlendFunc");
        _glDepthMask = GetProc<GlDepthMaskDelegate>("glDepthMask");
        _glDepthFunc = GetProc<GlDepthFuncDelegate>("glDepthFunc");
        _glClear = GetProc<GlClearDelegate>("glClear");
        _glClearColor = GetProc<GlClearColorDelegate>("glClearColor");
        _glViewport = GetProc<GlViewportDelegate>("glViewport");
        _glLineWidth = GetProc<GlLineWidthDelegate>("glLineWidth");
        _glCullFace = GetProc<GlCullFaceDelegate>("glCullFace");
        _glGetError = GetProc<GlGetErrorDelegate>("glGetError");
        _glDrawArrays = GetProc<GlDrawArraysDelegate>("glDrawArrays");
    }

    // Public methods wrapping GL calls
    public int GenVertexArray()
    {
        int vao;
        _glGenVertexArrays(1, &vao);
        return vao;
    }

    public void BindVertexArray(int vao) => _glBindVertexArray(vao);

    public void DeleteVertexArray(int vao)
    {
        _glDeleteVertexArrays(1, &vao);
    }

    public int GenBuffer()
    {
        int buf;
        _glGenBuffers(1, &buf);
        return buf;
    }

    public void BindBuffer(int target, int buffer) => _glBindBuffer(target, buffer);

    public void BufferData(int target, float[] data, int usage)
    {
        fixed (float* ptr = data)
        {
            _glBufferData(target, (IntPtr)(data.Length * sizeof(float)), ptr, usage);
        }
    }

    public void BufferData(int target, uint[] data, int usage)
    {
        fixed (uint* ptr = data)
        {
            _glBufferData(target, (IntPtr)(data.Length * sizeof(uint)), ptr, usage);
        }
    }

    public void DeleteBuffer(int buffer)
    {
        _glDeleteBuffers(1, &buffer);
    }

    public void VertexAttribPointer(int index, int size, int type, bool normalized, int stride, int offset)
    {
        _glVertexAttribPointer(index, size, type, normalized ? GL_TRUE : GL_FALSE, stride, (IntPtr)offset);
    }

    public void EnableVertexAttribArray(int index) => _glEnableVertexAttribArray(index);
    public void DisableVertexAttribArray(int index) => _glDisableVertexAttribArray(index);

    public int CreateShader(int type) => _glCreateShader(type);

    public void ShaderSource(int shader, string source)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(source + '\0');
        fixed (byte* ptr = bytes)
        {
            byte* p = ptr;
            int len = source.Length;
            _glShaderSource(shader, 1, &p, &len);
        }
    }

    public void CompileShader(int shader) => _glCompileShader(shader);

    public bool GetShaderCompileStatus(int shader)
    {
        int status;
        _glGetShaderiv(shader, GL_COMPILE_STATUS, &status);
        return status == GL_TRUE;
    }

    public string GetShaderInfoLog(int shader)
    {
        int length;
        _glGetShaderiv(shader, GL_INFO_LOG_LENGTH, &length);
        if (length <= 0) return string.Empty;

        var buf = new byte[length];
        fixed (byte* ptr = buf)
        {
            int actualLen;
            _glGetShaderInfoLog(shader, length, &actualLen, ptr);
            return System.Text.Encoding.UTF8.GetString(buf, 0, actualLen);
        }
    }

    public int CreateProgram() => _glCreateProgram();
    public void AttachShader(int program, int shader) => _glAttachShader(program, shader);
    public void LinkProgram(int program) => _glLinkProgram(program);

    public bool GetProgramLinkStatus(int program)
    {
        int status;
        _glGetProgramiv(program, GL_LINK_STATUS, &status);
        return status == GL_TRUE;
    }

    public string GetProgramInfoLog(int program)
    {
        int length;
        _glGetProgramiv(program, GL_INFO_LOG_LENGTH, &length);
        if (length <= 0) return string.Empty;

        var buf = new byte[length];
        fixed (byte* ptr = buf)
        {
            int actualLen;
            _glGetProgramInfoLog(program, length, &actualLen, ptr);
            return System.Text.Encoding.UTF8.GetString(buf, 0, actualLen);
        }
    }

    public void UseProgram(int program) => _glUseProgram(program);
    public void DeleteShader(int shader) => _glDeleteShader(shader);
    public void DeleteProgram(int program) => _glDeleteProgram(program);

    public int GetUniformLocation(int program, string name)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(name + '\0');
        fixed (byte* ptr = bytes)
        {
            return _glGetUniformLocation(program, ptr);
        }
    }

    public void Uniform1f(int location, float value) => _glUniform1f(location, value);
    public void Uniform3f(int location, float x, float y, float z) => _glUniform3f(location, x, y, z);
    public void Uniform4f(int location, float x, float y, float z, float w) => _glUniform4f(location, x, y, z, w);
    public void Uniform1i(int location, int value) => _glUniform1i(location, value);

    public void UniformMatrix4f(int location, bool transpose, ref OpenTK.Mathematics.Matrix4 matrix)
    {
        fixed (float* ptr = &matrix.Row0.X)
        {
            _glUniformMatrix4fv(location, 1, transpose ? GL_TRUE : GL_FALSE, ptr);
        }
    }

    public void DrawElements(int mode, int count, int type) =>
        _glDrawElements(mode, count, type, IntPtr.Zero);

    public void PolygonMode(int face, int mode) => _glPolygonMode(face, mode);
    public void Enable(int cap) => _glEnable(cap);
    public void Disable(int cap) => _glDisable(cap);
    public void BlendFunc(int sfactor, int dfactor) => _glBlendFunc(sfactor, dfactor);
    public void DepthMask(bool flag) => _glDepthMask(flag ? GL_TRUE : GL_FALSE);
    public void DepthFunc(int func) => _glDepthFunc(func);
    public void Clear(int mask) => _glClear(mask);
    public void ClearColor(float r, float g, float b, float a) => _glClearColor(r, g, b, a);
    public void Viewport(int x, int y, int width, int height) => _glViewport(x, y, width, height);
    public void LineWidth(float width) => _glLineWidth(width);
    public void CullFace(int mode) => _glCullFace(mode);
    public int GetError() => _glGetError();

    public void DrawArrays(int mode, int first, int count) => _glDrawArrays(mode, first, count);
}
