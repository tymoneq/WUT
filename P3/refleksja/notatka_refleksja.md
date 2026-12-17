# Refleksja, atrybuty, assembly: notatka

Źródła: wykłady 08 (reflection / attributes / assembly) + kod z `TypeCrafter/` i `student/SharpArgs/`.

---

## 1. Refleksja: podstawy

Przestrzenie nazw: `System.Reflection` (+ `System.Reflection.Emit`, czyli generowanie IL, poza zakresem).

Hierarchia: `Assembly` → `Module` (w .NET zawsze 1) → `Type` → `MemberInfo`
(`ConstructorInfo`, `MethodInfo` (oba dziedziczą po `MethodBase`), `PropertyInfo`, `FieldInfo`, `EventInfo`, `ParameterInfo`).

> Refleksja jest **wolna** (sprawdzanie typów w runtime, boxing przez `object[]`, koszt wyszukiwania) i trudna w debugowaniu.

### Pobieranie `Type`

| Sposób | Kiedy |
|---|---|
| `typeof(Person)` | w czasie kompilacji |
| `obj.GetType()` | z instancji (zwraca typ **rzeczywisty**, np. klasy pochodnej) |
| `Type.GetType("Namespace.Person")` | po nazwie, zwraca `null`, jeśli nie znajdzie. Typy spoza bieżącego assembly i CoreLib wymagają nazwy z assembly: `"System.Text.Json.JsonSerializer, System.Text.Json"` |

### Pobieranie składowych

- Wszystkie: `GetMembers()`, `GetProperties()`, `GetFields()`, `GetMethods()`, `GetConstructors()`, `GetEvents()`, `GetNestedTypes()`
- Po nazwie: `GetProperty("X")`, `GetField("_x", flags)`, `GetMethod("M")`, `GetConstructor([typeof(string), ...])`
- **`BindingFlags`**: domyślnie tylko `Public | Instance | Static`. Dla prywatnych:
  ```csharp
  typeof(Person).GetField("_id", BindingFlags.NonPublic | BindingFlags.Instance);
  ```
  Uwaga: jeśli podajesz flagi, musisz podać **oba** wymiary: widoczność (`Public`/`NonPublic`) **i** rodzaj (`Instance`/`Static`), inaczej wynik jest pusty.
- `GetMethod` z sygnaturą (rozróżnia przeciążenia):
  ```csharp
  type.GetMethod("TryParse", BindingFlags.Public | BindingFlags.Static,
                 [typeof(string), type.MakeByRefType()]);   // out T  ->  T&
  ```
- `GetTypeInfo().DeclaredMembers`: bez dziedziczonych, ale z prywatnymi i statycznymi.

### Wywoływanie / dostęp

```csharp
MethodInfo? m = typeof(Person).GetMethod("IsAdult");
bool? r = m?.Invoke(person, []) as bool?;     // statyczna: Invoke(null, args)

ConstructorInfo? c = typeof(Person).GetConstructor([typeof(string), typeof(string), typeof(DateTime?)]);
var p = c?.Invoke(["John", "Doe", null]) as Person;

var p2 = Activator.CreateInstance(typeof(Person), "John", "Doe", DateTime.Now) as Person;
Activator.CreateInstance(t, nonPublic: true);   // pozwala użyć niepublicznego konstruktora bezparametrowego

prop.GetValue(obj);  prop.SetValue(obj, value);
field.GetValue(obj); field.SetValue(obj, value);   // działa też na prywatnych polach
```

**Parametry `out`/`ref` przy `Invoke`**: wartość wraca w tablicy argumentów:
```csharp
object?[] args = [input, null];
bool ok = (bool)tryParse.Invoke(null, args)!;
object? parsed = args[1];          // tu jest wynik "out"
```

### Przyspieszanie: delegaty

```csharp
var isAdult = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), person, method);
isAdult();   // dużo szybsze niż Invoke przy wielu wywołaniach
// Delegate.CreateDelegate(typeof(Action), method, false) zwraca null, gdy sygnatura nie pasuje
```

