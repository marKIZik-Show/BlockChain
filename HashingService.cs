
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

public class HashingService
{
    public string ComputeBlockHash(Block block)
    {

        var stringTransactions = string.Concat(block.Transactions.Select(t => t.ToRowString()));
        var blockData = $"{block.Index}{block.Timestamp.ToString("o")}{stringTransactions}{block.PreviousHash}{block.Nonce}{block.Difficulty}";
        return ComputeHash(blockData);
    }
    private string ComputeHash(string input)
    {
        using (var sha256 = SHA256.Create())
        {
            var bytes = Encoding.UTF8.GetBytes(input);
            var hashBytes = sha256.ComputeHash(bytes);
            return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
           
        }
    }
}
