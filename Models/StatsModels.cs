namespace Library.Models;

// Допоміжні класи для виведення статистики
public class BookPopularity
{
    public string Isbn { get; set; } = "";
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public int LoanCount { get; set; }
}

public class OverdueReaderInfo
{
    public int CardNumber { get; set; }
    public string FullName { get; set; } = "";
    public int OverdueBooksCount { get; set; }
    public decimal TotalFine { get; set; }
}

public class MonthlyLoanStat
{
    public int Month { get; set; }
    public string MonthName { get; set; } = "";
    public int Count { get; set; }
}