### `[UnsafeAccessor]` (.NET 8+)

Dostęp do prywatnych składowych bez refleksji, z szybkością bezpośredniego wywołania (runtime generuje ciało `extern`):
```csharp
[UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_id")]
static extern ref string Id(Person p);
Id(person) = "nowe";
```
Rodzaje: `Field`, `StaticField`, `Method`, `StaticMethod`, `Constructor`. Generyki są obsługiwane od .NET 9.

### Typy generyczne

```csharp
Type open = typeof(Dictionary<,>);          // IsGenericTypeDefinition == true, Name == "Dictionary`2"
Type closed = open.MakeGenericType(typeof(string), typeof(int));
object d = Activator.CreateInstance(closed)!;
closed.GetGenericArguments();               // [string, int]
t.GetGenericTypeDefinition() == typeof(IParsable<>)

MethodInfo g = typeof(X).GetMethod("CraftInstance")!.MakeGenericMethod(someType);
g.Invoke(null, null);
```
C# 14: `nameof(List<>)` daje `"List"`.

### Przydatne do sprawdzania typów

- `t.IsSubclassOf(typeof(Base))`: dziedziczenie po klasie (nie działa dla interfejsów, zwraca `false` dla samego `Base`)
- `typeof(IFace).IsAssignableFrom(t)`: działa też dla interfejsów
- `t.GetInterfaces()`, `t.IsAbstract`, `t.IsGenericType`, `t.IsClass`
- Sprawdzenie, czy typ implementuje `IParsable<>`:
  ```csharp
  t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IParsable<>));
  ```

### Trimming / Native AOT

`<PublishTrimmed>` lub `<PublishAot>` usuwa składowe „nieużywane”, więc składowe używane tylko przez refleksję mogą zniknąć. Kompilator ostrzega kodami `IL2026`, `IL2057`, `IL2075`.
Adnotacje: `[DynamicallyAccessedMembers(...)]`, `[RequiresUnreferencedCode]`, `[RequiresDynamicCode]`. Alternatywa: source generatory (`System.Text.Json`, `[GeneratedRegex]`).

---

## 2. Atrybuty

Atrybut to pasywne metadane. Nic nie robią, dopóki ktoś (kompilator, narzędzie, twój kod przez refleksję) ich nie odczyta.

### Parametry

- **pozycyjne** odpowiadają parametrom konstruktora
- **nazwane** (`Name = value`) odpowiadają publicznym właściwościom z setterem lub polom
- argumenty muszą być **stałymi czasu kompilacji**, `typeof(...)` albo jednowymiarowymi tablicami takich wartości (np. nie `decimal`, nie `DateTime`)

```csharp
[Obsolete("Use X instead", UrlFormat = "https://...")]   // pozycyjny + nazwany
```

### Własny atrybut

```csharp
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field,
                AllowMultiple = false,   // domyślnie false
                Inherited = true)]       // domyślnie true
public sealed class FlagAttribute : Attribute
{
    public FlagAttribute(string id, char shortName) { Id = id; Short = shortName; }
    public string Id { get; }            // pozycyjny (tylko get)
    public char Short { get; }
    public string? Long { get; set; }    // nazwany (musi mieć set)
    public string? Help { get; set; }
}
// użycie (sufiks "Attribute" można pominąć):
[Flag("verbose", 'v', Long = "verbose", Help = "...")]
public bool Verbose { get; set; }
```

Zadanie SharpArgs: „opcjonalne” parametry (`Long`, `Help`, `Default`, `Required`) najlepiej zrobić jako **właściwości nazwane**. `Required` ma mieć domyślnie `true`, więc trzeba to ustawić inicjalizatorem lub w konstruktorze (`public bool Required { get; set; } = true;`).

### Odczyt atrybutów (`System.Reflection.CustomAttributeExtensions`)

```csharp
FlagAttribute? f = prop.GetCustomAttribute<FlagAttribute>();          // jeden lub null
IEnumerable<BenchmarkAttribute> all = method.GetCustomAttributes<BenchmarkAttribute>();
bool has = prop.IsDefined(typeof(FlagAttribute));

