// <copyright file="IoC.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Abstractions;
using System.Net.Http;
using Batching;
using Carbonate.NonDirectional;
using Carbonate.OneWay;
using Content;
using Content.Factories;
using Content.Fonts.Services;
using Factories;
using Graphics;
using Graphics.Renderers;
using Hardware.Services;
using Input;
using NativeInterop.FreeType;
using NativeInterop.GLFW;
using NativeInterop.SDL;
using NativeInterop.Services;
using NativeInterop.WebGpu;
using ReactableData;
using Scene;
using Services;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using Telemetry;
using WebGpu;
using WebGpu.Batching;
using WebGpu.Buffers;
using WebGpu.Renderers;
using WgpuFrame = WebGpu.Frame;

/// <summary>
/// Provides dependency injection for the application.
/// </summary>
[ExcludeFromCodeCoverage(Justification = $"Cannot test due to direct interaction with the '{nameof(SimpleInjector)}' library.")]
internal static class IoC
{
    private static readonly FileSystem FileSystem = new();
    private static readonly IFileStreamFactory FileStream = FileSystem.FileStream;
    private static readonly Container IoCContainer = new();
    private static bool isInitialized;

    /// <summary>
    /// Gets the (inversion of control) container used to get instances of objects.
    /// </summary>
    public static Container Container
    {
        get
        {
            if (UnitTestDetector.IsRunningFromUnitTest)
            {
                throw new InvalidOperationException("The unit test is invoking the IoC container.  This is not allowed.");
            }

            if (!isInitialized)
            {
                SetupContainer();
            }

            return IoCContainer;
        }
    }

    /// <summary>
    /// Disposes of all registered types that are capable of being disposed.
    /// </summary>
    /// <remarks>
    ///     All transient and singleton types are not disposed of by SimpleInjector.
    ///     This is common practice for DI containers.  Because of this, it is left to
    ///     the developer to dispose of these types.  This method will dispose of all
    ///     registered types that are capable of being disposed.
    /// </remarks>
    public static void DisposeOfRegisteredTypes()
    {
        if (UnitTestDetector.IsRunningFromUnitTest)
        {
            return;
        }

        // Get all the registered types that are capable of being disposed
        var disposableRegistrations = IoCContainer.GetDisposableRegistrations();

        foreach (var regType in disposableRegistrations)
        {
            IoCContainer.DisposeOfType(regType);
        }

        /* IMPORTANT NOTE ON WGPU DISPOSAL:
         * WGPU must be disposed of LAST, which is why it is handled here instead of
         * in the loop above.  WGPU is the native WebGPU rendering library, and nearly every
         * other service in the container depends on it.  As the loop tears things down -
         * the graphics device, GPU buffers, pipelines, and their safe handles - each one
         * calls back into WGPU to release the GPU objects it created.  If WGPU were shut
         * down before them, those release calls would go to a native library that is
         * already gone, crashing the process on exit with an error that C# cannot catch
         * or handle.  The loop above cannot guarantee this ordering because it disposes
         * registrations in the order they were registered, not in dependency order, so
         * 'IWgpuInvoker' is deliberately left out of 'GetDisposableRegistrations()'
         * (see InternalExtensionMethods.cs) and only ever disposed by this line.  Any new
         * disposable service that talks to WGPU will still be torn down before this point,
         * as long as it stays registered and this call stays after the loop.  Do not move
         * this call above the loop or add 'IWgpuInvoker' back to the loop's list.  Calling
         * 'Dispose()' on the invoker twice is safe - 'WgpuInvoker' guards against it - but
         * getting the order wrong is not.
         */
        var wgpu = IoCContainer.GetInstance<IWgpuInvoker>();
        wgpu.Dispose();
    }

