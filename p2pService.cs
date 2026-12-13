
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

public class p2pService
{
    private readonly MyBlockChain _blockChain;
    private readonly TcpListener _listener;
    private readonly int _port;

    private readonly List<Peer> _peers = new();
    private readonly TransactionService _transactionService = new();

    public event Action? StateChanged;

    public p2pService(MyBlockChain blockChainService, int port)
    {
        _blockChain = blockChainService;
        _port = port;

        _listener = new TcpListener(IPAddress.Any, port);
    }

    public void AddPeer(string ipAddress, int port)
    {
        if (!IPAddress.TryParse(ipAddress, out var ip))
            return;

        if (port < 1 || port > 65535)
            return;

        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();

        ipAddress = ip.ToString();

        bool isLocal = IPAddress.IsLoopback(ip) ||
            Dns.GetHostAddresses(Dns.GetHostName())
                .Any(address => address.Equals(ip));

        if (isLocal && port == _port)
            return;

        lock (_blockChain)
        {
            if (_peers.Any(p =>
                p.IpAddress == ipAddress &&
                p.Port == port))
            {
                return;
            }

            _peers.Add(new Peer
            {
                IpAddress = ipAddress,
                Port = port
            });

            StateChanged?.Invoke();

            Console.WriteLine(
                $"Peer added: {ipAddress}:{port}");
        }
    }

    public List<Peer> GetPeers()
    {
        lock (_blockChain)
        {
            return _peers.Select(p => new Peer
            {
                IpAddress = p.IpAddress,
                Port = p.Port
            }).ToList();
        }
    }

    public void DisplayPeers()
    {
        var peers = GetPeers();

        Console.WriteLine($"Known peers: {peers.Count}");

        foreach (var peer in peers)
        {
            Console.WriteLine(
                $"{peer.IpAddress}:{peer.Port}");
        }
    }

    private NetworkMessage CreateMessage<T>(
        string type, T data)
    {
        return new NetworkMessage
        {
            Type = type,
            Data = JsonSerializer
                .SerializeToNode(data)!.AsObject()
        };
    }

    public async Task ListenForBlocksAsync()
    {
        _listener.Start();

        Console.WriteLine($"Listening on port {_port}");

        while (true)
        {
            var client = await _listener.AcceptTcpClientAsync();

            _ = HandleClientAsync(client);
        }
    }

    private async Task HandleClientAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                using var timeout =
                    new CancellationTokenSource(
                        TimeSpan.FromSeconds(10));

                var remote = client.Client.RemoteEndPoint
                    as IPEndPoint;

                using var stream = client.GetStream();
                using var reader = new StreamReader(stream);

                var json = await reader.ReadToEndAsync()
                    .WaitAsync(timeout.Token);

                if (string.IsNullOrWhiteSpace(json))
                    return;

                var message =
                    JsonSerializer.Deserialize<NetworkMessage>(json);

                if (message == null)
                    return;

                var response = ProcessMessage(
                    message,
                    remote?.Address.ToString() ?? "");

