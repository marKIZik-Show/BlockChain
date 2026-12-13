using System.Security.Cryptography;

public class Wallet
{
    public string Name { get; set; }
    public string Address { get; set; }
    public byte[] PrivateKey { get; set; }
    public byte[] PublicKey { get; set; }

    public Wallet(string name, string address, byte[] privateKey, byte[] publicKey)
    {
        Name = name;
        Address = address;
        PrivateKey = privateKey;
        PublicKey = publicKey;
    }

    public byte[] SignTransaction(byte[] transactionData)
    {
        using var ecdsa = ECDsa.Create();
        ecdsa.ImportECPrivateKey(PrivateKey, out _);
        return ecdsa.SignData(transactionData, HashAlgorithmName.SHA256);
    }
}