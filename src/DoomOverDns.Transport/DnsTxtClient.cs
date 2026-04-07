using System.Buffers.Binary;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace DoomOverDns.Transport;

public sealed class DnsTxtClient
{
    private const ushort RecordTypeTxt = 16;
    private const ushort RecordClassIn = 1;
    private const ushort ResponseCodeMask = 0x000F;

    public async Task<string> ResolveTxtAsync(string name, IPAddress? server = null, CancellationToken cancellationToken = default)
    {
        var resolver = server ?? GetDefaultDnsServer();
        var endpoint = new IPEndPoint(resolver, 53);
        var requestId = (ushort)Random.Shared.Next(1, ushort.MaxValue);
        var request = BuildRequest(name, requestId);

        using var udpClient = new UdpClient(endpoint.AddressFamily);
        udpClient.Client.ReceiveTimeout = 5000;
        await udpClient.SendAsync(request, request.Length, endpoint);

        using var registration = cancellationToken.Register(() => udpClient.Dispose());
        UdpReceiveResult response;
        try
        {
            response = await udpClient.ReceiveAsync();
        }
        catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }

        return ParseTxtResponse(response.Buffer, requestId);
    }

    public static IPAddress? TryParseServer(string? server)
    {
        if (string.IsNullOrWhiteSpace(server))
        {
            return null;
        }

        return IPAddress.TryParse(server, out var address) ? address : null;
    }

    public static IPAddress GetDefaultDnsServer()
    {
        foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (networkInterface.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }

            var properties = networkInterface.GetIPProperties();
            foreach (var address in properties.DnsAddresses)
            {
                if (address.AddressFamily is AddressFamily.InterNetwork or AddressFamily.InterNetworkV6)
                {
                    return address;
                }
            }
        }

        return IPAddress.Parse("1.1.1.1");
    }

    private static byte[] BuildRequest(string name, ushort requestId)
    {
        using var stream = new MemoryStream();
        Span<byte> header = stackalloc byte[12];
        BinaryPrimitives.WriteUInt16BigEndian(header[..2], requestId);
        BinaryPrimitives.WriteUInt16BigEndian(header[2..4], 0x0100);
        BinaryPrimitives.WriteUInt16BigEndian(header[4..6], 1);
        stream.Write(header);

        foreach (var label in name.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (label.Length > 63)
            {
                throw new InvalidOperationException($"DNS label '{label}' is too long.");
            }

            stream.WriteByte((byte)label.Length);
            stream.Write(Encoding.ASCII.GetBytes(label));
        }

        stream.WriteByte(0);
        Span<byte> questionFooter = stackalloc byte[4];
        BinaryPrimitives.WriteUInt16BigEndian(questionFooter[..2], RecordTypeTxt);
        BinaryPrimitives.WriteUInt16BigEndian(questionFooter[2..4], RecordClassIn);
        stream.Write(questionFooter);
        return stream.ToArray();
    }

    private static string ParseTxtResponse(byte[] message, ushort expectedRequestId)
    {
        if (message.Length < 12)
        {
            throw new InvalidOperationException("The DNS response was truncated.");
        }

        var requestId = BinaryPrimitives.ReadUInt16BigEndian(message.AsSpan(0, 2));
        if (requestId != expectedRequestId)
        {
            throw new InvalidOperationException("The DNS response did not match the request ID.");
        }

        var flags = BinaryPrimitives.ReadUInt16BigEndian(message.AsSpan(2, 2));
        var responseCode = flags & ResponseCodeMask;
        if (responseCode != 0)
        {
            throw new InvalidOperationException($"The DNS server returned response code {responseCode}.");
        }

        var questionCount = BinaryPrimitives.ReadUInt16BigEndian(message.AsSpan(4, 2));
        var answerCount = BinaryPrimitives.ReadUInt16BigEndian(message.AsSpan(6, 2));

        var offset = 12;
        for (var i = 0; i < questionCount; i++)
        {
            offset = SkipName(message, offset);
            offset += 4;
        }

        var segments = new List<string>();
        for (var i = 0; i < answerCount; i++)
        {
            offset = SkipName(message, offset);
            var recordType = BinaryPrimitives.ReadUInt16BigEndian(message.AsSpan(offset, 2));
            var recordClass = BinaryPrimitives.ReadUInt16BigEndian(message.AsSpan(offset + 2, 2));
            offset += 8; // type + class + ttl
            var recordLength = BinaryPrimitives.ReadUInt16BigEndian(message.AsSpan(offset, 2));
            offset += 2;

            if (recordType == RecordTypeTxt && recordClass == RecordClassIn)
            {
                var recordEnd = offset + recordLength;
                while (offset < recordEnd)
                {
                    var segmentLength = message[offset++];
                    segments.Add(Encoding.UTF8.GetString(message, offset, segmentLength));
                    offset += segmentLength;
                }
            }
            else
            {
                offset += recordLength;
            }
        }

        if (segments.Count == 0)
        {
            throw new InvalidOperationException("No TXT records were returned for the requested name.");
        }

        return string.Concat(segments);
    }

    private static int SkipName(byte[] message, int offset)
    {
        while (offset < message.Length)
        {
            var length = message[offset++];
            if (length == 0)
            {
                return offset;
            }

            if ((length & 0xC0) == 0xC0)
            {
                return offset + 1;
            }

            offset += length;
        }

        throw new InvalidOperationException("The DNS name was malformed.");
    }
}