    /// <summary>
    /// Sets up the IoC container.
    /// </summary>
    private static void SetupContainer()
    {
        IoCContainer.Options.DefaultScopedLifestyle = new AsyncScopedLifestyle();

        SetupNativeInterop();

        SetupWebGpu();

        SetupBuffers();

        SetupRendering();

        SetupInput();

        SetupFactories();

        SetupServices();

        SetupContent();

        SetupReactables();

        // SILK dotnet window
        IoCContainer.Register(
            () =>
            {
                var windowOptions = WindowOptions.Default;
                windowOptions.ShouldSwapAutomatically = false;
                windowOptions.API = GraphicsAPI.None;

                return Window.Create(windowOptions);
            },
            Lifestyle.Singleton);
        IoCContainer.Register<ITelemetryClient, TelemetryClient>(Lifestyle.Singleton);
        IoCContainer.Register<ICamera2D, Camera2D>(Lifestyle.Singleton);
        IoCContainer.Register<ISceneManager, SceneManager>(Lifestyle.Singleton);
        IoCContainer.Register<IComparer<RenderItem<TextureBatchItem>>, RenderItemComparer<TextureBatchItem>>(Lifestyle.Singleton);
        IoCContainer.Register<IComparer<RenderItem<FontGlyphBatchItem>>, RenderItemComparer<FontGlyphBatchItem>>(Lifestyle.Singleton);
        IoCContainer.Register<IComparer<RenderItem<ShapeBatchItem>>, RenderItemComparer<ShapeBatchItem>>(Lifestyle.Singleton);
        IoCContainer.Register<IComparer<RenderItem<LineBatchItem>>, RenderItemComparer<LineBatchItem>>(Lifestyle.Singleton);
        IoCContainer.Register<IBatchingManager, BatchingManager>(Lifestyle.Singleton);
        IoCContainer.Register<IFrameMetricsTracker>(() => new FrameMetricsTracker(), Lifestyle.Singleton);
        IoCContainer.RegisterSingleton(() => new HttpClient { Timeout = TimeSpan.FromSeconds(5) });
        IoCContainer.Register<IDebugService, DebugService>(Lifestyle.Singleton);

        isInitialized = true;
    }

    /// <summary>
    /// Sets up various input capabilities.
    /// </summary>
    private static void SetupInput()
    {
        IoCContainer.Register<IAppInput<KeyboardState>, Keyboard>(Lifestyle.Singleton);
        IoCContainer.Register<IAppInput<MouseState>, Mouse>(Lifestyle.Singleton);
        IoCContainer.Register<IGameController, GameController>(Lifestyle.Singleton);
    }

    /// <summary>
    /// Sets up the various renderers.
    /// </summary>
    private static void SetupRendering()
    {
        IoCContainer.Register<ITextureRenderer, TextureRenderer>(Lifestyle.Singleton);
        IoCContainer.Register<ITextRenderer, TextRenderer>(Lifestyle.Singleton);
        IoCContainer.Register<IShapeRenderer, ShapeRenderer>(Lifestyle.Singleton);
    }

    /// <summary>
    /// Sets up the container registration related to OpenGL.
    /// </summary>
    private static void SetupNativeInterop()
    {
        IoCContainer.Register(() => FileSystem.File, Lifestyle.Singleton);
        IoCContainer.Register(() => FileSystem.Directory, Lifestyle.Singleton);
        IoCContainer.Register(() => FileSystem.Path, Lifestyle.Singleton);
        IoCContainer.Register(() => FileStream, Lifestyle.Singleton);
        IoCContainer.Register<IPlatform, Platform>(Lifestyle.Singleton);

        IoCContainer.Register<IWgpuInvoker, WgpuInvoker>(Lifestyle.Singleton);
        IoCContainer.Register<IGlfwInvoker, GlfwInvoker>(Lifestyle.Singleton);
        IoCContainer.Register<ISdlInvoker, SdlInvoker>(Lifestyle.Singleton);
        IoCContainer.Register<IFreeTypeInvoker, FreeTypeInvoker>(Lifestyle.Singleton);

        IoCContainer.Register<GlfwDisplays>(Lifestyle.Singleton);
        IoCContainer.Register<IDisplays, GlfwDisplays>(Lifestyle.Singleton);
    }

    /// <summary>
    /// Sets up the container registration related to the WebGPU backend.
    /// </summary>
    private static void SetupWebGpu()
    {
        IoCContainer.Register<ITextureIdGenerator, TextureIdGenerator>(Lifestyle.Singleton);
        IoCContainer.Register<IGraphicsShader, GraphicsShader>(Lifestyle.Singleton);
        IoCContainer.Register<IBatcher, WgpuBatcher>(Lifestyle.Singleton);
        IoCContainer.Register<IFrame, WgpuFrame>(Lifestyle.Singleton);
        IoCContainer.Register<IGraphicsDevice, GraphicsDevice>(Lifestyle.Singleton);
        IoCContainer.Register<IGraphicsSurface, GraphicsSurface>(Lifestyle.Singleton);
        IoCContainer.Register<TextureBindGroupRegistry>(Lifestyle.Singleton);

        // Pipelines
        IoCContainer.Register<IGraphicsTexturePipeline, GraphicsTexturePipeline>(Lifestyle.Singleton);
        IoCContainer.Register<IGraphicsShapePipeline, GraphicsShapePipeline>(Lifestyle.Singleton);
        IoCContainer.Register<IGraphicsLinePipeline, GraphicsLinePipeline>(Lifestyle.Singleton);
    }

