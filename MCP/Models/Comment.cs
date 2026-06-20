namespace MCP.Models;

public class Comment
{
    public int Id { get; set; }
    public string User { get; set; }
    public string Body { get; set; }
    public string Date { get; set; }
    public int Rating { get; set; }
    public List<Reply> Replies { get; set; } = [];
}

public class Reply
{
    public int Id { get; set; }
    public string UserName { get; set; }
    public string Body { get; set; }
    public string CreationDate { get; set; }
    public int Rating { get; set; }
}