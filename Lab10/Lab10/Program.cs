using System;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;

namespace Lab10
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var settings = new NativeWindowSettings
            {
                ClientSize = new Vector2i(600, 600),
                Title = "Lab 10 - Green Triangle",
                API = ContextAPI.OpenGL,
                APIVersion = new Version(3, 3),
                Profile = ContextProfile.Core
            };

            using var window = new TriangleWindow(settings);
            window.Run();
        }
    }

    internal class TriangleWindow : GameWindow
    {
        private int shaderProgram;
        private int vertexAttribute;
        private int vbo;
        private int vao;

        // Координаты вершин треугольника
        private readonly float[] triangle =
        {
            -0.8f, -0.8f,
             0.0f,  0.8f,
             0.8f, -0.8f
        };

        // Вершинный шейдер
        private const string VertexShaderSource = @"
            #version 330 core

            in vec2 coord;

            void main()
            {
                gl_Position = vec4(coord, 0.0, 1.0);
            }
        ";

        // Фрагментный шейдер
        private const string FragmentShaderSource = @"
            #version 330 core

            out vec4 color;

            void main()
            {
                color = vec4(0.0, 1.0, 0.0, 1.0);
            }
        ";

        public TriangleWindow(NativeWindowSettings settings)
            : base(GameWindowSettings.Default, settings)
        {
        }

        protected override void OnLoad()
        {
            base.OnLoad();

            VSync = VSyncMode.On;

            GL.ClearColor(0.0f, 0.0f, 0.0f, 1.0f);
            CheckOpenGLError("ClearColor");

            GL.Viewport(0, 0, FramebufferSize.X, FramebufferSize.Y);
            CheckOpenGLError("Viewport");

            InitShader();
            InitVBO();
        }

        // Компиляция шейдера и проверка ошибок
        private int CompileShader(ShaderType type, string source)
        {
            int shader = GL.CreateShader(type);
            CheckOpenGLError("CreateShader");

            GL.ShaderSource(shader, source);
            CheckOpenGLError("ShaderSource");

            GL.CompileShader(shader);
            CheckOpenGLError("CompileShader");

            GL.GetShader(shader, ShaderParameter.CompileStatus,
                out int success);

            string log = GL.GetShaderInfoLog(shader);

            if (!string.IsNullOrWhiteSpace(log))
                Console.WriteLine(log);

            if (success == 0)
            {
                GL.DeleteShader(shader);
                throw new Exception($"Shader compilation error: {type}");
            }

            return shader;
        }

        // Создание шейдерной программы
        private void InitShader()
        {
            int vertexShader = CompileShader(
                ShaderType.VertexShader, VertexShaderSource);

            int fragmentShader = CompileShader(
                ShaderType.FragmentShader, FragmentShaderSource);

            shaderProgram = GL.CreateProgram();
            CheckOpenGLError("CreateProgram");

            GL.AttachShader(shaderProgram, vertexShader);
            CheckOpenGLError("AttachVertexShader");

            GL.AttachShader(shaderProgram, fragmentShader);
            CheckOpenGLError("AttachFragmentShader");

            GL.LinkProgram(shaderProgram);
            CheckOpenGLError("LinkProgram");

            GL.GetProgram(shaderProgram,
                GetProgramParameterName.LinkStatus, out int success);

            string log = GL.GetProgramInfoLog(shaderProgram);

            if (!string.IsNullOrWhiteSpace(log))
                Console.WriteLine(log);

            GL.DeleteShader(vertexShader);
            GL.DeleteShader(fragmentShader);

            if (success == 0)
                throw new Exception("Shader program linking error");

            vertexAttribute = GL.GetAttribLocation(shaderProgram, "coord");
            CheckOpenGLError("GetAttribLocation");

            if (vertexAttribute == -1)
                throw new Exception("Attribute coord not found");
        }

        // Создание и заполнение буфера вершин
        private void InitVBO()
        {
            vao = GL.GenVertexArray();
            CheckOpenGLError("GenVertexArray");

            GL.BindVertexArray(vao);
            CheckOpenGLError("BindVertexArray");

            vbo = GL.GenBuffer();
            CheckOpenGLError("GenBuffer");

            GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
            CheckOpenGLError("BindBuffer");

            GL.BufferData(
                BufferTarget.ArrayBuffer,
                triangle.Length * sizeof(float),
                triangle,
                BufferUsageHint.StaticDraw
            );
            CheckOpenGLError("BufferData");

            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
            GL.BindVertexArray(0);
        }

        protected override void OnRenderFrame(FrameEventArgs e)
        {
            base.OnRenderFrame(e);

            GL.Clear(ClearBufferMask.ColorBufferBit);
            CheckOpenGLError("Clear");

            Draw();

            SwapBuffers();
        }

        // Отрисовка треугольника
        private void Draw()
        {
            GL.UseProgram(shaderProgram);
            CheckOpenGLError("UseProgram");

            GL.BindVertexArray(vao);
            CheckOpenGLError("BindVertexArray");

            GL.EnableVertexAttribArray(vertexAttribute);
            CheckOpenGLError("EnableVertexAttribArray");

            GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
            CheckOpenGLError("BindBuffer");

            GL.VertexAttribPointer(
                vertexAttribute,
                2,
                VertexAttribPointerType.Float,
                false,
                2 * sizeof(float),
                0
            );
            CheckOpenGLError("VertexAttribPointer");

            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);

            GL.DrawArrays(PrimitiveType.Triangles, 0, 3);
            CheckOpenGLError("DrawArrays");

            GL.DisableVertexAttribArray(vertexAttribute);
            GL.BindVertexArray(0);
            GL.UseProgram(0);

            CheckOpenGLError("Draw");
        }

        protected override void OnFramebufferResize(
            FramebufferResizeEventArgs e)
        {
            base.OnFramebufferResize(e);

            GL.Viewport(0, 0, e.Width, e.Height);
            CheckOpenGLError("Viewport");
        }

        // Проверка ошибок OpenGL
        private void CheckOpenGLError(string operation)
        {
            ErrorCode error = GL.GetError();

            if (error != ErrorCode.NoError)
                throw new Exception($"{operation}: {error}");
        }

        // Освобождение ресурсов
        protected override void OnUnload()
        {
            GL.UseProgram(0);
            GL.BindVertexArray(0);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);

            GL.DeleteProgram(shaderProgram);
            GL.DeleteBuffer(vbo);
            GL.DeleteVertexArray(vao);

            CheckOpenGLError("Release resources");

            base.OnUnload();
        }
    }
}

