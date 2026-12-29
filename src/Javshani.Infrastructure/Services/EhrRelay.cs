namespace Javshani.Infrastructure.Services;

using System.Net;
using System.Net.Sockets;

/// <summary>
/// EHR სერვისთან TCP კავშირი შუამავლის გავლით. TLS მაინც ServiceUrl-ის სახელს ამოწმებს,
/// ამიტომ სხვა სერვერი სამინისტროს სერვისის ნაცვლად ვერ გვიპასუხებს.
/// </summary>
internal static class EhrRelay
{
    public static DnsEndPoint Parse(string relay)
        => Uri.TryCreate($"tcp://{relay.Trim()}", UriKind.Absolute, out var uri) && uri.Host.Length > 0 && uri.Port > 0
            ? new DnsEndPoint(uri.Host, uri.Port)
            : throw new InvalidOperationException("Ehr:Relay must be host:port");

    public static async ValueTask<Stream> ConnectAsync(
        DnsEndPoint relay, SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        // შუამავალთან დაუშიფრავი მოთხოვნა არასოდეს უნდა წავიდეს.
        if (context.InitialRequestMessage.RequestUri?.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("The EHR relay requires an https service URL");

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(relay, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
