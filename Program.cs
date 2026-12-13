using System;

var blockChainService = new MyBlockChain(1);
var displayService = new DisplayService();
var transactionService = new TransactionService();
var walletService = new WalletService();

var aliceWallet = walletService.CreateWallet("Alice");
var bobWallet = walletService.CreateWallet("Bob");
var charlieWallet = walletService.CreateWallet("Charlie");
var wallets = new[] { aliceWallet, bobWallet, charlieWallet };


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

var p2pServiceee = new p2pService(blockChainService, portInput);
p2pServiceee.AddPeer(peerIpInput, peerPortInput);
_ = p2pServiceee.ListenForBlocksAsync();


while (true)
{
    Console.Clear();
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
    Console.Write("Choice: ");

    var input = Console.ReadLine();
    switch (input)
    {
        case "1":
            Console.Write("Miner name (Alice, Bob, Charlie): ");
            var miner = FindWallet(wallets, Console.ReadLine());
            if (miner == null)
            {
                Console.WriteLine("Invalid wallet name.");
            }
            else
            {
                var newBlock = blockChainService.MineBlock(miner.Address);
                await p2pServiceee.SendBroadcastAsync("NewBlock", newBlock);
            }
            WaitForKey();
            break;

        case "2":
            Console.Write("Sender name (Alice, Bob, Charlie): ");
            var sender = FindWallet(wallets, Console.ReadLine());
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