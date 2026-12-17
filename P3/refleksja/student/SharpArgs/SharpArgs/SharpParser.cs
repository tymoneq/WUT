using System.Reflection;

namespace SharpArgs;

/// <summary>
/// A parser for command-line arguments that populates an options model.
/// </summary>
/// <typeparam name="T">The type of the options model, which must inherit from <see cref="SharpOptions"/>.</typeparam>
public class SharpParser<T>
    where T : SharpOptions, new()
{
    private readonly Dictionary<char, PropertyInfo> ShortFlags = new();
    private readonly Dictionary<string, PropertyInfo> LongFlags = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="SharpParser{T}"/> class.
    /// </summary>
    public SharpParser()
    {
        new T().ValidateModel();

        foreach (var property in typeof(T).GetProperties())
        {
            if (property.GetCustomAttribute<FlagAttribute>() is not { } flag)
            {
                continue;
            }
            ShortFlags[flag.Short] = property;
            LongFlags[flag.Long ?? flag.Id] = property;
        }
    }

    /// <summary>
    /// Parses the command-line arguments and populates a new instance of the options model.
    /// </summary>
    /// <param name="args">The command-line arguments to parse.</param>
    /// <returns>A <see cref="ParseResult{T}"/> containing the populated options object and any errors.</returns>
    public ParseResult<T> Parse(string[] args)
    {
        var result = new T();
        var Errors = new List<string>();
        foreach (var arg in args)
        {
            if (arg.StartsWith("--"))
            {
                var key = arg[2..];
                if (!LongFlags.ContainsKey(key))
                {
                    Errors.Add($"Unknown option {arg}.");
                    continue;
                }
                var prop = LongFlags[key];
                prop.SetValue(result, true);
            }
            else if (arg.StartsWith("-"))
            {
                char key = arg[1];
                if (!ShortFlags.ContainsKey(key))
                {
                    Errors.Add($"Unknown option {arg}.");
                    continue;
                }
                var prop = ShortFlags[key];
                prop.SetValue(result, true);
            }
            else
            {
                Errors.Add($"Unknown option {arg}.");
            }
        }

        if (Errors.Count > 0)
        {
            return new ParseResult<T>(Errors);
        }
        return new ParseResult<T>(result);



    }
}