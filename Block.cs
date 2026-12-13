
public class Block
{
    public int Index { get; set; }
    public DateTime Timestamp { get; set; }
    public List<Transaction> Transactions { get; set; } = new List<Transaction>();

    public string PreviousHash { get; set; } = string.Empty;
    public long Nonce { get; set; } = 0;
    public string Hash { get; set; } = string.Empty;
    public int MiningDuration { get; set; } = 0;
    public int Difficulty { get; set; } = 1;
}