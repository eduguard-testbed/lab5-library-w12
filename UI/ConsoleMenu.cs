using Library.Models;
using Library.Services;

namespace Library.UI;

public class ConsoleMenu
{
    private readonly LibraryService _service;

    public ConsoleMenu(LibraryService service)
    {
        _service = service;
    }

    public void Run()
    {
        while (true)
        {
            Console.WriteLine("\n=== БІБЛІОТЕКА ===");
            Console.WriteLine("1. Книги\n2. Читачі\n3. Видача й повернення\n4. Пошук книг\n5. Статистика\n0. Вихід");
            Console.Write("> ");

            switch (Console.ReadLine()?.Trim())
            {
                case "1": BooksMenu(); break;
                case "2": ReadersMenu(); break;
                case "3": LoansMenu(); break;
                case "4": SearchMenu(); break;
                case "5": StatsMenu(); break;
                case "0": Console.WriteLine("До побачення!"); return;
                default: Console.WriteLine("Невідомий пункт меню. Спробуйте ще раз."); break;
            }
        }
    }

    private void RunSubMenu(string title, string options, Dictionary<string, Action> actions)
    {
        while (true)
        {
            Console.WriteLine($"\n--- {title} ---");
            Console.WriteLine(options);
            Console.Write("> ");
            string? choice = Console.ReadLine()?.Trim();
            if (choice == "0") return;

            try
            {
                if (choice != null && actions.TryGetValue(choice, out var action))
                    action();
                else
                    Console.WriteLine("Невірний вибір.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка: {ex.Message}");
            }
        }
    }

    private void BooksMenu() => RunSubMenu(
        "Книги",
        "1. Список усіх книг\n2. Додати книгу\n3. Редагувати книгу\n4. Видалити книгу\n0. Назад",
        new()
        {
            ["1"] = ShowAllBooks,
            ["2"] = AddBookUi,
            ["3"] = EditBookUi,
            ["4"] = RemoveBookUi
        });

    private void ShowAllBooks()
    {
        var books = _service.GetAllBooks();
        if (books.Count == 0) { Console.WriteLine("Книг поки немає."); return; }
        foreach (var b in books)
            Console.WriteLine($"{b} (вільно: {_service.GetAvailableCopies(b.Isbn)})");
    }

    private void AddBookUi()
    {
        _service.AddBook(new Book
        {
            Isbn = ReadRequired("ISBN: "),
            Title = ReadRequired("Назва: "),
            Author = ReadRequired("Автор: "),
            Year = ReadInt("Рік видання: "),
            Genre = ReadRequired("Жанр: "),
            Copies = ReadInt("Кількість примірників: ")
        });
        Console.WriteLine("Книгу додано.");
    }

    private void EditBookUi()
    {
        string isbn = ReadRequired("ISBN книги для редагування: ");
        var existing = _service.GetAllBooks()
            .FirstOrDefault(b => string.Equals(b.Isbn, isbn, StringComparison.OrdinalIgnoreCase));
        if (existing == null) { Console.WriteLine("Книгу не знайдено."); return; }

        Console.WriteLine("Натисніть Enter, щоб залишити старе значення.");
        _service.UpdateBook(new Book
        {
            Isbn = existing.Isbn,
            Title = ReadOptional($"Назва ({existing.Title}): ") ?? existing.Title,
            Author = ReadOptional($"Автор ({existing.Author}): ") ?? existing.Author,
            Year = ReadOptionalInt($"Рік ({existing.Year}): ") ?? existing.Year,
            Genre = ReadOptional($"Жанр ({existing.Genre}): ") ?? existing.Genre,
            Copies = ReadOptionalInt($"Примірників ({existing.Copies}): ") ?? existing.Copies
        });
        Console.WriteLine("Дані книги оновлено.");
    }

    private void RemoveBookUi()
    {
        _service.RemoveBook(ReadRequired("ISBN книги для видалення: "));
        Console.WriteLine("Книгу видалено.");
    }

    private void ReadersMenu() => RunSubMenu(
        "Читачі",
        "1. Список читачів\n2. Додати читача\n3. Редагувати читача\n4. Видалити читача\n0. Назад",
        new()
        {
            ["1"] = ShowAllReaders,
            ["2"] = AddReaderUi,
            ["3"] = EditReaderUi,
            ["4"] = RemoveReaderUi
        });

    private void ShowAllReaders()
    {
        var readers = _service.GetAllReaders();
        if (readers.Count == 0) { Console.WriteLine("Читачів поки немає."); return; }
        foreach (var r in readers) Console.WriteLine(r);
    }

    private void AddReaderUi()
    {
        _service.AddReader(new Reader
        {
            CardNumber = ReadInt("Номер квитка: "),
            FullName = ReadRequired("ПІБ: "),
            Phone = ReadOptional("Телефон: ") ?? "",
            RegisteredAt = DateTime.Now
        });
        Console.WriteLine("Читача додано.");
    }

