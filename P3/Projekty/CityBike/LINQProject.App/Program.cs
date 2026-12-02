namespace LINQProject.App;

class Program
{
    static private void LoadFilesFromDir(string dataDir, ReadAndParseFile parser)
    {
        if (!Directory.Exists(dataDir))
        {
            throw new Exception("[X] Error dataDir is not a directory");
        }
        foreach (var file in Directory.EnumerateFiles(dataDir))
        {
            var stats = new FileInfo(file);
            if (stats.Exists && stats.Extension == ".csv")
            {
                parser.ParseFile(file);
            }
        }
    }

    static void Main(string[] argv)
    {
        if (argv == null || argv.Length == 0)
        {
            Console.WriteLine("Użycie: dotnet run -- <katalog_z_plikami_csv>");
            return;
        }

        var parseFile = new ReadAndParseFile();
        LoadFilesFromDir(argv[0], parseFile);


        parseFile.LINQQuery();

    }

}