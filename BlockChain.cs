

using System.Numerics;

public class MyBlockChain
{
    public List<Block> Chain { get; set; } = new();
    private readonly HashingService _hashingService = new();

    public int Difficulty { get; private set; } = 1;

    private readonly decimal TargetBlockTime = 2;

    private readonly int AdjustmentInterval = 1;

    private readonly MiningService _miningService;
    private readonly BalanceService _balanceService;

    private readonly TransactionService _transactionService;

    public Mempool Mempool { get; private set; }

    private readonly int _maxTransactionsPerBlock = 5;

    private readonly decimal _miningReward = 10;


    public MyBlockChain(int difficulty)
    {
        Chain = new List<Block>();
        this.Difficulty = difficulty;
        _hashingService = new HashingService();
        _miningService = new MiningService();
        _balanceService = new BalanceService();
        _transactionService = new TransactionService();
        Mempool = new Mempool(_transactionService);
        AddGenesisBlock();
    }

    private void AddGenesisBlock()
    {
        var genesisBlock = new Block
        {
            Index = 0,
            Timestamp = new DateTime(1, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Transactions = new List<Transaction>(),
            PreviousHash = "0",
        };
        _miningService.MineBlock(genesisBlock, Difficulty);
        Chain.Add(genesisBlock);
    }


    public Block AddBlock(List<Transaction> transactions, string minerAddress, List<Transaction>? pendingTransactions = null)
    {
        foreach (var transaction in transactions)
        {
            if (transaction.IsCoinbase)
            {
                continue;
            }
            var isValid = _transactionService.ValidateTransaction(transaction);
            if (!isValid.IsValid)
            {
                throw new InvalidOperationException($"Invalid transaction: {isValid.ErrorMessage}");
            }
            var balanceCheck = _transactionService.ValidateBalance(transaction, Chain, pendingTransactions);
            if (!balanceCheck.IsValid)
            {
                throw new InvalidOperationException($"Insufficient balance: {balanceCheck.ErrorMessage}");
            }
        }
        var transactionCopy = new List<Transaction>(transactions);
        if (!transactions.Any(transaction => transaction.IsCoinbase))
        {
            var totalFees = transactions.Sum(transaction => transaction.Fee);
            var coinbaseTransaction = Transaction.CreateCoinbaseTransaction(minerAddress, _miningReward + totalFees);
            transactionCopy.Insert(0, coinbaseTransaction);
        }
        var lastBlock = Chain[Chain.Count - 1];
        var newBlock = new Block
        {
            Index = lastBlock.Index + 1,
            Timestamp = DateTime.Now,
            Transactions = transactionCopy,
            PreviousHash = lastBlock.Hash,
            Difficulty = Difficulty
        };
        _miningService.MineBlock(newBlock, Difficulty);
        Chain.Add(newBlock);
        AdjustDifficulty();
        return newBlock;
    }

    public bool IsChainValid()
    {
        if (Chain.Count == 0)
        {
            return false;
        }

        var genesisBlock = Chain[0];
        if (genesisBlock.Index != 0 ||
            genesisBlock.PreviousHash != "0" ||
            genesisBlock.Hash != _hashingService.ComputeBlockHash(genesisBlock))
        {
            return false;
        }

        for (int i = 1; i < Chain.Count; i++)
        {
            var currentBlock = Chain[i];
            var previousBlock = Chain[i - 1];

            if (currentBlock.Hash != _hashingService.ComputeBlockHash(currentBlock))
            {
                return false;
            }
            if (currentBlock.Index != previousBlock.Index + 1)
            {
                return false;
            }

            if (currentBlock.PreviousHash != previousBlock.Hash)
            {
                return false;
            }
            if (currentBlock.Difficulty <= 0 ||
                currentBlock.Hash.Length < currentBlock.Difficulty ||
                currentBlock.Hash[..currentBlock.Difficulty] != new string('0', currentBlock.Difficulty))
            {
                return false;
            }
        }
        return true;
    }

    private void AdjustDifficulty()
    {
        var recentBlock = Chain.Where(b => b.Index > 0).TakeLast(AdjustmentInterval).ToList();
        if (recentBlock.Count == 0) return;
        var avgTime = recentBlock.Average(b => b.MiningDuration);
        if ((decimal)avgTime < TargetBlockTime)
        {
            Difficulty++;
            Console.WriteLine($"Difficulty increased to {Difficulty}");
        }
        else if ((decimal)avgTime > TargetBlockTime)
        {
            Difficulty = Math.Max(1, Difficulty - 1);
            Console.WriteLine($"Difficulty decreased to {Difficulty}");
        }


    }

    public void FindFirstInvalidBlock()
    {
        for (int i = 1; i < Chain.Count; i++)
        {
            var currentBlock = Chain[i];
            var previousBlock = Chain[i - 1];

            if (currentBlock.Hash != _hashingService.ComputeBlockHash(currentBlock))
            {
                Console.WriteLine($"Hash mismatch found at index: {currentBlock.Index}");
            }
            else if (currentBlock.PreviousHash != previousBlock.Hash)
            {
                Console.WriteLine($"Previous hash mismatch found at index: {currentBlock.Index}");
            }
            else if (currentBlock.Index == 0)
            {
                continue;
            }
            else if (currentBlock.Hash.Substring(0, currentBlock.Difficulty) != new string('0', currentBlock.Difficulty))
            {
                Console.WriteLine($"Invalid hash found at index: {currentBlock.Index}");
            }

        }
    }

    public decimal GetBalance(string address)
    {
        return _balanceService.GetBalance(address, Chain);
    }
    public Block MineBlock(string minerAddress)
    {
        var pendingTransactions = Mempool.PeekTransactions(_maxTransactionsPerBlock);
        var totalFee = pendingTransactions.Sum(transaction => transaction.Fee);
        var coinbaseTransaction = Transaction.CreateCoinbaseTransaction(
            minerAddress,
            _miningReward + totalFee);
        pendingTransactions.Insert(0, coinbaseTransaction);

        var newBlock = AddBlock(pendingTransactions, minerAddress, Mempool.Transactions.ToList());
        Mempool.RemoveTransactions(pendingTransactions.Where(transaction => !transaction.IsCoinbase).ToList());
        return newBlock;
    }
    private bool ValidateBlock(Block block, List<Block> chain)
    {
        if (chain.Count == 0)
        {
            return false;
        }
        var lastBlock = chain[chain.Count - 1];
        if (block.Index != lastBlock.Index + 1)
        {
            return false;
        }
        if (block.PreviousHash != lastBlock.Hash)
        {
            return false;
        }
        if (block.Hash != _hashingService.ComputeBlockHash(block))
        {
            return false;
        }
        if (block.Difficulty <= 0 || block.Hash.Length < block.Difficulty || block.Hash.Substring(0, block.Difficulty) != new string('0', block.Difficulty))
        {
            return false;
        }
        return true;
    }
    public bool TryAddBlock(Block block)
    {
        if (!ValidateBlock(block, Chain))
        {
            return false;
        }

        Chain.Add(block);

        Difficulty = block.Difficulty;

        AdjustDifficulty();

        Mempool.RemoveTransactions(block.Transactions);

        RestoreMempool(Mempool.Transactions.ToList());

        return true;
    }
    public BigInteger GetChainWork(List<Block> chain)
    {
        BigInteger totalWork = 0;
        foreach (var block in chain)
        {
            totalWork += BigInteger.Pow(2, block.Difficulty);
        }
        return totalWork;
    }

    public bool TryReplaceChain(List<Block> newChain)
    {
        if (newChain == null ||
            newChain.Count <= Chain.Count)
        {
            return false;
        }

        var oldChain = Chain;

        try
        {
            Chain = newChain;

            if (!IsChainValid() ||
                newChain[0].Hash != oldChain[0].Hash ||
                GetChainWork(newChain) <= GetChainWork(oldChain))
            {
                return false;
            }
        }
        catch
        {
            return false;
        }
        finally
        {
            Chain = oldChain;
        }

        var transactions = Mempool.Transactions
            .Concat(oldChain.SelectMany(b => b.Transactions))
            .Where(t => !t.IsCoinbase)
            .DistinctBy(t => t.Id)
            .ToList();

        Chain = new List<Block>(newChain);

        Difficulty = Chain.Last().Difficulty;

        AdjustDifficulty();

        RestoreMempool(transactions);

        return true;
    }

    public bool RestoreChain(List<Block> chain, int difficulty)
    {
        if (chain == null || chain.Count == 0 || difficulty < 1)
            return false;

        var oldChain = Chain;

        try
        {
            Chain = chain;

            if (!IsChainValid())
            {
                Chain = oldChain;
                return false;
            }

            Difficulty = difficulty;

            return true;
        }
        catch
        {
            Chain = oldChain;
            return false;
        }
    }

    public void RestoreMempool(List<Transaction> transactions)
    {
        Mempool.RemoveTransactions(
            Mempool.Transactions.ToList());

        foreach (var transaction in transactions)
        {
            try
            {
                if (transaction == null || transaction.IsCoinbase)
                    continue;

                bool confirmed = Chain
                    .SelectMany(b => b.Transactions)
                    .Any(t => t.Id == transaction.Id);

                if (confirmed)
                    continue;

                var result = _transactionService.ValidateBalance(
                    transaction,
                    Chain,
                    Mempool.Transactions.ToList());

                if (result.IsValid)
                {
                    Mempool.AddTransaction(transaction);
                }
            }
            catch
            {
                Console.WriteLine("Invalid pending transaction.");
            }
        }
    }
    public decimal GetReservedBalance(string address)
    {
        return Mempool.Transactions
            .Where(t => t.From == address)
            .Sum(t => t.Amount + t.Fee);
    }
    public decimal GetAvailableBalance(string address)
    {
        return GetBalance(address)
            - GetReservedBalance(address);
    }
}
