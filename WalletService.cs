using System.Security.Cryptography;

public class WalletService
{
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
        return Convert.ToHexString(hash).ToLowerInvariant()[..40];
    }

    public bool VerifyTransaction(byte[] transactionData, byte[] signature, byte[] publicKey)
    {
        using var ecdsa = ECDsa.Create();
        ecdsa.ImportSubjectPublicKeyInfo(publicKey, out _);
        return ecdsa.VerifyData(transactionData, signature, HashAlgorithmName.SHA256);
    }

    public static bool IsValidAddress(string address)
    {
        if (string.IsNullOrWhiteSpace(address) || address.Length != 40)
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

        ecdsa.ImportECPrivateKey(wallet.PrivateKey, out _);

        var publicKey = ecdsa.ExportSubjectPublicKeyInfo();

        return publicKey.SequenceEqual(wallet.PublicKey)
            && GetAddress(publicKey) == wallet.Address;
    }
    catch
    {
        return false;
    }
}

}