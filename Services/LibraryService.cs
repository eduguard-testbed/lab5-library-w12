using Library.Models;
using Library.Storage;

namespace Library.Services;

public class LibraryService : ILibraryService
{
    private const int MaxBooksPerReader = 3;
    private const int LoanDays = 14;
    private const decimal FinePerDay = 5m;

    private readonly IRepository _repository;
    private readonly LibraryData _data;

    public LibraryService(IRepository repository)
    {
        _repository = repository;
        _data = _repository.Load();
    }

    public IReadOnlyList<Book> GetAllBooks() => _data.Books.AsReadOnly();
    public IReadOnlyList<Reader> GetAllReaders() => _data.Readers.AsReadOnly();
    public IReadOnlyList<Loan> GetAllLoans() => _data.Loans.AsReadOnly();
    public IReadOnlyList<Loan> GetActiveLoans() => _data.Loans.Where(l => l.IsActive).ToList();

    public int GetAvailableCopies(string isbn)
    {
        var book = FindBook(isbn);
        if (book == null) return 0;

        int issued = _data.Loans.Count(l =>
            l.IsActive && string.Equals(l.Isbn, book.Isbn, StringComparison.OrdinalIgnoreCase));
        return Math.Max(0, book.Copies - issued);
    }

    public void AddBook(Book book)
    {
        ValidateBook(book);
        // TODO: додати перевірку контрольної суми ISBN-13

        if (FindBook(book.Isbn) != null)
            throw new InvalidOperationException($"Книга з ISBN '{book.Isbn}' вже існує.");

        _data.Books.Add(new Book
        {
            Isbn = book.Isbn.Trim(),
            Title = book.Title.Trim(),
            Author = book.Author.Trim(),
            Year = book.Year,
            Genre = book.Genre.Trim(),
            Copies = book.Copies
        });
        _repository.Save(_data);
    }

    public void UpdateBook(Book book)
    {
        ValidateBook(book);
        var existing = FindBook(book.Isbn)
            ?? throw new InvalidOperationException($"Книгу з ISBN '{book.Isbn}' не знайдено.");

        int activeCount = _data.Loans.Count(l =>
            l.IsActive && string.Equals(l.Isbn, existing.Isbn, StringComparison.OrdinalIgnoreCase));
        if (book.Copies < activeCount)
            throw new InvalidOperationException($"Не можна поставити {book.Copies} прим., бо видано {activeCount}.");

        existing.Title = book.Title.Trim();
        existing.Author = book.Author.Trim();
        existing.Year = book.Year;
        existing.Genre = book.Genre.Trim();
        existing.Copies = book.Copies;
        _repository.Save(_data);
    }

