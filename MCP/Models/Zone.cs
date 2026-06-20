namespace MCP.Models;

public class Zone
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Territory { get; set; }
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; }
    public string ReqLvl { get; set; }
    public string Instance { get; set; }
    public int Category { get; set; }
}