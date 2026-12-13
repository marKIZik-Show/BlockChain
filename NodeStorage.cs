using System.Text.Json;

public class NodeStorage
{
    private readonly string _path;

    public bool HasSavedState => File.Exists(_path);

    public NodeStorage(int port)
    {
        string folder = Path.Combine("Data", $"node-{port}");

        Directory.CreateDirectory(folder);

        _path = Path.Combine(folder, "state.json");
    }

    public void Save(NodeState state)
    {
        try
        {
            string json = JsonSerializer.Serialize(
                state,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            File.WriteAllText(_path + ".tmp", json);
            File.Move(_path + ".tmp", _path, true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Save error: {ex.Message}");
        }
    }

    public NodeState? Load()
    {
        if (!File.Exists(_path))
            return null;

        try
        {
            string json = File.ReadAllText(_path);

            return JsonSerializer.Deserialize<NodeState>(json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Load error: {ex.Message}");

            return null;
        }
    }
}