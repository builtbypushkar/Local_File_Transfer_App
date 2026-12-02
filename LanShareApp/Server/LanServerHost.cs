using LanShareApp.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LanShareApp.Server;

/// <summary>
/// Hosts an embedded ASP.NET Core Kestrel server inside the WinForms application with clean start/stop lifecycle.
/// </summary>
public sealed class LanServerHost : IAsyncDisposable
{
    public const int DefaultPort = 5050;
    public const long MaxTransferBodyBytes = 10L * 1024 * 1024 * 1024; // 10 GB

    private readonly SharedFolderService _sharedFolderService;
    private readonly SemaphoreSlim _lifecycleLock = new(1, 1);

    private WebApplication? _app;
    private Task? _shutdownMonitorTask;
    private bool _isRunning;
    private bool _disposed;

    public event Action<bool>? StatusChanged;
    public event Action<string>? LogMessage;

    public LanServerHost(SharedFolderService sharedFolderService, int port = DefaultPort)
    {
        ArgumentNullException.ThrowIfNull(sharedFolderService);
        if (port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(port), "Port must be between 1 and 65535.");
        }

        _sharedFolderService = sharedFolderService;
        Port = port;
    }

    public int Port { get; }

    public bool IsRunning => Volatile.Read(ref _isRunning);

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        await _lifecycleLock.WaitAsync(cancellationToken);
        try
        {
            if (_isRunning)
            {
                return;
            }

            WebApplication app = BuildWebApplication();

            try
            {
                await app.StartAsync(cancellationToken);
            }
            catch
            {
                await app.DisposeAsync();
                throw;
            }

            _app = app;
            Volatile.Write(ref _isRunning, true);

            // Observe unexpected host termination in the background so state stays accurate.
            _shutdownMonitorTask = MonitorHostLifetimeAsync(app);

            StatusChanged?.Invoke(true);
            LogMessage?.Invoke($"Server started on http://0.0.0.0:{Port}");
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        await _lifecycleLock.WaitAsync(cancellationToken);
        try
        {
            if (_app is null)
            {
                Volatile.Write(ref _isRunning, false);
                return;
            }

            WebApplication app = _app;
            _app = null;
            Volatile.Write(ref _isRunning, false);

            try
            {
                using var stopTimeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                stopTimeoutCts.CancelAfter(TimeSpan.FromSeconds(5));
                await app.StopAsync(stopTimeoutCts.Token);
            }
            finally
            {
                await app.DisposeAsync();
            }

            if (_shutdownMonitorTask is not null)
            {
                try
                {
                    await _shutdownMonitorTask;
                }
                catch
                {
                    // Ignore shutdown observer exceptions.
                }

                _shutdownMonitorTask = null;
            }

            StatusChanged?.Invoke(false);
            LogMessage?.Invoke("Server stopped.");
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await StopAsync();
        _lifecycleLock.Dispose();
    }

    private WebApplication BuildWebApplication()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = Array.Empty<string>(),
            ContentRootPath = AppContext.BaseDirectory
        });

        builder.Logging.ClearProviders();

        builder.WebHost.ConfigureKestrel(options =>
        {
            options.ListenAnyIP(Port);
            options.Limits.MaxRequestBodySize = MaxTransferBodyBytes;
            options.Limits.MaxRequestBufferSize = 4 * 1024 * 1024;
            options.Limits.MaxResponseBufferSize = 4 * 1024 * 1024;
            options.Limits.MinRequestBodyDataRate = null;
            options.Limits.MinResponseDataRate = null;
            options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(10);
        });

        builder.Services.Configure<FormOptions>(options =>
        {
            options.MultipartBodyLengthLimit = MaxTransferBodyBytes;
            options.ValueLengthLimit = int.MaxValue;
            options.MultipartHeadersLengthLimit = int.MaxValue;
        });

        builder.Services.AddSingleton(_sharedFolderService);

        WebApplication app = builder.Build();
        app.MapFileTransferRoutes();
        return app;
    }

    private async Task MonitorHostLifetimeAsync(WebApplication app)
    {
        try
        {
            await app.WaitForShutdownAsync();
        }
        catch
        {
            // Ignore errors during host shutdown observation.
        }
        finally
        {
            if (ReferenceEquals(_app, app) && Volatile.Read(ref _isRunning))
            {
                Volatile.Write(ref _isRunning, false);
                StatusChanged?.Invoke(false);
            }
        }
    }
}