if (prop.GetCustomAttribute<FlagAttribute>() is { } flag) { ... }   // wzorzec
```

### Cele (targets)

assembly, module, class, struct, interface, enum, delegate, constructor, method, parameter, property, field, event, return, generic parameter.
Jawne cele: `[assembly: ...]`, `[field: ...]` (pole wspierające auto-property), `[return: ...]`, `[method: ...]`.

Wiele atrybutów: `[A, B]` albo `[A] [B]`.

### Atrybuty wbudowane warte zapamiętania

- `[Obsolete(msg, error)]`: ostrzeżenie CS0618 (albo błąd, gdy `error` = `true`)
- `[Conditional("DEBUG")]`: wywołania są usuwane, gdy symbol nie jest zdefiniowany. Metoda musi zwracać `void`.
- Caller info (na parametrach opcjonalnych):
  ```csharp
  void Err(string msg,
           [CallerMemberName] string member = "",
           [CallerFilePath]   string file = "",
           [CallerLineNumber] int line = 0);
  void Assert(bool cond, [CallerArgumentExpression(nameof(cond))] string? expr = null);
  ```

### Atrybuty generyczne (C# 11)

```csharp
class ValidatorAttribute<T> : Attribute where T : IValidator, new() { ... }
[Validator<EmailValidator>]      // OK
[Validator<T>]                   // błąd CS8968: typ musi być znany w czasie kompilacji
```

---

## 3. Assembly

Assembly to plik `.dll` (lub `.exe`; w .NET `.exe` to tylko natywny apphost uruchamiający `.dll`). Zawiera: **kod IL**, **metadane** (typy, składowe, atrybuty, z nich korzysta refleksja), **manifest** (nazwa, wersja, zależności, klucz publiczny) i **zasoby**.

### Pobieranie assembly

```csharp
Assembly.GetEntryAssembly();      // assembly z Main (może być null!)
Assembly.GetExecutingAssembly();  // assembly z aktualnie wykonywanym kodem
Assembly.GetCallingAssembly();
Assembly.GetAssembly(typeof(X));  // lub typeof(X).Assembly

