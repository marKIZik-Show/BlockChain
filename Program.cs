
using System;

var blockChainService = new MyBlockChain(1);
var displayService = new DisplayService();
var transactionService = new TransactionService();
var walletService = new WalletService();

Console.Write("Enter node port (e.g., 5000): ");

if (!int.TryParse(Console.ReadLine(), out var portInput) ||
    portInput < 1 ||
    portInput > 65535)
{
    Console.WriteLine("Invalid port number.");
    return;
}


var storage = new NodeStorage(portInput);
var state = storage.Load();

if (state == null && storage.HasSavedState)
{
    Console.WriteLine("Saved state is corrupted.");
    return;
}

try
{
    if (state != null &&
        (state.Wallets == null ||
         state.Mempool == null ||
         state.Peers == null))
    {
        Console.WriteLine("Invalid saved state.");
        return;
    }

    walletService.RestoreWallets(
        state?.Wallets,
        state?.ActiveWalletAddress);

    if (state != null)
    {
        if (!blockChainService.RestoreChain(
                state.Blockchain,
                state.Difficulty))
        {
            Console.WriteLine("Saved blockchain is invalid.");
            return;
        }

        blockChainService.RestoreMempool(state.Mempool);

        Console.WriteLine("State loaded successfully.");
        Console.WriteLine(
            $"Blocks: {blockChainService.Chain.Count}");
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Restore error: {ex.Message}");
    return;
}


var p2pServiceee = new p2pService(
    blockChainService, portInput);


if (state != null)
{
    foreach (var peer in state.Peers)
    {
        p2pServiceee.AddPeer(peer.IpAddress, peer.Port);
    }
}


Console.Write("Enter peer IP (Enter to skip): ");
var peerIpInput = Console.ReadLine();

if (!string.IsNullOrWhiteSpace(peerIpInput))
{
    if (!System.Net.IPAddress.TryParse(peerIpInput, out _))
    {
        Console.WriteLine("Invalid IP address.");
        return;
    }

    Console.Write("Enter peer port: ");

    if (!int.TryParse(Console.ReadLine(), out var peerPortInput)
        || peerPortInput < 1
        || peerPortInput > 65535)
    {
        Console.WriteLine("Invalid peer port.");
        return;
    }

    p2pServiceee.AddPeer(peerIpInput, peerPortInput);
}


void SaveState()
{
    lock (blockChainService)
    {
        var nodeState = new NodeState
        {
            Blockchain = blockChainService.Chain,

            Mempool = blockChainService
                .Mempool.Transactions.ToList(),

            Wallets = walletService.Wallets.ToList(),

            ActiveWalletAddress =
                walletService.ActiveWallet.Address,

            Peers = p2pServiceee.GetPeers(),

            Difficulty = blockChainService.Difficulty
        };

        storage.Save(nodeState);
    }
}

p2pServiceee.StateChanged += SaveState;

SaveState();

_ = p2pServiceee.ListenForBlocksAsync();
await p2pServiceee.ConnectToNetworkAsync();


while (true)
{
    Console.Clear();

    Console.WriteLine("==============================");
    Console.WriteLine($"Node port: {portInput}");

    Console.WriteLine(
        $"Active wallet: {walletService.ActiveWallet.Name}");

    Console.WriteLine(
        $"Address: {walletService.ActiveWallet.Address}");

    Console.WriteLine("==============================");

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
    Console.WriteLine("12. Create wallet");
    Console.WriteLine("13. Show wallets");
    Console.WriteLine("14. Show peers");
    Console.WriteLine("15. Connect to peer");

    Console.Write("Choice: ");

    var input = Console.ReadLine();

    switch (input)
    {
        case "1":
            {
                try
                {
                    Block newBlock;

                    lock (blockChainService)
                    {
                        newBlock = blockChainService.MineBlock(
                            walletService.ActiveWallet.Address);

                        SaveState();
                    }

                    Console.WriteLine("Block mined successfully.");

                    await p2pServiceee.SendBroadcastAsync(
                        "Block", newBlock);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                }

                WaitForKey();
                break;
            }

        case "2":
            {
                var sender = walletService.ActiveWallet;

                Console.WriteLine($"Sender: {sender.Name}");

                Console.Write("Recipient address: ");

                var recipientAddress = Console.ReadLine()?
                    .Trim().ToLowerInvariant() ?? "";

                if (!WalletService.IsValidAddress(recipientAddress))
                {
                    Console.WriteLine("Invalid recipient address.");
                    WaitForKey();
                    break;
                }

                Console.Write("Amount: ");

                if (!decimal.TryParse(
                        Console.ReadLine(), out var amount)
                    || amount <= 0)
                {
                    Console.WriteLine("Invalid amount.");
                    WaitForKey();
                    break;
                }

                Console.Write("Fee (default 0): ");

                var feeInput = Console.ReadLine();

                decimal fee = 0;

                if (!string.IsNullOrWhiteSpace(feeInput) &&
                    (!decimal.TryParse(feeInput, out fee)
                     || fee < 0))
                {
                    Console.WriteLine("Invalid fee.");
                    WaitForKey();
                    break;
                }

                try
                {
                    Transaction? transactionToSend = null;

                    lock (blockChainService)
                    {
                        var available =
                            blockChainService.GetAvailableBalance(
                                sender.Address);

                        if (amount > decimal.MaxValue - fee ||
                            amount + fee > available)
                        {
                            Console.WriteLine("Insufficient balance.");
                        }
                        else
                        {
                            var transaction =
                                transactionService.CreateTransaction(
                                    sender.Address,
                                    recipientAddress,
                                    amount,
                                    sender,
                                    fee);

                            var balanceResult =
                                transactionService.ValidateBalance(
                                    transaction,
                                    blockChainService.Chain,
                                    blockChainService.Mempool
                                        .Transactions.ToList());

                            if (!balanceResult.IsValid)
                            {
                                Console.WriteLine(
                                    balanceResult.ErrorMessage);
                            }
                            else
                            {
                                var result = blockChainService
                                    .Mempool.AddTransaction(transaction);


                                if (result.isValid)
                                {
                                    SaveState();

                                    transactionToSend = transaction;

                                    Console.WriteLine(
                                        $"Transaction ID: {transaction.Id}");
                                }

                                Console.WriteLine(result.errorMessage);
                            }
                        }
                    }
                    if (transactionToSend != null)
                    {
                        await p2pServiceee.SendBroadcastAsync(
                            "Transaction", transactionToSend);
                    }

                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                }

                WaitForKey();
                break;
            }

        case "3":
            {
                lock (blockChainService)
                {
                    displayService.DisplayChain(blockChainService);

                    Console.WriteLine();

                    displayService.DisplayMempool(
                        blockChainService.Mempool);
                }

                WaitForKey();
                break;
            }

        case "4":
            {
                lock (blockChainService)
                {
                    Console.WriteLine(
                        blockChainService.IsChainValid()
                            ? "The blockchain is valid."
                            : "The blockchain is invalid.");
                }

                WaitForKey();
                break;
            }

        case "5":
            {
                walletService.DisplayWallets(blockChainService);

                WaitForKey();
                break;
            }

        case "6":
            {
                lock (blockChainService)
                {
                    displayService.DisplayMempool(
                        blockChainService.Mempool);
                }

                WaitForKey();
                break;
            }

        case "7":
            {
                SaveState();

                Console.WriteLine("Goodbye.");
                return;
            }

        case "8":
            {
                if (walletService.Wallets.Count < 2)
                {
                    Console.WriteLine(
                        "At least two wallets are required.");

                    WaitForKey();
                    break;
                }

                var firstWallet = walletService.Wallets[0];
                var secondWallet = walletService.Wallets[1];

                var testTransaction =
                    transactionService.CreateTransaction(
                        firstWallet.Address,
                        secondWallet.Address,
                        10m,
                        firstWallet,
                        1m);

                testTransaction.PublicKey =
                    secondWallet.PublicKey;

                var testResult =
                    transactionService.ValidateTransaction(
                        testTransaction);

                Console.WriteLine(testResult.IsValid
                    ? "Test failed: invalid signature accepted."
                    : $"Test passed: {testResult.ErrorMessage}");

                WaitForKey();
                break;
            }

        case "9":
            {
                lock (blockChainService)
                {
                    Console.WriteLine("Economy Audit:");

                    foreach (var wallet in walletService.Wallets)
                    {
                        var balance = blockChainService.GetBalance(
                            wallet.Address);

                        Console.WriteLine(
                            $"{wallet.Name}: {balance}");
                    }

                    var transactionFees = blockChainService.Chain
                        .SelectMany(block => block.Transactions)
                        .Sum(transaction => transaction.Fee);

                    var minedAmounts = blockChainService.Chain
                        .SelectMany(block => block.Transactions)
                        .Where(transaction => transaction.IsCoinbase)
                        .Sum(transaction => transaction.Amount);

                    Console.WriteLine(
                        $"Total Transaction Fees: {transactionFees}");

                    Console.WriteLine(
                        $"Total Mined Amount: {minedAmounts}");
                }

                WaitForKey();
                break;
            }

        case "10":
            {
                await p2pServiceee.ConnectToNetworkAsync();

                SaveState();

                WaitForKey();
                break;
            }

        case "11":
            {
                walletService.DisplayWalletNames();

                Console.Write("Select wallet: ");

                if (int.TryParse(Console.ReadLine(), out var index))
                {
                    lock (blockChainService)
                    {
                        if (walletService.SelectWallet(index - 1))
                        {
                            SaveState();

                            Console.WriteLine(
                                $"Active wallet: " +
                                $"{walletService.ActiveWallet.Name}");
                        }
                        else
                        {
                            Console.WriteLine("Invalid wallet number.");
                        }
                    }
                }
                else
                {
                    Console.WriteLine("Invalid wallet number.");
                }

                WaitForKey();
                break;
            }

        case "12":
            {
                Console.Write("Enter wallet name: ");

                var name = Console.ReadLine() ?? "";

                try
                {
                    lock (blockChainService)
                    {
                        var wallet = walletService.AddWallet(name);

                        SaveState();

                        Console.WriteLine("Wallet created.");
                        Console.WriteLine($"Name: {wallet.Name}");
                        Console.WriteLine($"Address: {wallet.Address}");
                    }
                }
                catch (InvalidOperationException ex)
                {
                    Console.WriteLine(ex.Message);
                }

                WaitForKey();
                break;
            }

        case "13":
            {
                walletService.DisplayWallets(blockChainService);

                WaitForKey();
                break;
            }
        case "14":
            {
                p2pServiceee.DisplayPeers();

                WaitForKey();
                break;
            }
        case "15":
            {
                Console.Write("Peer IP: ");
                var ip = Console.ReadLine() ?? "";

                Console.Write("Peer port: ");

                if (!System.Net.IPAddress.TryParse(ip, out _) ||
                    !int.TryParse(Console.ReadLine(), out int port) ||
                    port < 1 || port > 65535)
                {
                    Console.WriteLine("Invalid peer address.");

                    WaitForKey();
                    break;
                }

                p2pServiceee.AddPeer(ip, port);

                await p2pServiceee.ConnectToNetworkAsync();

                SaveState();

                WaitForKey();
                break;
            }

        default:
            {
                Console.WriteLine("Invalid option.");

                WaitForKey();
                break;
            }
    }
}

static void WaitForKey()
{
    Console.WriteLine();
    Console.Write("Press Enter to continue...");
    Console.ReadLine();
}
