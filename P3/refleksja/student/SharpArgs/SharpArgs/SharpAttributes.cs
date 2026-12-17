namespace SharpArgs;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class FlagAttribute : Attribute
{

    public string Id { get; }
    public char Short { get; }
    public string? Long { get; set; }
    public string? Help { get; set; }

    public FlagAttribute(string id, char short_, string? long_ = null, string? help = null)
    {
        Id = id;
        Short = short_;
        Long = long_;
        Help = help;
    }

};


[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
public sealed class OptionAttribute : Attribute
{
    public string Id { get; }
    public char Short { get; }
    public string? Long { get; set; }
    public string? Default { get; set; }
    public bool Required { get; set; }
    public string? Help { get; set; }

    public OptionAttribute(string id, char _short)
    {
        Id = id;
        Short = _short;
    }

}