                if (response != null)
                {
                    var bytes = Encoding.UTF8.GetBytes(
                        JsonSerializer.Serialize(response));

                    await stream.WriteAsync(
                        bytes.AsMemory(), timeout.Token);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Peer message error: {ex.Message}");
            }
        }
    }

    private NetworkMessage? ProcessMessage(
        NetworkMessage message, string remoteIp)
    {
        switch (message.Type)
        {
            case "HELLO":
            {
                int port = message.Data["Port"]!
                    .GetValue<int>();

                AddPeer(remoteIp, port);

                return CreateMessage("PEERS", new
                {
                    Peers = GetPeers()
                });
            }

            case "GET_PEERS":
            {
                return CreateMessage("PEERS", new
                {
                    Peers = GetPeers()
                });
            }

            case "GET_CHAIN":
            {
                lock (_blockChain)
                {
                    return CreateMessage("CHAIN", new
                    {
                        Chain = _blockChain.Chain
                    });
                }
            }

            case "GET_MEMPOOL":
            {
                lock (_blockChain)
                {
                    return CreateMessage("MEMPOOL", new
                    {
                        Transactions = _blockChain
                            .Mempool.Transactions.ToList()
                    });
                }
            }

            case "Block":
            {
                var block = message.Data.Deserialize<Block>();

                if (block == null)
                    break;

                bool accepted;
                bool needSync;

                lock (_blockChain)
                {
                    if (_blockChain.Chain.Any(
                        b => b.Hash == block.Hash))
                    {
                        break;
                    }

                    accepted = _blockChain.TryAddBlock(block);

                    needSync = !accepted &&
                        block.Index >=
                        _blockChain.Chain.Last().Index;

                    if (accepted)
                    {
                        _blockChain.RestoreMempool(
                            _blockChain.Mempool
                                .Transactions.ToList());

                        StateChanged?.Invoke();

                        Console.WriteLine(
                            $"Accepted block {block.Index}");
                    }
                }

                if (accepted)
                {
                    _ = SendBroadcastAsync("Block", block);
                }
                else if (needSync)
                {
                    _ = SyncChainAsync();
                }

                break;
            }

            case "Transaction":
            {
                var transaction =
                    message.Data.Deserialize<Transaction>();

                if (transaction == null)
                    break;

                if (TryAcceptTransaction(transaction))
                {
                    Console.WriteLine(
                        $"Received transaction: {transaction.Id}");

                    _ = SendBroadcastAsync(
                        "Transaction", transaction);
                }

                break;
            }

            default:
            {
                Console.WriteLine(
                    $"Unknown message: {message.Type}");

                break;
            }
        }

        return null;
    }

    private bool TryAcceptTransaction(Transaction transaction)
    {
        lock (_blockChain)
        {
            if (transaction.IsCoinbase)
                return false;

            if (_blockChain.Mempool.Transactions
                .Any(t => t.Id == transaction.Id))
            {
                return false;
            }

            if (_blockChain.Chain
                .SelectMany(b => b.Transactions)
                .Any(t => t.Id == transaction.Id))
            {
                return false;
            }

            var validation =
                _transactionService.ValidateBalance(
                    transaction,
                    _blockChain.Chain,
                    _blockChain.Mempool
                        .Transactions.ToList());

            if (!validation.IsValid)
                return false;

            var result = _blockChain.Mempool
                .AddTransaction(transaction);

            if (!result.isValid)
                return false;

            StateChanged?.Invoke();

            return true;
        }
    }

    public async Task<NetworkMessage?> SendMessageAsync<T>(
        string type, T data, string ipAddress, int port)
    {
        try
        {
            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(3));

            using var client = new TcpClient();

            await client.ConnectAsync(
                ipAddress, port, timeout.Token);

            using var stream = client.GetStream();

            var message = CreateMessage(type, data);

            var bytes = Encoding.UTF8.GetBytes(
                JsonSerializer.Serialize(message));

            await stream.WriteAsync(
                bytes.AsMemory(), timeout.Token);

            client.Client.Shutdown(SocketShutdown.Send);

            using var reader = new StreamReader(stream);

            var response = await reader.ReadToEndAsync()
                .WaitAsync(timeout.Token);

            if (string.IsNullOrWhiteSpace(response))
                return null;

            return JsonSerializer
                .Deserialize<NetworkMessage>(response);
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Peer {ipAddress}:{port}: {ex.Message}");

            return null;
        }
    }

    public async Task SendBroadcastAsync<T>(
        string type, T data)
    {
        var peers = GetPeers();

        await Task.WhenAll(peers.Select(peer =>
            SendMessageAsync(
                type,
                data,
                peer.IpAddress,
                peer.Port)));
    }

    public async Task SendBlockAsync(
        Block block, string ipAddress, int port)
    {
        await SendMessageAsync(
            "Block", block, ipAddress, port);
    }

    public async Task DiscoverPeersAsync()
    {
        var visited = new HashSet<string>();

        while (true)
        {
            var peer = GetPeers().FirstOrDefault(p =>
                !visited.Contains($"{p.IpAddress}:{p.Port}"));

            if (peer == null)
                break;

            visited.Add($"{peer.IpAddress}:{peer.Port}");

            var response = await SendMessageAsync(
                "HELLO",
                new { Port = _port },
                peer.IpAddress,
                peer.Port);

            if (response?.Type != "PEERS")
                continue;

            var discoveredPeers = response.Data["Peers"]
                ?.Deserialize<List<Peer>>();

            if (discoveredPeers == null)
                continue;

            foreach (var discovered in discoveredPeers)
            {
                AddPeer(
                    discovered.IpAddress,
                    discovered.Port);
            }
        }
    }

    public async Task SyncChainAsync()
    {
        foreach (var peer in GetPeers())
        {
            try
            {
                var response = await SendMessageAsync(
                    "GET_CHAIN",
                    new { },
                    peer.IpAddress,
                    peer.Port);

                if (response?.Type != "CHAIN")
                    continue;

                var chain = response.Data["Chain"]
                    ?.Deserialize<List<Block>>();

                if (chain == null)
                    continue;

                lock (_blockChain)
                {
                    if (_blockChain.TryReplaceChain(chain))
                    {
                        StateChanged?.Invoke();

                        Console.WriteLine(
                            $"Chain synchronized. Blocks: {chain.Count}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Chain sync error: {ex.Message}");
            }
        }
    }

    public async Task SyncMempoolAsync()
    {
        foreach (var peer in GetPeers())
        {
            try
            {
                var response = await SendMessageAsync(
                    "GET_MEMPOOL",
                    new { },
                    peer.IpAddress,
                    peer.Port);

                if (response?.Type != "MEMPOOL")
                    continue;

                var transactions =
                    response.Data["Transactions"]
                        ?.Deserialize<List<Transaction>>();

                if (transactions == null)
                    continue;

                foreach (var transaction in transactions)
                {
                    TryAcceptTransaction(transaction);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Mempool sync error: {ex.Message}");
            }
        }
    }

    public async Task ConnectToNetworkAsync()
    {
        await DiscoverPeersAsync();

        await SyncChainAsync();

        await SyncMempoolAsync();

        Console.WriteLine("Network synchronization completed.");
    }
}