    private void EditReaderUi()
    {
        int card = ReadInt("Номер квитка для редагування: ");
        var existing = _service.GetAllReaders().FirstOrDefault(r => r.CardNumber == card);
        if (existing == null) { Console.WriteLine("Читача не знайдено."); return; }

        Console.WriteLine("Натисніть Enter, щоб залишити старе значення.");
        _service.UpdateReader(new Reader
        {
            CardNumber = existing.CardNumber,
            FullName = ReadOptional($"ПІБ ({existing.FullName}): ") ?? existing.FullName,
            Phone = ReadOptional($"Телефон ({existing.Phone}): ") ?? existing.Phone,
            RegisteredAt = existing.RegisteredAt
        });
        Console.WriteLine("Дані читача оновлено.");
    }

    private void RemoveReaderUi()
    {
        _service.RemoveReader(ReadInt("Номер квитка для видалення: "));
        Console.WriteLine("Читача видалено.");
    }

    private void LoansMenu() => RunSubMenu(
        "Видача й повернення",
        "1. Видати книгу\n2. Повернути книгу\n3. Активні видачі\n4. Історія всіх видач\n0. Назад",
        new()
        {
            ["1"] = () =>
            {
                var loan = _service.IssueBook(ReadRequired("ISBN книги: "), ReadInt("Номер квитка: "), DateTime.Now);
                Console.WriteLine($"Книгу видано! ID: {loan.Id}, повернути до {loan.DueAt:yyyy-MM-dd}.");
            },
            ["2"] = () =>
            {
                decimal fine = _service.ReturnBook(ReadInt("ID видачі: "), DateTime.Now);
                Console.WriteLine(fine > 0
                    ? $"Книгу повернуто. Штраф за прострочення: {fine} грн."
                    : "Книгу повернуто вчасно, штрафу немає.");
            },
            ["3"] = () => PrintLoans(_service.GetActiveLoans()),
            ["4"] = () => PrintLoans(_service.GetAllLoans())
        });

    private static void PrintLoans(IReadOnlyList<Loan> loans)
    {
        if (loans.Count == 0) { Console.WriteLine("Записів немає."); return; }
        foreach (var l in loans)
        {
            string status = l.ReturnedAt.HasValue
                ? $"повернено {l.ReturnedAt.Value:yyyy-MM-dd}"
                : $"активна (до {l.DueAt:yyyy-MM-dd})";
            Console.WriteLine($"#{l.Id} | ISBN: {l.Isbn} | Квиток: {l.CardNumber} | Видано: {l.IssuedAt:yyyy-MM-dd} | {status}");
        }
    }

    private void SearchMenu()
    {
        Console.WriteLine("--- Пошук книг (Enter — пропустити фільтр) ---");
        string? text = ReadOptional("Назва або автор: ");
        int? year = ReadOptionalInt("Рік: ");
        string? genre = ReadOptional("Жанр: ");
        Console.WriteLine("Сортування: 1 - назва, 2 - автор, 3 - рік");
        string sort = ReadOptional("Вибір (1): ") ?? "1";

        var results = _service.SearchBooks(text, year, genre, sort);
        Console.WriteLine($"Знайдено: {results.Count}");
        foreach (var b in results)
            Console.WriteLine($"{b} (вільно: {_service.GetAvailableCopies(b.Isbn)})");
    }

    private void StatsMenu()
    {
        Console.WriteLine("--- Статистика ---");
        Console.WriteLine("1. Топ-5 найпопулярніших книг:");
        var topBooks = _service.GetTopBooks(5);
        if (topBooks.Count == 0) Console.WriteLine("  Ще немає видач.");
        for (int i = 0; i < topBooks.Count; i++)
            Console.WriteLine($"  {i + 1}. \"{topBooks[i].Title}\" ({topBooks[i].Author}) — {topBooks[i].LoanCount} видач");

        Console.WriteLine("\n2. Читачі з простроченими книгами:");
        var overdue = _service.GetOverdueReaders(DateTime.Now);
        if (overdue.Count == 0) Console.WriteLine("  Прострочених повернень немає.");
        foreach (var r in overdue)
            Console.WriteLine($"  Квиток #{r.CardNumber} ({r.FullName}): книг - {r.OverdueBooksCount}, штраф - {r.TotalFine} грн");

        Console.WriteLine($"\n3. Середня тривалість видачі: {_service.GetAverageLoanDays()} дн.");

        int year = ReadOptionalInt($"\n4. Рік для помісячної статистики (Enter = {DateTime.Now.Year}): ") ?? DateTime.Now.Year;
        Console.WriteLine($"Видачі за {year} рік:");
        foreach (var m in _service.GetMonthlyLoanStats(year))
            Console.WriteLine($"  {m.MonthName,-10}: {m.Count}");
        // TODO: додати можливість експорту статистики у файл
    }

    private static string ReadRequired(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim();
            if (!string.IsNullOrEmpty(input)) return input;
            Console.WriteLine("Поле не може бути порожнім.");
        }
    }

    private static string? ReadOptional(string prompt)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine()?.Trim();
        return string.IsNullOrEmpty(input) ? null : input;
    }

    private static int ReadInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine()?.Trim(), out int val)) return val;
            Console.WriteLine("Будь ласка, введіть ціле число.");
        }
    }

    private static int? ReadOptionalInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? raw = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(raw)) return null;
            if (int.TryParse(raw, out int val)) return val;
            Console.WriteLine("Некоректне число. Спробуйте ще раз або натисніть Enter.");
        }
    }
}
