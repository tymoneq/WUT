using System.Reflection;

namespace TypeCrafter;

public class ParseException : Exception
{
    public ParseException() { }

    public ParseException(string message)
        : base(message) { }

    public ParseException(string message, Exception innerException)
        : base(message, innerException) { }
}

public static class TypeCrafter
{
    public static T CraftInstance<T>()
    {
        Type instanceType = typeof(T);
        Console.WriteLine($"Constructing instance of type {instanceType}");

        object instance = Activator.CreateInstance(instanceType)!;

        string? userInput;
        foreach (PropertyInfo property in instanceType.GetProperties())
        {
            Console.WriteLine($"Provide a value of type {property.PropertyType.Name} for {property.Name}:");

            if (property.PropertyType == typeof(string))
            {
                userInput = Console.ReadLine();
                property.SetValue(instance, userInput);
                continue;
            }

             MethodInfo? tryParse = property.PropertyType.GetMethod(
                "TryParse",
                BindingFlags.Public | BindingFlags.Static,
                [typeof(string), property.PropertyType.MakeByRefType()]);
                
            if (tryParse == null)
            {
                Console.WriteLine($"Type of property {property.PropertyType.Name} is not parsable.");

                MethodInfo method = property.PropertyType.GetMethod(nameof(CraftInstance))!.MakeGenericMethod(property.PropertyType);
                var complexObject = method.Invoke(null, null);
                property.SetValue(instance, complexObject);

            }


            if (tryParse != null)
            {
                userInput = Console.ReadLine();
                if (userInput == null)
                {
                    throw new ParseException("Couldn't parse input");
                }

                object[]? args = [userInput, null];
                bool ok = (bool)tryParse.Invoke(null, args)!;

                if (ok)
                {
                    property.SetValue(instance, args[1]);
                }
                else
                {
                    throw new ParseException("Couldn't parse input");
                }
            }


        }
        return (T)instance;
    }

}