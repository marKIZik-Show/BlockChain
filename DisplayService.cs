public class DisplayService{


        // public void DisplayChain(MyBlockChain blockchain){
    //     foreach(var block in blockchain.Chain)
    //     {
    //         Console.WriteLine($"Index: {block.Index}");
    //         Console.WriteLine($"Timestamp: {block.Timestamp}");
    //         Console.WriteLine($"Transactions: {block.Transactions.Count}");
    //         foreach(var tx in block.Transactions)
    //         {
    //             Console.WriteLine($"  Transaction ID: {tx.Id}");
    //             Console.WriteLine($"  From: {tx.From}");
    //             Console.WriteLine($"  To: {tx.To}");
    //             Console.WriteLine($"  Amount: {tx.Amount}");
    //             Console.WriteLine($"  Fee: {tx.Fee}");
    //             Console.WriteLine($"  Timestamp: {tx.Timestamp}");
    //             var signature = tx.Signature is { Length: > 0 }
    //                 ? Convert.ToBase64String(tx.Signature)
    //                 : "None";
    //             var publicKey = tx.PublicKey is { Length: > 0 }
    //                 ? Convert.ToBase64String(tx.PublicKey)
    //                 : "None";
    //             Console.WriteLine($"  Signature: {signature}");
    //             Console.WriteLine($"  Public Key: {publicKey}");
    //         }
    //         Console.WriteLine($"Previous Hash: {block.PreviousHash}");
    //         Console.WriteLine($"Nonce: {block.Nonce}");
    //         Console.WriteLine($"Hash: {block.Hash}");
    //         Console.WriteLine($"Mining Duration: {block.MiningDuration}");
    //         Console.WriteLine(new string('-', 50));
    //     }
    // }
    public void DisplayChain(MyBlockChain blockchain){
        foreach(var block in blockchain.Chain)
        {
            Console.WriteLine(
                $"Block #{block.Index} | {block.Timestamp:yyyy-MM-dd HH:mm:ss} | " +
                $"Transactions: {block.Transactions.Count} | Prev: {Shorten(block.PreviousHash, 10)} | " +
                $"Nonce: {block.Nonce} | Hash: {Shorten(block.Hash, 10)} | " +
                $"Mining: {block.MiningDuration} ms");
            foreach(var tx in block.Transactions)
            {
                Console.WriteLine($"  {FormatTransaction(tx)}");
            }
            Console.WriteLine();
        }
    }

    public void DisplayMempool(Mempool mempool){
        Console.WriteLine($"Mempool Transactions Count: {mempool.Count}");
        foreach(var tx in mempool.Transactions)
        {
            Console.WriteLine($"  {FormatTransaction(tx)}");
        }
    }

    private static string FormatTransaction(Transaction transaction)
    {
        return $"TX {Shorten(transaction.Id, 8)} | " +
            $"{Shorten(transaction.From, 12)} -> {Shorten(transaction.To, 12)} | " +
            $"Amount: {transaction.Amount} | Fee: {transaction.Fee}";
    }

    private static string Shorten(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : $"{value[..maxLength]}...";
    }
}