
using System.Security.Cryptography;

public class WalletService
{
    public List<Wallet> Wallets { get; private set; } = new();

    public Wallet ActiveWallet { get; private set; } = null!;

    public Wallet CreateWallet(string name)
    {
        using var ecdsa = ECDsa.Create();

        var privateKey = ecdsa.ExportECPrivateKey();
        var publicKey = ecdsa.ExportSubjectPublicKeyInfo();
        var address = GetAddress(publicKey);

        return new Wallet(name, address, privateKey, publicKey);
    }

    public string GetAddress(byte[] publicKey)
    {
        var hash = SHA256.HashData(publicKey);

        return Convert.ToHexString(hash)
            .ToLowerInvariant()[..40];
    }

    public bool VerifyTransaction(
        byte[] transactionData,
        byte[] signature,
        byte[] publicKey)
    {
        using var ecdsa = ECDsa.Create();

        ecdsa.ImportSubjectPublicKeyInfo(publicKey, out _);

        return ecdsa.VerifyData(
            transactionData,
            signature,
            HashAlgorithmName.SHA256);
    }

    public static bool IsValidAddress(string address)
    {
        if (string.IsNullOrWhiteSpace(address) ||
            address.Length != 40)
        {
            return false;
        }

        foreach (char c in address)
        {
            if (!Uri.IsHexDigit(c))
            {
                return false;
            }
        }

        return true;
    }

    public bool ValidateWallet(Wallet wallet)
    {
        try
        {
            using var ecdsa = ECDsa.Create();

            ecdsa.ImportECPrivateKey(
                wallet.PrivateKey, out _);

            var publicKey =
                ecdsa.ExportSubjectPublicKeyInfo();

            return publicKey.SequenceEqual(wallet.PublicKey)
                && GetAddress(publicKey) == wallet.Address;
        }
        catch
        {
            return false;
        }
    }

    public void RestoreWallets(
        List<Wallet>? wallets,
        string? activeAddress)
    {
        if (wallets != null)
        {
            if (wallets.Count == 0 ||
                !wallets.All(ValidateWallet))
            {
                throw new InvalidOperationException(
                    "Invalid saved wallets.");
            }

            var active = wallets.FirstOrDefault(
                w => w.Address == activeAddress);

            if (active == null)
            {
                throw new InvalidOperationException(
                    "Invalid active wallet.");
            }

            Wallets = wallets.ToList();
            ActiveWallet = active;
        }
        else
        {
            Wallets = new List<Wallet>
            {
                CreateWallet("Alice"),
                CreateWallet("Bob"),
                CreateWallet("Charlie")
            };

            ActiveWallet = Wallets[0];
        }
    }

    public Wallet AddWallet(string name)
    {
        name = name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException(
                "Wallet name cannot be empty.");
        }

        if (FindWallet(name) != null)
        {
            throw new InvalidOperationException(
                "Wallet already exists.");
        }

        var wallet = CreateWallet(name);

        Wallets.Add(wallet);

        return wallet;
    }

    public Wallet? FindWallet(string? name)
    {
        return Wallets.FirstOrDefault(w =>
            w.Name.Equals(
                name?.Trim(),
                StringComparison.OrdinalIgnoreCase));
    }

    public bool SelectWallet(int index)
    {
        if (index < 0 || index >= Wallets.Count)
        {
            return false;
        }

        ActiveWallet = Wallets[index];

        return true;
    }

    public void DisplayWalletNames()
    {
        for (int i = 0; i < Wallets.Count; i++)
        {
            var wallet = Wallets[i];

            string active = wallet.Address == ActiveWallet.Address
                ? " [ACTIVE]"
                : "";

            Console.WriteLine(
                $"{i + 1}. {wallet.Name}{active}");
        }
    }

    public void DisplayWallets(MyBlockChain blockchain)
    {
        lock (blockchain)
        {
            foreach (var wallet in Wallets)
            {
                decimal balance =
                    blockchain.GetBalance(wallet.Address);

                decimal reserved =
                    blockchain.GetReservedBalance(wallet.Address);

                decimal available =
                    blockchain.GetAvailableBalance(wallet.Address);

                Console.WriteLine("--------------------------");

                Console.WriteLine($"Name: {wallet.Name}");
                Console.WriteLine($"Address: {wallet.Address}");
                Console.WriteLine($"Confirmed balance: {balance}");
                Console.WriteLine($"Reserved: {reserved}");
                Console.WriteLine($"Available: {available}");

                if (wallet.Address == ActiveWallet.Address)
                {
                    Console.WriteLine("[ACTIVE WALLET]");
                }
            }

            Console.WriteLine("--------------------------");
        }
    }
}
