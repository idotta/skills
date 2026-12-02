#if UIDRIVER
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using CdpServer = Avalonia.Diagnostics.Cdp.CdpServer;
using CdpSession = Avalonia.Diagnostics.Cdp.CdpSession;

namespace App.Host.Services;

internal sealed class DevToolsSwitch : IAsyncDisposable
{
    private readonly WebApplication _server;
    private readonly string _portFile;

    private DevToolsSwitch(WebApplication server, string portFile)
    {
        _server = server;
        _portFile = portFile;
    }

    // Hold the instance lease before starting. Dispose the driver before releasing that lease.
    public static async Task<DevToolsSwitch?> StartIfEnabledAsync(DevInstance instance, IReadOnlyList<string> args, CancellationToken ct = default)
    {
        int? port = RequestedPort(args);
        if (port is null)
        {
            return null;
        }
        if (!instance.IsSynthetic)
        {
            throw new InvalidOperationException("The UI driver requires a synthetic instance.");
        }

        // The package exposes CDP sessions independently of its HttpListener. Own the socket here so
        // the OS picks an available port atomically and the interface can be verified before discovery.
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = [] });
        builder.Configuration.Sources.Clear();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, port.Value));
        var server = builder.Build();
        try
        {
            CdpServer.EnsureInitialized();
            server.UseWebSockets();
            server.Run(DispatchAsync);
            await server.StartAsync(ct).ConfigureAwait(false);
            var address = new Uri(server.Urls.Single());
            if (address.Scheme != Uri.UriSchemeHttp || address.Host != IPAddress.Loopback.ToString())
            {
                throw new InvalidOperationException("The UI driver must bind only to IPv4 loopback.");
            }
            string temp = instance.DriverPortFile + ".tmp";
            await File.WriteAllTextAsync(temp, address.Port.ToString(CultureInfo.InvariantCulture), ct).ConfigureAwait(false);
            File.Move(temp, instance.DriverPortFile, overwrite: true);
            return new DevToolsSwitch(server, instance.DriverPortFile);
        }
        catch
        {
            await server.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static int? RequestedPort(IReadOnlyList<string> args)
    {
        int? port = null;
        foreach (string arg in args)
        {
            bool useFreePort = arg.Equals("--ui-driver", StringComparison.OrdinalIgnoreCase);
            if (!useFreePort && !arg.StartsWith("--ui-driver=", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (port is not null)
            {
                throw new ArgumentException("Specify one UI driver option.", nameof(args));
            }
            if (useFreePort)
            {
                port = 0;
                continue;
            }
            if (!int.TryParse(arg.AsSpan("--ui-driver=".Length), NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) ||
                parsed is < 1024 or > 65535)
            {
                throw new ArgumentException("Specify a port between 1024 and 65535.", nameof(args));
            }
            port = parsed;
        }
        if (port is not null)
        {
            return port;
        }
        return Environment.GetEnvironmentVariable("APP_UIDRIVER") switch
        {
            "1" => 0,
            null or "0" => null,
            _ => throw new InvalidOperationException("APP_UIDRIVER must be 0 or 1."),
        };
    }

    private static async Task DispatchAsync(HttpContext context)
    {
        if (!string.Equals(context.Request.Host.Host, "127.0.0.1", StringComparison.Ordinal) ||
            context.Request.Headers.ContainsKey("Origin") || !HttpMethods.IsGet(context.Request.Method))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        string path = context.Request.Path.Value ?? string.Empty;
        if (path == "/json")
        {
            int port = context.Connection.LocalPort;
            JsonArray pages = await Dispatcher.UIThread.InvokeAsync(() => GetPages(port));
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(pages.ToJsonString(), context.RequestAborted).ConfigureAwait(false);
            return;
        }

        const string prefix = "/devtools/page/";
        if (!path.StartsWith(prefix, StringComparison.Ordinal) || !context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        string id = path[prefix.Length..];
        Window? window = await Dispatcher.UIThread.InvokeAsync(() => Windows().FirstOrDefault(
            item => string.Equals(CdpServer.GetOrCreateTarget(item).Id, id, StringComparison.Ordinal)));
        if (window is null)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        using var socket = await context.WebSockets.AcceptWebSocketAsync().ConfigureAwait(false);
        using CdpSession session = await Dispatcher.UIThread.InvokeAsync(() => new CdpSession(socket, window));
        CdpServer.AddSession(session);
        try
        {
            await session.StartAsync().ConfigureAwait(false);
        }
        finally
        {
            CdpServer.RemoveSession(session);
        }
    }

    private static JsonArray GetPages(int port)
    {
        var pages = new JsonArray();
        foreach (Window window in Windows())
        {
            string id = CdpServer.GetOrCreateTarget(window).Id;
            pages.Add(new JsonObject
            {
                ["id"] = id,
                ["type"] = "page",
                ["title"] = window.Title,
                ["webSocketDebuggerUrl"] = FormattableString.Invariant($"ws://127.0.0.1:{port}/devtools/page/{id}"),
            });
        }
        return pages;
    }

    private static IReadOnlyList<Window> Windows() =>
        Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop ? desktop.Windows : [];

    public async ValueTask DisposeAsync()
    {
        try
        {
            File.Delete(_portFile);
        }
        finally
        {
            await _server.DisposeAsync().ConfigureAwait(false);
        }
    }
}
#endif
