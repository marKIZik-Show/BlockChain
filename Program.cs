using System;

var blockChainService = new MyBlockChain(1);
var displayService = new DisplayService();
var transactionService = new TransactionService();
var walletService = new WalletService();





Console.Write("Enter port number for P2P service (e.g., 5000): ");
if (!int.TryParse(Console.ReadLine(), out var portInput) ||
    portInput < 1 ||
    portInput > 65535)
{
    Console.WriteLine("Invalid port number.");
    return;
}
Console.WriteLine($"Enter the port number of the peer to connect to (e.g., 5001): ");
if (!int.TryParse(Console.ReadLine(), out var peerPortInput) ||
    peerPortInput < 1 ||
    peerPortInput > 65535)
{
    Console.WriteLine("Invalid port number.");
    return;
}

Console.Write("Enter IP address of peer to connect to (e.g., 127.0.0.1): ");
var peerIpInput = Console.ReadLine();
if (!System.Net.IPAddress.TryParse(peerIpInput, out _))
{
    Console.WriteLine("Invalid IP address.");
    return;
}
var storage = new NodeStorage(portInput);
var state = storage.Load();

if (state != null)
{
    if (!blockChainService.RestoreChain(
        state.Blockchain, state.Difficulty))
    {
        Console.WriteLine("Saved blockchain is invalid.");
        return;
    }

    blockChainService.RestoreMempool(state.Mempool);

    Console.WriteLine("State loaded successfully.");
    Console.WriteLine($"Blocks: {blockChainService.Chain.Count}");

    WaitForKey();
}

var wallets = state?.Wallets.ToArray() ?? new[]
{
    walletService.CreateWallet("Alice"),
    walletService.CreateWallet("Bob"),
    walletService.CreateWallet("Charlie")
};

var aliceWallet = FindWallet(wallets, "Alice")!;
var bobWallet = FindWallet(wallets, "Bob")!;
var charlieWallet = FindWallet(wallets, "Charlie")!;

var activeWallet = wallets.FirstOrDefault(
    w => w.Address == state?.ActiveWalletAddress)
    ?? wallets[0];


var p2pServiceee = new p2pService(blockChainService, portInput);
p2pServiceee.StateChanged += SaveState;

_ = p2pServiceee.ListenForBlocksAsync();
void SaveState()
{
    lock (blockChainService)
    {
        var nodeState = new NodeState
        {
            Blockchain = blockChainService.Chain,

            Mempool = blockChainService
                .Mempool.Transactions.ToList(),

            Wallets = wallets.ToList(),

            ActiveWalletAddress = activeWallet.Address,

            Peers = p2pServiceee.GetPeers(),

            Difficulty = blockChainService.Difficulty
        };

        storage.Save(nodeState);
    }
}
p2pServiceee.AddPeer(peerIpInput, peerPortInput);
if (state != null)
{
    foreach (var peer in state.Peers)
    {
        p2pServiceee.AddPeer(peer.IpAddress, peer.Port);
    }
}


