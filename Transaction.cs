public class Transaction
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal Fee { get; set; }
    public DateTime Timestamp { get; set; }
    public byte[] Signature { get; set; } = Array.Empty<byte>();
    public byte[]? PublicKey { get; set; }

    public bool IsCoinbase {get; set;} = false;
 
    public Transaction(string from, string to, decimal amount, byte[]? publicKey, decimal fee = 0)
    {
        Id = Guid.NewGuid().ToString();
        From = from;
        To = to;
        Amount = amount;
        Fee = fee;
        PublicKey = publicKey;
        Timestamp = DateTime.UtcNow;
        IsCoinbase = false;
    }

    public static Transaction CreateCoinbaseTransaction(string to, decimal amount)
    {
        var transaction = new Transaction("COINBASE", to, amount, null);
        transaction.IsCoinbase = true;
        return transaction;
    }


    public string ToRowString()
    {
        return $"{Id}|{From}|{To}|{Amount}|{Fee}|{Timestamp}";
    }

    public override string ToString()
    {
        return $"{Id}: {From} -> {To}, Amount: {Amount}, Fee: {Fee}, Timestamp: {Timestamp}";
    }

    public byte[] GetDataToSign()
    {
        string data = $"{From}|{To}|{Amount}|{Fee}|{Timestamp}|{Id}";
        return System.Text.Encoding.UTF8.GetBytes(data);
    }
}
