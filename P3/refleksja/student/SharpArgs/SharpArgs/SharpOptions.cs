using System.Reflection;
using SharpArgs.Exceptions;

namespace SharpArgs;

/// <summary>
/// An abstract base class for defining command-line option models.
/// Provides validation logic for flag and options.
/// </summary>
public abstract class SharpOptions
{
    private readonly List<PropertyInfo> _properties = [];

    public SharpOptions()
    {
        _properties = [.. GetType().GetProperties()];
    }

    /// <summary>
    /// Validates all properties marked with the <see cref="FlagAttribute"/>.
    /// </summary>
    /// <exception cref="InvalidTypeException">Thrown if a flag property is not of type <see cref="bool"/>.</exception>
    /// <exception cref="DuplicateValuesException{T}">Thrown if duplicate short names are found among flags.</exception>
    public virtual void ValidateFlags()
    {
        HashSet<char> duplicateSet = new HashSet<char>();

        foreach (var property in _properties)
        {

            if (property.GetCustomAttribute<FlagAttribute>() is { } flag)
            {
                if (property.PropertyType != typeof(bool))
                {
                    throw new InvalidTypeException(property.PropertyType);
                }
                if (duplicateSet.Contains(flag.Short))
                {
                    throw new DuplicateValuesException<char>([flag.Short]);
                }
                duplicateSet.Add(flag.Short);
            }
        }
    }

    /// <summary>
    /// Validates all properties marked with the <see cref="OptionAttribute"/>
    /// </summary>
    /// <exception cref="InvalidTypeException">Thrown if an option property's type is not a <see cref="string"/> and does not implement <see cref="IParsable{TSelf}"/>.</exception>
    public virtual void ValidateOptions()
    {
        foreach (var property in _properties)
        {
            if (property.GetCustomAttribute<OptionAttribute>() is not null)
            {
                if (typeof(string) == property.PropertyType)
                {
                    continue;
                }
                if (property.PropertyType.GetInterfaces().Any(s => s.IsGenericType && s.GetGenericTypeDefinition() == typeof(IParsable<>)))
                {
                    continue;
                }
                throw new InvalidTypeException(property.PropertyType);
            }
        }
    }

    /// <summary>
    /// Validates the entire options model by calling all individual validation methods.
    /// </summary>
    public void ValidateModel()
    {
        ValidateFlags();
        ValidateOptions();
    }
}