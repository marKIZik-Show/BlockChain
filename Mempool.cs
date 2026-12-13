public class Mempool
{
    private readonly List<Transaction> _transactions;
    private readonly TransactionService _transactionService;

    public Mempool(TransactionService transactionService)
    {
        _transactions = new List<Transaction>();
        _transactionService = transactionService;
    }

    public int Count => _transactions.Count;

    public IReadOnlyList<Transaction> Transactions => _transactions.AsReadOnly();


    public (bool isValid, string errorMessage) AddTransaction(Transaction transaction)
    {
        var (isValid, errorMessage) = _transactionService.ValidateTransaction(transaction);
        if (!isValid)
        {
            return (false, errorMessage);
        }
        if (_transactions.Any(t => t.Id == transaction.Id))
        {
            return (false, "Transaction already exists in the mempool.");
        }

        _transactions.Add(transaction);
        return (true, "Transaction added successfully.");
    }
    public List<Transaction> PeekTransactions(int count)
    {
        if (count <= 0 || _transactions.Count == 0)
        {
            return new List<Transaction>();
        }
        return _transactions
            .OrderByDescending(transaction => transaction.Fee)
            .Take(count)
            .ToList();
    }

    public void RemoveTransactions(List<Transaction> transactionsToRemove)
    {
        var idsToRemove = new HashSet<string>(transactionsToRemove.Select(t => t.Id));
        _transactions.RemoveAll(t => idsToRemove.Contains(t.Id));
    }

    private void RevalidateMempool()
    {
        var validTransactions = new List<Transaction>();
        foreach (var transaction in _transactions)
        {
            var validationResult = _transactionService.ValidateTransaction(transaction);
            if (validationResult.IsValid)
            {
                validTransactions.Add(transaction);
            }
        }
        RemoveTransactions(validTransactions);

    }
}