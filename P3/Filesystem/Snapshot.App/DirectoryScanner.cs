using System.IO.Enumeration;

namespace Snapshot.App;

class DirectoryScanner
{
    public string RootDirectory { get; }
    protected EnumerationOptions Options { get; }
    protected IReadOnlyList<string> Patterns { get; }
    public string ToRelativePath(string fullPath)
    {
        return Path.GetRelativePath(RootDirectory, fullPath).Replace(Path.DirectorySeparatorChar, '/');

    }

    public bool IsIgnored(string relativePath)
    {

        foreach (string pattern in Patterns)
        {
            if (FileSystemName.MatchesSimpleExpression(pattern, relativePath))
            {
                return true;
            }
        }
        return false;
    }


    public IEnumerable<FileEntry> Scan()
    {
        var root = new DirectoryInfo(RootDirectory);
        foreach (var file in root.EnumerateFiles("*", Options))
        {
            string relativePath = ToRelativePath(file.FullName);
            if (IsIgnored(relativePath))
                continue;

            yield return new FileEntry(relativePath, file.FullName, file.Length, file.LastWriteTime);
        }
    }

    public DirectoryScanner(string rootDirectory, IReadOnlyList<string> ignorePatterns)
    {
        Options = new EnumerationOptions
        {
            RecurseSubdirectories = true, // search the whole tree, not just the top directory
            IgnoreInaccessible = true,    // skip entries we are not allowed to read (the default)
        };
        Patterns = ignorePatterns;
        RootDirectory = Path.GetFullPath(rootDirectory);
    }
}