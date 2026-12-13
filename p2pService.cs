using System.Net;
using System.Net.Sockets;
using System.Text.Json;

public class p2pService
{
    private readonly MyBlockChain _blockChain;
    private readonly TcpListener _listener;
    private readonly List<(string ipAddress, int port)> _peers = new List<(string, int)>();
    public event Action? StateChanged;

    public p2pService(MyBlockChain blockChainService, int port)
    {
        _blockChain = blockChainService;
        _listener = new TcpListener(IPAddress.Any, port);
        _peers = new List<(string, int)>();

    }
 public void AddPeer(string ipAddress, int port)
{
    if (!_peers.Contains((ipAddress, port)))
    {
        _peers.Add((ipAddress, port));
    }
}
    public List<Peer> GetPeers()
{
    return _peers.Select(p => new Peer
    {
        IpAddress = p.ipAddress,
        Port = p.port
    }).ToList();
}

    public async Task SendBlockAsync(Block block, string ipAddress, int port)
    {
        try
        {
            using (var client = new TcpClient())
            {
                await client.ConnectAsync(ipAddress, port);
                using (var networkStream = client.GetStream())
                {
                    var blockData = System.Text.Json.JsonSerializer.Serialize(block);
                    var blockBytes = System.Text.Encoding.UTF8.GetBytes(blockData);
                    await networkStream.WriteAsync(blockBytes, 0, blockBytes.Length);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error sending block: {ex.Message}");
        }
    }

    public async Task ListenForBlocksAsync()
    {
        _listener.Start();
        Console.WriteLine("Listening for peer messages...");
        while (true)
        {
            using var client = await _listener.AcceptTcpClientAsync();
      
            try
            {
                using var stream = new StreamReader(client.GetStream());
                var jsonData = await stream.ReadToEndAsync();
                if (string.IsNullOrWhiteSpace(jsonData))
                {
                    continue;
                }

                var message = JsonSerializer.Deserialize<NetworkMessage>(jsonData);
                if (message != null)
                {
                    var res = ProcessMessage(message);
                    if (res != null)
                    {
                        var writer = new StreamWriter(client.GetStream());
                        await writer.WriteAsync(JsonSerializer.Serialize(res));
                        await writer.FlushAsync();
                    }
                }
            }
            catch (JsonException exception)
            {
                Console.WriteLine($"Invalid peer message: {exception.Message}");
            }
        }
    }

    private NetworkMessage? ProcessMessage(NetworkMessage message)
    {


        switch (message.Type)
        {
            case "Block":
                var block = message.Data.Deserialize<Block>();
                if (block != null)
                {
                    lock (_blockChain)
                    {
                  if (_blockChain.TryAddBlock(block))
{
    _blockChain.RestoreMempool(
        _blockChain.Mempool.Transactions.ToList());

    StateChanged?.Invoke();

    Console.WriteLine($"Accepted block {block.Index}.");
}
                        else
                        {
                            Console.WriteLine($"Rejected block {block.Index}: it does not extend the local chain.");
                        }
                    }
                }
                break;
            case "GET_CHAIN":
                return new NetworkMessage()
                {
                    Type = "CHAIN",
                    Data = JsonSerializer.SerializeToNode(new { Chain = _blockChain.Chain })!.AsObject()
                };
            case "CHAIN":
                var chainData = message.Data.Deserialize<Block>();
                if (chainData != null)
                {
                    lock (_blockChain)
                    {
                        _blockChain.TryReplaceChain(new List<Block> { chainData });
                    }
                }
                break;


            default:
                Console.WriteLine($"Unknown message type: {message.Type}");
                break;
        }
        return null;

    }

    public async Task<NetworkMessage?> SendMessageAsync<T>(string type, T data, string ipAddress, int port)
    {
        var message = new NetworkMessage
        {
            Type = type,
            Data = JsonSerializer.SerializeToNode(data)!.AsObject()
        };
        var jsonMessage = JsonSerializer.Serialize(message);
        var bytes = System.Text.Encoding.UTF8.GetBytes(jsonMessage);
        using (var client = new TcpClient())
        {
            try
            {
                await client.ConnectAsync(ipAddress, port);
                NetworkStream stream = client.GetStream();
                await stream.WriteAsync(bytes, 0, bytes.Length);
                client.Client.Shutdown(SocketShutdown.Send);
                using (var networkStream = new StreamReader(stream))
                {
                    var responseJson = await networkStream.ReadToEndAsync();
                    if (!string.IsNullOrWhiteSpace(responseJson))
                    {
                        var responseMessage = JsonSerializer.Deserialize<NetworkMessage>(responseJson);
                        if (responseMessage != null)
                        {
                            return responseMessage;
                        }
                    }
                }
            }
            catch (SocketException exception)
            {
                Console.WriteLine($"Could not connect to peer {ipAddress}:{port}: {exception.Message}");
            }
            return null;
        }

    }
    public async Task SendBroadcastAsync<T>(string type, T data)
    {
        foreach (var (ipAddress, port) in _peers)
        {
            try
            {
                await SendMessageAsync(type, data, ipAddress, port);
            }
            catch (SocketException exception)
            {
                Console.WriteLine($"Could not connect to peer {ipAddress}:{port}: {exception.Message}");
            }
        }
    }
    public async Task SyncChainAsync()
    {
        foreach (var peer in _peers)
        {
            var response = await SendMessageAsync("GET_CHAIN", new { }, peer.ipAddress, peer.port);
            if (response != null && response.Type == "CHAIN")
            {
                var chainData = response.Data.Deserialize<Block>();
                if (chainData != null)
                {
                    lock (_blockChain)
                    {
                        _blockChain.TryReplaceChain(new List<Block> { chainData });
                    }
                }
            }
        }
    }

}
