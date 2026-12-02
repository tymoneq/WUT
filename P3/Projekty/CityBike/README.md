# Citi Bike – analiza przejazdów (LINQ)

Aplikacja konsolowa w C# (.NET 10), która wczytuje dane o przejazdach rowerów miejskich
Citi Bike (Nowy Jork) i odpowiada na kilka pytań analitycznych przy pomocy zapytań LINQ.
Wyniki są wyświetlane w konsoli jako tabele i wykresy (Spectre.Console),
a opcjonalnie eksportowane do plików CSV.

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

Z eksportem wyników do CSV:

```bash
dotnet run -c Release -- ../data --export wyniki
```

Pliki CSV trafią do katalogu `wyniki/` (jeśli nie podano nazwy katalogu, domyślnie `wyniki`).

Uwaga: dla pełnego miesiąca (~4,7 mln przejazdów) program potrzebuje ok. 2–3 GB RAM.

## Pytania i odpowiadające im zapytania

Zapytania znajdują się w `Database.cs`, prezentacja wyników w `Report.cs`.

| # | Pytanie | Metoda |
|---|---------|--------|
| 1 | Z których stacji rano (7:00–9:00) ubywa rowerów, a na których się gromadzą? | `CalculateStationDeficit` |
| 2 | Które stacje są najpopularniejsze (starty + końce)? | `MostPopularStations` |
| 3 | Jakie są najpopularniejsze trasy (stacja startowa → końcowa)? | `MostCommonTrails` |
| 4 | Kiedy są godziny szczytu w dni robocze, a kiedy w weekend? | `PeakHoursWeekdayVsWeekend` |
| 5 | Czym różnią się przejazdy członków (member) od użytkowników okazjonalnych (casual)? Czas, typ roweru, weekend, dystans i prędkość | `MemberVsCasual` |
| 6 | Ile przejazdów jest każdego dnia (ze średnią kroczącą 7-dniową)? | `MonthAnalysis` |
| 7 | Jak długo trwają przejazdy (histogram)? | `GenerateTimeHistograms` |
| 8 | Czy w weekend wybiera się inne typy rowerów niż w dni robocze? | `WeekendVsWeekDaysBikePreferences` |
| 9 | Ile jest podejrzanie krótkich przejazdów (< 90 s, powrót na tę samą stację) – potencjalnie usterkowe rowery? | `FaultBikes` |

Dystans w pytaniu 5 to odległość w linii prostej między punktami startu i końca
(wzór haversine na podstawie współrzędnych GPS), liczona tylko dla przejazdów
między różnymi stacjami trwających 2–120 minut.

## Struktura projektu

- `Program.cs` – argumenty wywołania, wczytanie plików z katalogu
- `FileReader.cs` – parsowanie CSV i walidacja wierszy
- `Database.cs` – modele danych (rekordy) i zapytania LINQ
- `Report.cs` – wyświetlanie wyników (Spectre.Console) i eksport do CSV

## Biblioteki

- [CsvHelper](https://www.nuget.org/packages/CsvHelper) – odczyt plików CSV
- [Spectre.Console](https://spectreconsole.net/) – tabele i wykresy w konsoli
