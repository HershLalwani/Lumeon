using System.Numerics;
using Lumeon.Core.Services;
using Silk.NET.OpenGL;

namespace Lumeon.Desktop.Services;

/// <summary>
/// GPU-accelerated volume renderer using Silk.NET OpenGL
/// This renderer uploads mesh data to the GPU and performs real-time rendering
/// using vertex and fragment shaders for lighting calculations.
/// </summary>
public class OpenGLVolumeRenderer : IDisposable
{
    private GL? _gl;
    private uint _vao;
    private uint _vbo;
    private uint _nbo; // Normal buffer
    private uint _ebo;
    private uint _shaderProgram;
    private int _indexCount;
    private bool _initialized;
    private bool _disposed;

    // Uniform locations
    private int _mvpLocation;
    private int _modelLocation;
    private int _lightDirLocation;
    private int _viewPosLocation;

    private const string VertexShaderSource = @"
#version 330 core
layout (location = 0) in vec3 aPos;
layout (location = 1) in vec3 aNormal;

uniform mat4 uMVP;
uniform mat4 uModel;

out vec3 FragNormal;
out vec3 FragPos;

void main()
{
    gl_Position = uMVP * vec4(aPos, 1.0);
    FragNormal = mat3(transpose(inverse(uModel))) * aNormal;
    FragPos = vec3(uModel * vec4(aPos, 1.0));
}
";

    private const string FragmentShaderSource = @"
#version 330 core
in vec3 FragNormal;
in vec3 FragPos;

uniform vec3 uLightDir;
uniform vec3 uViewPos;

out vec4 FragColor;

void main()
{
    vec3 norm = normalize(FragNormal);
    float diff = max(dot(norm, uLightDir), 0.0);
    float ambient = 0.3;
    float intensity = ambient + (1.0 - ambient) * diff;
    
    // Bone/tissue color
    vec3 boneColor = vec3(0.94, 0.86, 0.78);
    FragColor = vec4(boneColor * intensity, 1.0);
}
";

    /// <summary>
    /// Initialize the OpenGL renderer with the provided GL context
    /// </summary>
    public void Initialize(GL gl)
    {
        if (_initialized) return;

        _gl = gl;

        // Create and compile shaders
        _shaderProgram = CreateShaderProgram();

        // Get uniform locations
        _mvpLocation = _gl.GetUniformLocation(_shaderProgram, "uMVP");
        _modelLocation = _gl.GetUniformLocation(_shaderProgram, "uModel");
        _lightDirLocation = _gl.GetUniformLocation(_shaderProgram, "uLightDir");
        _viewPosLocation = _gl.GetUniformLocation(_shaderProgram, "uViewPos");

        // Create VAO
        _vao = _gl.GenVertexArray();
        _gl.BindVertexArray(_vao);

        // Create buffers
        _vbo = _gl.GenBuffer();
        _nbo = _gl.GenBuffer();
        _ebo = _gl.GenBuffer();

        _gl.BindVertexArray(0);

        // Enable depth testing
        _gl.Enable(EnableCap.DepthTest);
        _gl.DepthFunc(DepthFunction.Less);

        // Enable back-face culling
        _gl.Enable(EnableCap.CullFace);
        _gl.CullFace(TriangleFace.Back);

        _initialized = true;
    }

