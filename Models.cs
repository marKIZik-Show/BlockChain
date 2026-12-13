using System.Text.Json.Nodes;

public class NetworkMessage
{
    public string Type { get; set; } = string.Empty;
    public JsonObject Data { get; set; } = new JsonObject();
}