assembly.GetTypes();              // wszystkie typy
assembly.ExportedTypes;           // tylko publiczne
```

> **Pułapka (SharpArgs)**: w bibliotece `GetExecutingAssembly()` zwraca assembly biblioteki, a nie programu. Do skanowania modeli użytkownika w `Main` użyj `GetEntryAssembly()` albo `typeof(Program).Assembly`.

Wzorzec: znajdź wszystkie typy dziedziczące po klasie bazowej i je zwaliduj:
```csharp
var errors = new List<Exception>();
foreach (var t in assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(SharpOptions)) && !t.IsAbstract))
{
    try { ((SharpOptions)Activator.CreateInstance(t)!).ValidateModel(); }
    catch (SharpArgsException e) { errors.Add(e); }
}
if (errors.Count > 0) throw new AggregateException(errors);
// odbiór: foreach (var inner in ex.InnerExceptions) ...
```

### Zasoby osadzone

```xml
<EmbeddedResource Include="lorem.txt" />
```
```csharp
using Stream? s = assembly.GetManifestResourceStream("NazwaNamespace.lorem.txt"); // null, jeśli brak
```
Lokalizacja: `Resources.resx`, `Resources.pl.resx` (każda kultura trafia do osobnego satellite assembly):
```csharp
var rm = new ResourceManager("Ns.Resources", typeof(Program).Assembly);
string? s = rm.GetString("greeting");   // kultura z Thread.CurrentThread.CurrentUICulture
```

### `AssemblyLoadContext` (ALC)

Izoluje ładowanie assembly. Pozwala rozwiązać konflikty wersji (host i plugin chcą różnych wersji tej samej biblioteki) i **wyładować** assembly.

- `AssemblyLoadContext.Default` to kontekst domyślny, `AssemblyLoadContext.GetLoadContext(asm)` zwraca kontekst danego assembly
- `new AssemblyLoadContext("Plugins", isCollectible: true)` → można wywołać `Unload()`
- Ładowanie: `LoadFromAssemblyPath(path)`, `LoadFromStream(stream, pdb)`, `LoadFromAssemblyName(name)`

Kolejność rozwiązywania `LoadFromAssemblyName`:
1. jeśli assembly jest już załadowane, zostaje zwrócone
2. wywoływana jest nadpisana metoda `Load` kontekstu
3. jeśli zwróciła `null`, próbuje kontekst domyślny (`.deps.json` lub katalog bazowy)
4. odpalane jest zdarzenie `Resolving` (najpierw w Default, potem w oryginalnym kontekście)
5. jeśli nadal brak, leci `FileNotFoundException`

Własny kontekst dla pluginów:
```csharp
class PluginLoadContext(string pluginPath, bool collectible)
    : AssemblyLoadContext(name: pluginPath, isCollectible: collectible)
{
    private readonly AssemblyDependencyResolver _resolver = new(pluginPath);
    protected override Assembly? Load(AssemblyName name)
        => _resolver.ResolveAssemblyToPath(name) is { } p ? LoadFromAssemblyPath(p) : null;
}
```
Host:
```csharp
Assembly asm = ctx.LoadFromAssemblyPath(fullPath);
Type t = asm.ExportedTypes.Single(t => typeof(ITextPlugin).IsAssignableFrom(t));
var plugin = Activator.CreateInstance(t) as ITextPlugin;
...
finally { if (ctx.IsCollectible) ctx.Unload(); }
```
Csproj pluginu: `<EnableDynamicLoading>true</EnableDynamicLoading>`, a referencja do wspólnego kontraktu z `<Private>false</Private>` i `<ExcludeAssets>runtime</ExcludeAssets>`. Dzięki temu interfejs `ITextPlugin` jest jednym typem (kopią hosta). W przeciwnym razie są dwa różne typy i `IsAssignableFrom` zwraca `false`.

---

## 4. Ściąga z labów

### TypeCrafter: tworzenie obiektu z wejścia użytkownika

1. `Activator.CreateInstance(typeof(T))` (wymaga konstruktora bezparametrowego)
2. `foreach (var p in type.GetProperties())`
3. `string` → `p.SetValue(obj, Console.ReadLine())`
4. Inne typy: szukaj `TryParse(string, out T)` przez `GetMethod(..., [typeof(string), p.PropertyType.MakeByRefType()])`, wywołaj `Invoke(null, args)` i weź `args[1]`
5. Brak `TryParse` (typ złożony, np. `Customer` w `Invoice`) → rekurencja przez `MakeGenericMethod(p.PropertyType)` na **`typeof(TypeCrafter).GetMethod(nameof(CraftInstance))`**

Uwaga, w obecnym kodzie `TypeCrafter.cs`: `GetMethod(nameof(CraftInstance))` jest wołane na `property.PropertyType`, czyli szuka metody w `Customer`, a nie w `TypeCrafter`. Dostaje `null`, więc leci `NullReferenceException`. (`int`, `decimal`, `Guid` mają `TryParse(string, out T)`, więc te działają.)

### SharpArgs: kluczowe wywołania

| Etap | API |
|---|---|
| 1. Atrybuty | `[AttributeUsage]`, dziedziczenie po `Attribute`, pozycyjne lub nazwane |
| 2. Walidacja | `GetType().GetProperties()`, `GetCustomAttribute<T>()`, `PropertyType == typeof(bool)`, `GetInterfaces()` + `GetGenericTypeDefinition() == typeof(IParsable<>)` |
| 3. Skan assembly | `assembly.GetTypes()`, `IsSubclassOf`, `Activator.CreateInstance`, `AggregateException` |
| 4. Parser | słowniki `char → PropertyInfo` i `string → PropertyInfo`, `new T()` lub `Activator.CreateInstance<T>()`, `prop.SetValue(obj, true)` |

Wewnątrz klasy bazowej `GetType()` zwraca typ **pochodny**, więc `SharpOptions` widzi właściwości modelu użytkownika.
