
using System.Diagnostics;

public class MiningService
{
    private readonly HashingService _hashingService;

    public MiningService()
    {
        _hashingService = new HashingService();
    }

    public void MineBlock(Block block, int difficulty)
    {
        string prefix = new string('0', difficulty);
        var startTime = Stopwatch.StartNew();
        while (true)
        {
            block.Nonce++;
            string hash = _hashingService.ComputeBlockHash(block);
            block.Hash = hash;
            if (block.Hash.Substring(0, difficulty) == prefix)
            {
                startTime.Stop();
                block.MiningDuration = (int)startTime.Elapsed.TotalSeconds;      
                break;
            }
            if (block.Nonce % 100000 == 0)
            {
                Console.WriteLine($"Mining... Current Nonce: {block.Nonce}, Current Hash: {hash} {block.Index}");
            }
        }
    }
}