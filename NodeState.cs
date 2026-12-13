public class NodeState
{
    public List<Block> Blockchain { get; set; } = new();

    public List<Transaction> Mempool { get; set; } = new();

    public List<Wallet> Wallets { get; set; } = new();

    public string? ActiveWalletAddress { get; set; }

    public List<Peer> Peers { get; set; } = new();

    public int Difficulty { get; set; } = 1;
    
}

public class Peer
{
    public string IpAddress { get; set; } = "";
    public int Port { get; set; }
}