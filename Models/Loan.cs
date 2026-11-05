namespace Library.Models;

public class Loan
{
    public int Id { get; set; }
    public string Isbn { get; set; } = "";
    public int CardNumber { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? ReturnedAt { get; set; }

    public bool IsActive => ReturnedAt == null;

    public int GetOverdueDays(DateTime checkDate)
    {
        var end = ReturnedAt ?? checkDate;
        if (end.Date <= DueAt.Date)
        {
            return 0;
        }

        return (end.Date - DueAt.Date).Days;
    }
}