SaveState();
while (true)
{
    Console.Clear();
    Console.WriteLine($"Active wallet: {activeWallet.Name}");
    Console.WriteLine("Select an option:");
    Console.WriteLine("1. Mine a new block");
    Console.WriteLine("2. Add transaction");
    Console.WriteLine("3. Display chain");
    Console.WriteLine("4. Validate the chain");
    Console.WriteLine("5. Display wallet balances");
    Console.WriteLine("6. Display mempool");
    Console.WriteLine("7. Exit");
    Console.WriteLine("8. Test transaction validation");
    Console.WriteLine("9. Economy Audit");
    Console.WriteLine("10. Sync chain");
    Console.WriteLine("11. Select active wallet");
    Console.Write("Choice: ");

    var input = Console.ReadLine();
    switch (input)
    {
        case "1":
            var miner = activeWallet;
            if (miner == null)
            {
                Console.WriteLine("Invalid wallet name.");
            }
            else
            {
                Block newBlock;

                lock (blockChainService)
                {
                    newBlock = blockChainService.MineBlock(miner.Address);

                    SaveState();
                }

                await p2pServiceee.SendBroadcastAsync("Block", newBlock);
            }
            WaitForKey();
            break;

        case "2":
           var sender = activeWallet;
            Console.Write("Recipient name (Alice, Bob, Charlie): ");
            var recipient = FindWallet(wallets, Console.ReadLine());
            Console.Write("Amount: ");
            var amountInput = Console.ReadLine();
            Console.Write("Fee (default 0): ");
            var feeInput = Console.ReadLine();

            if (sender == null || recipient == null)
            {
                Console.WriteLine("Invalid wallet name.");
            }
            else if (!decimal.TryParse(amountInput, out var amount) || amount <= 0)
            {
                Console.WriteLine("Amount must be a positive number.");
            }
            else if (!string.IsNullOrWhiteSpace(feeInput) &&
                     (!decimal.TryParse(feeInput, out var parsedFee) || parsedFee < 0))
            {
                Console.WriteLine("Fee cannot be negative.");
            }
            else
            {
                try
                {
                    var fee = string.IsNullOrWhiteSpace(feeInput)
                        ? 0
                        : decimal.Parse(feeInput);
                    var transaction = transactionService.CreateTransaction(
                        sender.Address,
                        recipient.Address,
                        amount,
                        sender,
                        fee);

                    var balanceResult = transactionService.ValidateBalance(
                        transaction,
                        blockChainService.Chain,
                        blockChainService.Mempool.Transactions.ToList());

                    if (!balanceResult.IsValid)
                    {
                        Console.WriteLine($"Error: {balanceResult.ErrorMessage}");
                    }
                    else
                    {
                        var mempoolResult = blockChainService.Mempool.AddTransaction(transaction);
                        if (mempoolResult.isValid)
{
    SaveState();
}
                        Console.WriteLine(mempoolResult.errorMessage);
                    }
                }
                catch (InvalidOperationException exception)
                {
                    Console.WriteLine($"Error: {exception.Message}");
                }
            }
            WaitForKey();
            break;

        case "3":
            displayService.DisplayChain(blockChainService);
            Console.WriteLine();
            displayService.DisplayMempool(blockChainService.Mempool);
            WaitForKey();
            break;

        case "4":
            Console.WriteLine(blockChainService.IsChainValid()
                ? "The blockchain is valid."
                : "The blockchain is invalid.");
            WaitForKey();
            break;

        case "5":
            foreach (var wallet in wallets)
            {
                Console.WriteLine($"{wallet.Name}: {blockChainService.GetBalance(wallet.Address)}");
            }
            WaitForKey();
            break;

        case "6":
            displayService.DisplayMempool(blockChainService.Mempool);
            WaitForKey();
            break;

        case "7":
            SaveState();

            Console.WriteLine("Goodbye.");
            return;
        case "8":
            var testTransaction = transactionService.CreateTransaction(
                bobWallet.Address,
                aliceWallet.Address,
                10m,
                bobWallet,
                1m);

            testTransaction.PublicKey = aliceWallet.PublicKey;

            var testResult = transactionService.ValidateTransaction(testTransaction);
            Console.WriteLine(testResult.IsValid
                ? "Test failed: Alice's public key unexpectedly validated Bob's signature."
                : $"Test passed: {testResult.ErrorMessage}");
            WaitForKey();
            break;
        case "9":
            var balances = wallets.ToDictionary(wallet => wallet.Name, wallet => blockChainService.GetBalance(wallet.Address));
            Console.WriteLine("Economy Audit:");
            foreach (var (name, balance) in balances)
            {
                Console.WriteLine($"{name}: {balance}");
            }
            var transactionFees = blockChainService.Chain
                .SelectMany(block => block.Transactions)
                .Sum(transaction => transaction.Fee);
            var minedAmounts = blockChainService.Chain
                .SelectMany(block => block.Transactions)
                .Where(transaction => transaction.IsCoinbase)
                .Sum(transaction => transaction.Amount);
            Console.WriteLine($"Total Transaction Fees: {transactionFees}");
            Console.WriteLine($"Total Mined Amount: {minedAmounts}");
            WaitForKey();

            break;

        case "10":
            await p2pServiceee.SyncChainAsync();
            WaitForKey();
            break;
            case "11":
    Console.Write("Wallet name: ");

    var selected = FindWallet(wallets, Console.ReadLine());

    if (selected != null)
    {
        activeWallet = selected;

        SaveState();

        Console.WriteLine(
            $"Active wallet: {activeWallet.Name}");
    }

    WaitForKey();
    break;
        default:
            Console.WriteLine("Invalid option.");
            WaitForKey();
            break;
    }
}

static Wallet? FindWallet(Wallet[] wallets, string? name)
{
    return wallets.FirstOrDefault(wallet =>
        wallet.Name.Equals(name?.Trim(), StringComparison.OrdinalIgnoreCase));
}

static void WaitForKey()
{
    Console.WriteLine();
    Console.Write("Press Enter to continue...");
    Console.ReadLine();
}