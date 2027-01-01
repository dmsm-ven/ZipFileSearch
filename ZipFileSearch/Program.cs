using System.IO.Compression;
using System.Text;

class Program
{
    private static StreamWriter? log = null;
    private static int foundCount = 0;
    private static readonly ConsoleColor infoForegroundColor = ConsoleColor.Yellow;
    private static readonly ConsoleColor defaultForegroundColor = ConsoleColor.White;
    private static readonly string[] SEARCH_EXT = [".xlsx", ".xls", ".csv", ".txt"];
    private static readonly Dictionary<string, ConsoleColor> extensionColors = new Dictionary<string, ConsoleColor>()
    {
        [".xlsx"] = ConsoleColor.Red,
        [".xls"] = ConsoleColor.Green,
        [".csv"] = ConsoleColor.Blue,
        [".txt"] = ConsoleColor.Cyan,
    };
    private static Encoding enc => Encoding.GetEncoding(866);

    static void Main(string[] args)
    {
        DisplayStartupMessage();

        string archivePath = string.Empty;

        if (args.Length > 0)
        {
            archivePath = args[0];
        }
        else
        {
            Console.ForegroundColor = infoForegroundColor;
            Console.WriteLine("Type path to zip file: ");
            archivePath = Console.ReadLine() ?? string.Empty;
            Console.ForegroundColor = defaultForegroundColor;
        }

        if (!File.Exists(archivePath) || !archivePath.ToLower().EndsWith(".zip"))
        {
            throw new Exception("missing .zip file path in program args");
        }

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        // Путь к исходному ZIP-архиву


        // LOG-файл рядом с исполняемой программой
        string logPath = Path.Combine(
            AppContext.BaseDirectory,
            "search_results.log");

        if (File.Exists(logPath))
            File.Delete(logPath);

        using (log = new StreamWriter(
            logPath,
            false,
            new UTF8Encoding(true)))
        {
            log.WriteLine($"Начало поиска: {DateTime.Now}");
            log.WriteLine($"Исходный архив: {archivePath}");
            log.WriteLine(new string('-', 70));

            try
            {
                using var file = File.OpenRead(archivePath);


                using var archive = new ZipArchive(
                    file,
                    ZipArchiveMode.Read,
                    leaveOpen: false,
                    entryNameEncoding: enc);

                SearchXlsx(archive);
            }
            catch (Exception ex)
            {
                log.WriteLine($"ОШИБКА: {ex.Message}");
            }

            log.WriteLine(new string('-', 70));
            log.WriteLine($"Всего найдено XLSX: {foundCount}");
            log.WriteLine($"Завершение поиска: {DateTime.Now}");
        }

        Console.WriteLine($"Поиск завершён. Найдено: {foundCount}");
        Console.WriteLine($"Лог сохранён: {logPath}");
        Console.ReadKey();
    }

    private static void DisplayStartupMessage()
    {
        Console.ForegroundColor = infoForegroundColor;
        string startupInfoMessage = $"Tools for search {string.Join(", ", SEARCH_EXT)} extensions inside zip file";
        Console.WriteLine(startupInfoMessage);
        Console.WriteLine(new String('-', startupInfoMessage.Length));

        foreach (var ext in SEARCH_EXT)
        {
            Console.ForegroundColor = extensionColors[ext];
            Console.Write($"[{ext}]");
            Console.ForegroundColor = defaultForegroundColor;
            Console.Write("   ");
        }

        Console.ForegroundColor = defaultForegroundColor;
        Console.WriteLine();
    }

    static void SearchXlsx(
        ZipArchive archive,
        string currentPath = "")
    {
        foreach (var entry in archive.Entries)
        {
            // Пропускаем директории
            if (string.IsNullOrEmpty(entry.Name))
                continue;

            string path = string.IsNullOrEmpty(currentPath)
                ? entry.FullName
                : $"{currentPath}/{entry.FullName}";

            // Нашли Excel-файл
            string ext = entry.FullName.Substring(entry.FullName.LastIndexOf('.')).ToLower();
            if (SEARCH_EXT.Contains(ext))
            {
                foundCount++;

                log!.WriteLine($"[{foundCount}] {path}");
                Console.ForegroundColor = extensionColors[ext];
                Console.WriteLine($"[{foundCount}] {path}");
                Console.ForegroundColor = defaultForegroundColor;
            }
            // Проверяем вложенный ZIP
            else if (entry.FullName.EndsWith(
                ".zip",
                StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    using var stream = entry.Open();
                    using var memory = new MemoryStream();

                    stream.CopyTo(memory);
                    memory.Position = 0;

                    using var nestedArchive = new ZipArchive(
    memory,
    ZipArchiveMode.Read,
    leaveOpen: false,
    entryNameEncoding: enc);

                    SearchXlsx(nestedArchive, path);
                }
                catch (Exception ex)
                {
                    log!.WriteLine(
                        $"ОШИБКА вложенного архива: {path} | {ex.Message}");
                }
            }
        }
    }
}