    public void RemoveBook(string isbn)
    {
        if (string.IsNullOrWhiteSpace(isbn))
            throw new ArgumentException("ISBN не може бути порожнім.");

        var existing = FindBook(isbn)
            ?? throw new InvalidOperationException($"Книгу з ISBN '{isbn}' не знайдено.");

        if (_data.Loans.Any(l => l.IsActive && string.Equals(l.Isbn, existing.Isbn, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Не можна видалити книгу, яка зараз видана читачу.");

        _data.Books.Remove(existing);
        _repository.Save(_data);
    }

    public void AddReader(Reader reader)
    {
        ValidateReader(reader);
        if (FindReader(reader.CardNumber) != null)
            throw new InvalidOperationException($"Читач із квитком #{reader.CardNumber} вже існує.");

        _data.Readers.Add(new Reader
        {
            CardNumber = reader.CardNumber,
            FullName = reader.FullName.Trim(),
            Phone = reader.Phone.Trim(),
            RegisteredAt = reader.RegisteredAt == default ? DateTime.Now : reader.RegisteredAt
        });
        _repository.Save(_data);
    }

    public void UpdateReader(Reader reader)
    {
        ValidateReader(reader);
        var existing = FindReader(reader.CardNumber)
            ?? throw new InvalidOperationException($"Читача з квитком #{reader.CardNumber} не знайдено.");

        existing.FullName = reader.FullName.Trim();
        existing.Phone = reader.Phone.Trim();
        if (reader.RegisteredAt != default) existing.RegisteredAt = reader.RegisteredAt;
        _repository.Save(_data);
    }

    public void RemoveReader(int cardNumber)
    {
        var existing = FindReader(cardNumber)
            ?? throw new InvalidOperationException($"Читача з квитком #{cardNumber} не знайдено.");

        if (_data.Loans.Any(l => l.IsActive && l.CardNumber == cardNumber))
            throw new InvalidOperationException("Не можна видалити читача, у якого є невернуті книги.");

        _data.Readers.Remove(existing);
        _repository.Save(_data);
    }

    public Loan IssueBook(string isbn, int cardNumber, DateTime now)
    {
        var book = FindBook(isbn)
            ?? throw new InvalidOperationException($"Книгу з ISBN '{isbn}' не знайдено.");
        var reader = FindReader(cardNumber)
            ?? throw new InvalidOperationException($"Читача з квитком #{cardNumber} не знайдено.");

        int readerActiveLoans = 0;
        foreach (var l in _data.Loans)
        {
            if (l.IsActive && l.CardNumber == reader.CardNumber) readerActiveLoans++;
        }

        if (readerActiveLoans >= MaxBooksPerReader)
            throw new InvalidOperationException($"Читач #{cardNumber} вже має {MaxBooksPerReader} книги.");

        if (GetAvailableCopies(book.Isbn) <= 0)
            throw new InvalidOperationException($"Немає вільних примірників книги \"{book.Title}\".");

        int nextId = _data.Loans.Count == 0 ? 1 : _data.Loans.Max(l => l.Id) + 1;
        var loan = new Loan
        {
            Id = nextId,
            Isbn = book.Isbn,
            CardNumber = reader.CardNumber,
            IssuedAt = now,
            DueAt = now.AddDays(LoanDays),
            ReturnedAt = null
        };

        _data.Loans.Add(loan);
        _repository.Save(_data);
        return loan;
    }

    public decimal ReturnBook(int loanId, DateTime now)
    {
        var loan = _data.Loans.FirstOrDefault(l => l.Id == loanId)
            ?? throw new InvalidOperationException($"Видачу #{loanId} не знайдено.");

        if (!loan.IsActive)
            throw new InvalidOperationException($"Книга за видачею #{loanId} вже була повернута.");

        loan.ReturnedAt = now;
        decimal fine = loan.GetOverdueDays(now) * FinePerDay;
        _repository.Save(_data);
        return fine;
    }

    public IReadOnlyList<Book> SearchBooks(string? text, int? year, string? genre, string sortBy)
    {
        // TODO: додати також пошук за діапазоном років
        var filtered = new List<Book>();
        foreach (var b in _data.Books)
        {
            if (!string.IsNullOrWhiteSpace(text) &&
                !b.Title.Contains(text, StringComparison.OrdinalIgnoreCase) &&
                !b.Author.Contains(text, StringComparison.OrdinalIgnoreCase))
                continue;

            if (year.HasValue && b.Year != year.Value)
                continue;

            if (!string.IsNullOrWhiteSpace(genre) &&
                !b.Genre.Contains(genre, StringComparison.OrdinalIgnoreCase))
                continue;

            filtered.Add(b);
        }

        return (sortBy ?? "").Trim().ToLowerInvariant() switch
        {
            "author" or "автор" or "2" => filtered.OrderBy(b => b.Author).ThenBy(b => b.Title).ToList(),
            "year" or "рік" or "3" => filtered.OrderBy(b => b.Year).ThenBy(b => b.Title).ToList(),
            _ => filtered.OrderBy(b => b.Title).ToList()
        };
    }

    public IReadOnlyList<BookPopularity> GetTopBooks(int count = 5)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var loan in _data.Loans)
        {
            counts[loan.Isbn] = counts.TryGetValue(loan.Isbn, out int c) ? c + 1 : 1;
        }

        return counts.Select(pair =>
        {
            var book = FindBook(pair.Key);
            return new BookPopularity
            {
                Isbn = pair.Key,
                Title = book?.Title ?? "(видалена книга)",
                Author = book?.Author ?? "-",
                LoanCount = pair.Value
            };
        })
        .OrderByDescending(x => x.LoanCount)
        .ThenBy(x => x.Title)
        .Take(count)
        .ToList();
    }

    public IReadOnlyList<OverdueReaderInfo> GetOverdueReaders(DateTime now)
    {
        var map = new Dictionary<int, OverdueReaderInfo>();
        foreach (var loan in _data.Loans)
        {
            if (!loan.IsActive) continue;
            int overdueDays = loan.GetOverdueDays(now);
            if (overdueDays <= 0) continue;

            if (!map.TryGetValue(loan.CardNumber, out var info))
            {
                var reader = FindReader(loan.CardNumber);
                info = new OverdueReaderInfo
                {
                    CardNumber = loan.CardNumber,
                    FullName = reader?.FullName ?? "Невідомий читач"
                };
                map[loan.CardNumber] = info;
            }

            info.OverdueBooksCount++;
            info.TotalFine += overdueDays * FinePerDay;
        }

        return map.Values.OrderByDescending(r => r.TotalFine).ToList();
    }

    public double GetAverageLoanDays()
    {
        var returned = _data.Loans.Where(l => l.ReturnedAt.HasValue).ToList();
        if (returned.Count == 0) return 0;

        double sum = 0;
        foreach (var l in returned)
        {
            sum += Math.Max(0, (l.ReturnedAt!.Value - l.IssuedAt).TotalDays);
        }
        return Math.Round(sum / returned.Count, 2);
    }

    public IReadOnlyList<MonthlyLoanStat> GetMonthlyLoanStats(int year)
    {
        string[] monthNames =
        {
            "Січень", "Лютий", "Березень", "Квітень", "Травень", "Червень",
            "Липень", "Серпень", "Вересень", "Жовтень", "Листопад", "Грудень"
        };

        var stats = new List<MonthlyLoanStat>();
        for (int m = 1; m <= 12; m++)
        {
            stats.Add(new MonthlyLoanStat
            {
                Month = m,
                MonthName = monthNames[m - 1],
                Count = _data.Loans.Count(l => l.IssuedAt.Year == year && l.IssuedAt.Month == m)
            });
        }
        return stats;
    }

    // Заповнюємо тестовими даними, якщо база порожня
    public void SeedDemoDataIfEmpty()
    {
        if (_data.Books.Count > 0 || _data.Readers.Count > 0 || _data.Loans.Count > 0) return;

        _data.Books.AddRange(new[]
        {
            new Book { Isbn = "978-0-00-000001-1", Title = "Алгоритми та структури даних", Author = "Петренко Іван", Year = 2021, Genre = "Програмування", Copies = 4 },
            new Book { Isbn = "978-0-00-000002-8", Title = "Основи баз даних", Author = "Мельник Олена", Year = 2020, Genre = "Програмування", Copies = 3 },
            new Book { Isbn = "978-0-00-000003-5", Title = "Хроніки Північного краю", Author = "Савченко Дмитро", Year = 2018, Genre = "Фантастика", Copies = 2 },
            new Book { Isbn = "978-0-00-000004-2", Title = "Тіні старого маяка", Author = "Ковальчук Марія", Year = 2022, Genre = "Детектив", Copies = 3 },
            new Book { Isbn = "978-0-00-000005-9", Title = "Історія архітектури", Author = "Бондар Сергій", Year = 2015, Genre = "Історія", Copies = 2 }
        });

        var now = DateTime.Now;
        _data.Readers.AddRange(new[]
        {
            new Reader { CardNumber = 101, FullName = "Гнатюк Максим Олегович", Phone = "+380000000001", RegisteredAt = now.AddMonths(-6) },
            new Reader { CardNumber = 102, FullName = "Лисенко Софія Іванівна", Phone = "+380000000002", RegisteredAt = now.AddMonths(-4) },
            new Reader { CardNumber = 103, FullName = "Романенко Артем Вікторович", Phone = "+380000000003", RegisteredAt = now.AddMonths(-2) }
        });

        _data.Loans.AddRange(new[]
        {
            new Loan { Id = 1, Isbn = "978-0-00-000001-1", CardNumber = 101, IssuedAt = now.AddDays(-40), DueAt = now.AddDays(-26), ReturnedAt = now.AddDays(-28) },
            new Loan { Id = 2, Isbn = "978-0-00-000002-8", CardNumber = 102, IssuedAt = now.AddDays(-30), DueAt = now.AddDays(-16), ReturnedAt = now.AddDays(-18) },
            new Loan { Id = 3, Isbn = "978-0-00-000001-1", CardNumber = 102, IssuedAt = now.AddDays(-20), DueAt = now.AddDays(-6), ReturnedAt = null },
            new Loan { Id = 4, Isbn = "978-0-00-000003-5", CardNumber = 103, IssuedAt = now.AddDays(-5), DueAt = now.AddDays(9), ReturnedAt = null }
        });

        _repository.Save(_data);
    }

    private Book? FindBook(string isbn) =>
        _data.Books.FirstOrDefault(b => string.Equals(b.Isbn, isbn.Trim(), StringComparison.OrdinalIgnoreCase));

    private Reader? FindReader(int cardNumber) =>
        _data.Readers.FirstOrDefault(r => r.CardNumber == cardNumber);

    private static void ValidateBook(Book book)
    {
        if (string.IsNullOrWhiteSpace(book.Isbn)) throw new ArgumentException("ISBN не може бути порожнім.");
        if (string.IsNullOrWhiteSpace(book.Title)) throw new ArgumentException("Назва книги не може бути порожньою.");
        if (string.IsNullOrWhiteSpace(book.Author)) throw new ArgumentException("Автор не може бути порожнім.");
        if (book.Year < 1000 || book.Year > DateTime.Now.Year + 1) throw new ArgumentException("Некоректний рік видання.");
        if (string.IsNullOrWhiteSpace(book.Genre)) throw new ArgumentException("Жанр не може бути порожнім.");
        if (book.Copies < 0) throw new ArgumentException("Кількість примірників не може бути від'ємною.");
    }

    private static void ValidateReader(Reader reader)
    {
        if (reader.CardNumber <= 0) throw new ArgumentException("Номер квитка має бути додатним.");
        if (string.IsNullOrWhiteSpace(reader.FullName)) throw new ArgumentException("ПІБ читача не може бути порожнім.");
    }
}