    /// <summary>
    /// Sets up the container registration related to the GPU buffers.
    /// </summary>
    private static void SetupBuffers()
    {
        /*
         * NOTE:
         * GPU buffers must be pre-sized to match the batching manager's initial capacity.
         * WebGPU records draw commands (SetVertexBuffer, SetIndexBuffer, DrawIndexed) into
         * the command encoder; QueueWriteBuffer executes immediately.  If the buffer resizes
         * mid-render-pass (Allocate disposes old handles and creates new ones), previously
         * recorded commands reference disposed handles, causing a native crash on submitting.
         */

        IoCContainer.Register<IWebGpuBuffer<TextureBatchItem>, TextureGpuBuffer>(Lifestyle.Singleton);
        IoCContainer.Register<IWebGpuBuffer<FontGlyphBatchItem>, FontGpuBuffer>(Lifestyle.Singleton);
        IoCContainer.Register<IWebGpuBuffer<ShapeBatchItem>, ShapeGpuBuffer>(Lifestyle.Singleton);
        IoCContainer.Register<IWebGpuBuffer<LineBatchItem>, LineGpuBuffer>(Lifestyle.Singleton);
    }

    /// <summary>
    /// Sets up the container registration related to factories.
    /// </summary>
    private static void SetupFactories()
    {
        IoCContainer.Register<INativeInputFactory, NativeInputFactory>(Lifestyle.Singleton);
        IoCContainer.Register<ITextureFactory, TextureFactory>(Lifestyle.Singleton);
        IoCContainer.Register<IAudioFactory, AudioFactory>(Lifestyle.Singleton);
        IoCContainer.Register<IFontFactory, FontFactory>(Lifestyle.Singleton);
        IoCContainer.Register<IAtlasDataFactory, AtlasDataFactory>(Lifestyle.Singleton);
        IoCContainer.Register<IRenderMediator, RenderMediator>(Lifestyle.Singleton);
        IoCContainer.Register<IPathResolverFactory, PathResolverFactory>(Lifestyle.Singleton);
    }

    /// <summary>
    /// Sets up the container registration related to services.
    /// </summary>
    private static void SetupServices()
    {
        IoCContainer.Register<IAppService, AppService>(Lifestyle.Singleton);
        IoCContainer.Register<IGpuService, GpuService>(Lifestyle.Singleton);
        IoCContainer.Register<ICpuService, CpuService>(Lifestyle.Singleton);
        IoCContainer.Register<ITelemetryService, TelemetryService>(Lifestyle.Singleton);
        IoCContainer.Register<IConsoleService, ConsoleService>(Lifestyle.Singleton);
        IoCContainer.Register<IDateTimeService, DateTimeService>(Lifestyle.Singleton);
        IoCContainer.Register<IConsoleLoggerService, ConsoleLoggerService>(Lifestyle.Singleton);
        IoCContainer.Register<IFileLoggerService, FileLoggerService>(Lifestyle.Singleton);
        IoCContainer.Register<IEventLoggerService, EventLoggerService>(Lifestyle.Singleton);
        IoCContainer.Register<ILoggingService, LoggingService>(Lifestyle.Singleton);
        IoCContainer.Register<IAppSettingsService, AppSettingsService>(Lifestyle.Singleton);
        IoCContainer.Register<IImageService, ImageService>(Lifestyle.Singleton);
        IoCContainer.Register<IEmbeddedResourceLoaderService<string>, TextResourceLoaderService>(Lifestyle.Singleton);
        IoCContainer.Register<IEmbeddedResourceLoaderService<Stream?>, EmbeddedFontResourceService>(Lifestyle.Singleton);
        IoCContainer.Register<ISystemDisplayService, SystemDisplayService>(Lifestyle.Singleton);
        IoCContainer.Register<IFontAtlasService, FontAtlasService>(Lifestyle.Singleton);
        IoCContainer.Register<IJsonService, JSONService>(Lifestyle.Singleton);
        IoCContainer.Register<IFreeTypeService, FreeTypeService>(Lifestyle.Singleton);
        IoCContainer.Register<IStopWatchService, StopWatchService>(Lifestyle.Singleton);
        IoCContainer.Register<IKeyboardDataService, KeyboardDataService>(Lifestyle.Singleton);

        IoCContainer.Register<IFontStatsService>(
            () => new FontStatsService(
                IoCContainer.GetInstance<IFreeTypeService>(),
                IoCContainer.GetInstance<IPathResolverFactory>().CreateFontPathResolver(),
                IoCContainer.GetInstance<IDirectory>(),
                IoCContainer.GetInstance<IPath>()), Lifestyle.Singleton);

        IoCContainer.Register<ITaskService, TaskService>(Lifestyle.Singleton);
    }

