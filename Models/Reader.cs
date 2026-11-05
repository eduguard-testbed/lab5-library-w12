namespace Library.Models;

public class Reader
{
    public int CardNumber { get; set; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateTime RegisteredAt { get; set; }

    public override string ToString()
    {
        return $"Квиток #{CardNumber}: {FullName}, тел. {Phone}, зареєстр. {RegisteredAt:yyyy-MM-dd}";
    }
}
