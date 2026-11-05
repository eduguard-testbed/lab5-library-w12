using System.Text;
using Library.Services;
using Library.Storage;
using Library.UI;

namespace Library;

public static class Program
{
    public static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        IRepository repository = new JsonRepository("library_data.json");
        var service = new LibraryService(repository);

        // Якщо файл ще порожній, додаємо початкові приклади
        service.SeedDemoDataIfEmpty();

        var menu = new ConsoleMenu(service);
        menu.Run();
    }
}