    /// <summary>
    /// Sets up the container registration related to content.
    /// </summary>
    private static void SetupContent()
    {
        IoCContainer.Register<IImageLoader, ImageLoader>(Lifestyle.Singleton);
        IoCContainer.Register<AtlasTexturePathResolver>(Lifestyle.Singleton);
        IoCContainer.Register<IContentLoaderFactory, ContentLoaderFactory>(Lifestyle.Singleton);
        IoCContainer.Register<IContentManager>(() =>
        {
            var contentLoaderFactory = IoCContainer.GetInstance<IContentLoaderFactory>();

            return new ContentManager(contentLoaderFactory);
        }, Lifestyle.Singleton);
    }

    /// <summary>
    /// Sets up the container registration related to reactables.
    /// </summary>
    private static void SetupReactables()
    {
        IoCContainer.Register<IReactableFactory, ReactableFactory>(Lifestyle.Singleton);

        // This is used for pushing notifications of events that do not require any data
        IoCContainer.Register<IPushReactable, PushReactable>(Lifestyle.Singleton);

        IoCContainer.Register<IPushReactable<GL>, PushReactable<GL>>(Lifestyle.Singleton);
        IoCContainer.Register<IPushReactable<BatchSizeData>, PushReactable<BatchSizeData>>(Lifestyle.Singleton);
        IoCContainer.Register<IPushReactable<RequiredBufferCapacityData>, PushReactable<RequiredBufferCapacityData>>(Lifestyle.Singleton);
        IoCContainer.Register<IPushReactable<ViewPortSizeData>, PushReactable<ViewPortSizeData>>(Lifestyle.Singleton);
        IoCContainer.Register<IPushReactable<WindowSizeData>, PushReactable<WindowSizeData>>(Lifestyle.Singleton);
        IoCContainer.Register<IPullReactable<WindowSizeData>, PullReactable<WindowSizeData>>(Lifestyle.Singleton);

        // Input state reactables
        IoCContainer.Register<IPushReactable<MouseStateData>, PushReactable<MouseStateData>>(Lifestyle.Singleton);
        IoCContainer.Register<IPushReactable<KeyboardKeyStateData>, PushReactable<KeyboardKeyStateData>>(Lifestyle.Singleton);

        IoCContainer.Register<IPushReactable<DisposeTextureData>, PushReactable<DisposeTextureData>>(Lifestyle.Singleton);
        IoCContainer.Register<IPushReactable<DisposeAudioData>, PushReactable<DisposeAudioData>>(Lifestyle.Singleton);

        // Batch item reactables
        IoCContainer.Register<IBatchPullReactable<TextureBatchItem>, BatchPullReactable<TextureBatchItem>>(Lifestyle.Singleton);
        IoCContainer.Register<IBatchPullReactable<FontGlyphBatchItem>, BatchPullReactable<FontGlyphBatchItem>>(Lifestyle.Singleton);
        IoCContainer.Register<IBatchPullReactable<ShapeBatchItem>, BatchPullReactable<ShapeBatchItem>>(Lifestyle.Singleton);
        IoCContainer.Register<IBatchPullReactable<LineBatchItem>, BatchPullReactable<LineBatchItem>>(Lifestyle.Singleton);

        IoCContainer.Register<IRenderBatchReactable<TextureBatchItem>, RenderBatchReactable<TextureBatchItem>>(Lifestyle.Singleton);
        IoCContainer.Register<IRenderBatchReactable<FontGlyphBatchItem>, RenderBatchReactable<FontGlyphBatchItem>>(Lifestyle.Singleton);
        IoCContainer.Register<IRenderBatchReactable<ShapeBatchItem>, RenderBatchReactable<ShapeBatchItem>>(Lifestyle.Singleton);
        IoCContainer.Register<IRenderBatchReactable<LineBatchItem>, RenderBatchReactable<LineBatchItem>>(Lifestyle.Singleton);
    }
}
