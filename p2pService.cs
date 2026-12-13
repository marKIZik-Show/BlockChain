using System.Net;
using System.Net.Sockets;
using System.Text.Json;

public class p2pService
{
    private readonly MyBlockChain _blockChain;
    private readonly TcpListener _listener;
    private readonly List<(string ipAddress, int port)> _peers = new List<(string, int)>();

    public p2pService(MyBlockChain blockChainService, int port)
    {
        _blockChain = blockChainService;
        _listener = new TcpListener(IPAddress.Any, port);
        _peers = new List<(string, int)>();
       
    }
    public void AddPeer(string ipAddress, int port)
    {
   
            _peers.Add((ipAddress, port));
        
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
                    ProcessMessage(message);
                }
            }
            catch (JsonException exception)
            {
                Console.WriteLine($"Invalid peer message: {exception.Message}");
            }
        }
    }

    private void ProcessMessage(NetworkMessage message)
    {
        if (message.Type is "Block" or "NewBlock")
        {
            var block = message.Data.Deserialize<Block>();
            if (block != null)
            {
                lock(_blockChain)
                {
                    if (_blockChain.TryAddBlock(block))
                    {
                        Console.WriteLine($"Accepted block {block.Index}.");
                    }
                    else
                    {
                        Console.WriteLine($"Rejected block {block.Index}: it does not extend the local chain.");
                    }
                }
            }

        }
        else
        {
            Console.WriteLine($"Unknown message type: {message.Type}");
        }
    }

    public async Task SendMessageAsync<T>(string type, T data, string ipAddress, int port)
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
            await client.ConnectAsync(ipAddress, port);
            using (var networkStream = client.GetStream())
            {
                await networkStream.WriteAsync(bytes, 0, bytes.Length);
            }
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
  
}
