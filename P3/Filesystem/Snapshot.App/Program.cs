namespace Snapshot.App;


class Program
{
    private static readonly string[] IgnorePatterns = ["*.tmp", "*.bak", "bin", "obj", "cache"];
    static private void PrintUsage()
    {
        Console.WriteLine("First arg is scan then source dir");
    }

    static int Scan(string source)
    {
        if (!Directory.Exists(source))
        {
            Console.WriteLine("Directory source doesn't exist");
            return 1;
        }
        var dirScanner = new DirectoryScanner(source, IgnorePatterns);
        var fileList = dirScanner.Scan();

        fileList.OrderBy(f => f.RelativePath, StringComparer.Ordinal);
        long totalSum = 0;
        int fileCount = 0;
        foreach (var file in fileList)
        {
            totalSum += file.Size;
            ++fileCount;
            Console.WriteLine($"File name {file.RelativePath} file size: {file.Size.ToHumanSize(),10}");

        }
        Console.WriteLine($"Total number of files: {fileCount} total sizes: {totalSum.ToHumanSize(),10}");
        Console.WriteLine("Largest Files:");
        foreach (FileEntry file in fileList.OrderByDescending(f => f.Size).Take(3))
        {
            Console.WriteLine($"{file.Size.ToHumanSize(),10}  {file.RelativePath}");
        }

        return 0;
    }
    static int Main(string[] args)
    {
        try
        {
            switch (args)
            {
                case ["scan", var source]:
                    return Scan(source);
                default:
                    PrintUsage();
                    return 1;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return 1;
        }

    }
}