# Citi Bike – analiza przejazdów (LINQ)

Aplikacja konsolowa w C# (.NET 10), która wczytuje dane o przejazdach rowerów miejskich
Citi Bike (Nowy Jork) i odpowiada na kilka pytań analitycznych przy pomocy zapytań LINQ.
Wyniki są wypisywane na standardowe wyjście jako sformatowane tabele
z prostymi wykresami słupkowymi rysowanymi znakami `█`.

## Dane

Dane można pobrać ze strony **https://citibikenyc.com/system-data**
(link „Citi Bike Trip Histories” → np. `202605-citibike-tripdata.zip`).

Po rozpakowaniu pliki `.csv` należy umieścić w jednym katalogu, np. `data/`:

```
CityBike/
├── data/
│   ├── 202605-citibike-tripdata_1.csv
│   └── ...
└── LINQProject.App/
```

Program wczytuje wszystkie pliki `.csv` z podanego katalogu. Wiersze z brakującymi
wymaganymi polami, niepoprawną datą lub końcem przejazdu przed startem są pomijane
(podsumowanie jest wypisywane po wczytaniu każdego pliku).

## Uruchomienie

Wymagany .NET SDK 10.

```bash
cd LINQProject.App
dotnet run -c Release -- ../data
```

Uwaga: dla pełnego miesiąca (~4,7 mln przejazdów) program potrzebuje ok. 2–3 GB RAM.

## Pytania i odpowiadające im zapytania

Zapytania znajdują się w `Database.cs`, prezentacja wyników w `FileReader.cs`
(metoda `LINQQuery` i metody pomocnicze `Print…`). Sekcje są wypisywane w kolejności z tabeli.

| # | Pytanie | Metoda | Prezentacja |
|---|---------|--------|-------------|
| 1 | Z których stacji rano (7:00–9:00) ubywa rowerów, a na których się gromadzą? | `CalculateStationDeficit` | 15 stacji z największą nadwyżką i 15 z największym deficytem |
| 2 | Ile jest podejrzanie krótkich przejazdów (≤ 90 s, powrót na tę samą stację) – potencjalnie usterkowe rowery? | `FaultBikes` | tabela wg typu roweru z udziałem % i sumą |
| 3 | Czy w weekend wybiera się inne typy rowerów niż w dni robocze? | `WeekendVsWeekDaysBikePreferences` | tabela typ roweru × (dni robocze, weekend) z udziałem % |
| 4 | Ile przejazdów jest każdego dnia (ze średnią kroczącą 7-dniową)? | `MonthAnalysis` | tabela dzienna z wykresem słupkowym |
| 5 | Jak długo trwają przejazdy (histogram)? | `GenerateTimeHistograms` | przedziały czasu z udziałem % i wykresem słupkowym |
| 6 | Jakie są najpopularniejsze trasy (stacja startowa → końcowa)? | `MostCommonTrails` | top 15 tras; trasy kończące się na stacji startowej oznaczone „(ta sama stacja)” |

W `Database.cs` jest też metoda `MostPopularStations` (najpopularniejsze stacje: starty + końce),
której wyniki nie są obecnie wyświetlane.

## Przykładowy fragment wyniku

```
══════════════════════════════════════════════════════════════════════════════
  5. Histogram czasu trwania przejazdów
══════════════════════════════════════════════════════════════════════════════
  Przedział             Przejazdy   Udział  Wykres
  ──────────────────── ────────── ────────  ──────────────────────────────
  1. Poniżej 5 min         996994    21.2%  █████████████
  2. 5 - 15 min           2367444    50.5%  ██████████████████████████████
  3. 15 - 30 min           997194    21.3%  █████████████
  4. 30 - 60 min           282855     6.0%  ████
  5. Powyżej 60 min         47949     1.0%  █
```

## Struktura projektu

- `Program.cs` – argumenty wywołania, wczytanie plików `.csv` z katalogu
- `FileReader.cs` – parsowanie CSV, walidacja wierszy i wypisywanie wyników zapytań
- `Database.cs` – modele danych (rekordy) i zapytania LINQ

## Biblioteki

- [CsvHelper](https://www.nuget.org/packages/CsvHelper) – odczyt plików CSV
