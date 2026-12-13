public class BalanceService
{


    public decimal GetBalance(string address, List<Block> blockchain)
    {
        decimal balance = 0;

        foreach (var block in blockchain)
        {
            foreach (var transaction in block.Transactions)
            {
                if (transaction.To == address)
                {
                    balance += transaction.Amount;
                }
                if (transaction.From == address)
                {
                    balance -= transaction.Amount + transaction.Fee;
                }
            }
        }

        return balance;
    }
    public bool HasSufficientBalance(
        string address,
        decimal amount,
        List<Block> blockchain,
        List<Transaction>? pendingTransactions = null,
        string? transactionId = null)
    {
        decimal balance = GetBalance(address, blockchain);

        if (pendingTransactions != null)
        {
            foreach (var transaction in pendingTransactions)
            {
                if (transaction.From == address &&
                    !string.Equals(transaction.Id, transactionId, StringComparison.Ordinal))
                {
                    balance -= transaction.Amount + transaction.Fee;
                }
            }
        }

        return balance >= amount;
    }
   
}