    /// <summary>
    /// Upload mesh data to GPU buffers
    /// </summary>
    public unsafe void UploadMesh(MeshData mesh)
    {
        if (_gl == null || !_initialized) return;

        _gl.BindVertexArray(_vao);

        // Upload vertices
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);
        fixed (Vector3* ptr = mesh.Vertices)
        {
            _gl.BufferData(BufferTargetARB.ArrayBuffer, 
                (nuint)(mesh.Vertices.Length * sizeof(Vector3)), 
                ptr, 
                BufferUsageARB.StaticDraw);
        }
        _gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, (uint)sizeof(Vector3), null);
        _gl.EnableVertexAttribArray(0);

        // Upload normals
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _nbo);
        fixed (Vector3* ptr = mesh.Normals)
        {
            _gl.BufferData(BufferTargetARB.ArrayBuffer,
                (nuint)(mesh.Normals.Length * sizeof(Vector3)),
                ptr,
                BufferUsageARB.StaticDraw);
        }
        _gl.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, (uint)sizeof(Vector3), null);
        _gl.EnableVertexAttribArray(1);

        // Upload indices
        _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);
        fixed (uint* ptr = mesh.Indices)
        {
            _gl.BufferData(BufferTargetARB.ElementArrayBuffer,
                (nuint)(mesh.Indices.Length * sizeof(uint)),
                ptr,
                BufferUsageARB.StaticDraw);
        }

        _indexCount = mesh.Indices.Length;

        _gl.BindVertexArray(0);
    }

    /// <summary>
    /// Render the mesh with the given transformation and lighting parameters
    /// </summary>
    public unsafe void Render(Matrix4x4 mvp, Matrix4x4 model, Vector3 lightDir, Vector3 viewPos)
    {
        if (_gl == null || !_initialized || _indexCount == 0) return;

        // Clear buffers
        _gl.ClearColor(0.12f, 0.12f, 0.12f, 1.0f);
        _gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        // Use shader program
        _gl.UseProgram(_shaderProgram);

        // Set uniforms
        _gl.UniformMatrix4(_mvpLocation, 1, false, (float*)&mvp);
        _gl.UniformMatrix4(_modelLocation, 1, false, (float*)&model);
        _gl.Uniform3(_lightDirLocation, lightDir.X, lightDir.Y, lightDir.Z);
        _gl.Uniform3(_viewPosLocation, viewPos.X, viewPos.Y, viewPos.Z);

        // Draw
        _gl.BindVertexArray(_vao);
        _gl.DrawElements(PrimitiveType.Triangles, (uint)_indexCount, DrawElementsType.UnsignedInt, null);
        _gl.BindVertexArray(0);
    }

    private uint CreateShaderProgram()
    {
        if (_gl == null) throw new InvalidOperationException("GL context not initialized");

        // Compile vertex shader
        uint vertexShader = _gl.CreateShader(ShaderType.VertexShader);
        _gl.ShaderSource(vertexShader, VertexShaderSource);
        _gl.CompileShader(vertexShader);
        CheckShaderCompilation(vertexShader, "Vertex");

        // Compile fragment shader
        uint fragmentShader = _gl.CreateShader(ShaderType.FragmentShader);
        _gl.ShaderSource(fragmentShader, FragmentShaderSource);
        _gl.CompileShader(fragmentShader);
        CheckShaderCompilation(fragmentShader, "Fragment");

        // Link program
        uint program = _gl.CreateProgram();
        _gl.AttachShader(program, vertexShader);
        _gl.AttachShader(program, fragmentShader);
        _gl.LinkProgram(program);
        CheckProgramLinking(program);

        // Clean up shaders (they're linked now)
        _gl.DetachShader(program, vertexShader);
        _gl.DetachShader(program, fragmentShader);
        _gl.DeleteShader(vertexShader);
        _gl.DeleteShader(fragmentShader);

        return program;
    }

    private void CheckShaderCompilation(uint shader, string type)
    {
        if (_gl == null) return;

        _gl.GetShader(shader, ShaderParameterName.CompileStatus, out int status);
        if (status == 0)
        {
            string log = _gl.GetShaderInfoLog(shader);
            throw new Exception($"{type} shader compilation failed: {log}");
        }
    }

    private void CheckProgramLinking(uint program)
    {
        if (_gl == null) return;

        _gl.GetProgram(program, ProgramPropertyARB.LinkStatus, out int status);
        if (status == 0)
        {
            string log = _gl.GetProgramInfoLog(program);
            throw new Exception($"Shader program linking failed: {log}");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_gl != null && _initialized)
        {
            _gl.DeleteBuffer(_vbo);
            _gl.DeleteBuffer(_nbo);
            _gl.DeleteBuffer(_ebo);
            _gl.DeleteVertexArray(_vao);
            _gl.DeleteProgram(_shaderProgram);
        }
    }
}
