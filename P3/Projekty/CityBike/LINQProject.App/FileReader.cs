namespace LINQProject.App;

using System.Globalization;
using CsvHelper;

public class ReadAndParseFile
{

    private Database _database;

    // Formaty dat w plikach Citi Bike, np. "2026-05-01 15:25:05.732"
    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd HH:mm:ss.fff",
        "yyyy-MM-dd HH:mm:ss",
    ];

    private int _totalRows;
    private int _loadedRows;
    private int _skippedMissingRequired;
    private int _skippedBadDate;
    private int _skippedNegativeDuration;
    private int _skippedMalformedRow;

    private static string? EmptyToNull(string? val)
    {
        return string.IsNullOrWhiteSpace(val) ? null : val.Trim();
    }

    private static bool TryParseDate(string? val, out DateTime result)
    {
        return DateTime.TryParseExact(val, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
    }

    private static double? ParseOptionalDouble(string? val)
    {
        if (string.IsNullOrWhiteSpace(val))
            return null;
        if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && double.IsFinite(result))
            return result;
        return null;
    }

    public BikeType GetBikeType(string? rideableType)
    {
        if (rideableType == null)
        {
            return BikeType.UNKNOWN;
        }
        else if (rideableType == "electric_bike")
        {
            return BikeType.electric_bike;
        }
        else if (rideableType == "classic_bike")
        {
            return BikeType.classic_bike;
        }
        return BikeType.UNKNOWN;
    }

    public MemberType GetMemberType(string? member)
    {
        switch (member)
        {
            case null:
                return MemberType.UNKNOWN;
            case "casual":
                return MemberType.casual;
            case "member":
                return MemberType.member;
            default:
                return MemberType.UNKNOWN;
        }
    }

    public ReadAndParseFile()
    {
        _database = new Database();
    }
    public void ParseFile(string filePath)
    {
        using var reader = CsvReader.FromFile(filePath);
        while (reader.Read())
        {
            _totalRows++;

            string? rideID, rideableType, startedAt, endedAt, startStationName, startStationID,
                endStationName, endStationID, startLat, startLng, endLat, endLng, memberCasual;
            try
            {
                rideID = EmptyToNull(reader.GetString("ride_id"));
                rideableType = EmptyToNull(reader.GetString("rideable_type"));
                startedAt = EmptyToNull(reader.GetString("started_at"));
                endedAt = EmptyToNull(reader.GetString("ended_at"));
                startStationName = EmptyToNull(reader.GetString("start_station_name"));
                startStationID = EmptyToNull(reader.GetString("start_station_id"));
                endStationName = EmptyToNull(reader.GetString("end_station_name"));
                endStationID = EmptyToNull(reader.GetString("end_station_id"));
                startLat = reader.GetString("start_lat");
                startLng = reader.GetString("start_lng");
                endLat = reader.GetString("end_lat");
                endLng = reader.GetString("end_lng");
                memberCasual = EmptyToNull(reader.GetString("member_casual"));
            }
            catch (IndexOutOfRangeException)
            {
                // wiersz ma mniej pól niż nagłówek - pomijamy, nie przerywamy całego wczytywania
                _skippedMalformedRow++;
                continue;
            }

            if (startStationID != null && startStationName != null)
                _database.AddStation(new Station { StationID = startStationID, StationName = startStationName });
            if (endStationID != null && endStationName != null)
                _database.AddStation(new Station { StationID = endStationID, StationName = endStationName });

            // pola wymagane
            if (rideID == null || startStationID == null || startedAt == null || endedAt == null)
            {
                _skippedMissingRequired++;
                continue;
            }

            if (!TryParseDate(startedAt, out var startedAtDate) || !TryParseDate(endedAt, out var endedAtDate))
            {
                _skippedBadDate++;
                continue;
            }

            if (endedAtDate < startedAtDate)
            {
                _skippedNegativeDuration++;
                continue;
            }

            var bikeTripRecord = new BikeTrip
            {
                RideID = rideID,
                RideableType = GetBikeType(rideableType),
                StartedAt = startedAtDate,
                EndedAt = endedAtDate,
                StartStationID = startStationID,
                EndStationID = endStationID,
                StartLatitude = ParseOptionalDouble(startLat),
                StartLongitude = ParseOptionalDouble(startLng),
                EndLatitude = ParseOptionalDouble(endLat),
                EndLongitude = ParseOptionalDouble(endLng),
                Member = GetMemberType(memberCasual)
            };
            _database.AddBikeTrip(bikeTripRecord);
            _loadedRows++;

        }

        PrintLoadSummary();
    }

    private void PrintLoadSummary()
    {
        Console.WriteLine($"Wczytano wierszy: {_totalRows}, poprawnych: {_loadedRows}");
        Console.WriteLine($"  pominięte - brak wymaganych pól:   {_skippedMissingRequired}");
        Console.WriteLine($"  pominięte - niepoprawna data:      {_skippedBadDate}");
        Console.WriteLine($"  pominięte - koniec przed startem:  {_skippedNegativeDuration}");
        Console.WriteLine($"  pominięte - uszkodzony wiersz CSV: {_skippedMalformedRow}");
        Console.WriteLine("-------------------------------------------");
    }

    // ---------- pomocnicze metody do formatowania wyjścia ----------

    private const int LineWidth = 78;

    private static void PrintHeader(string title)
    {
        Console.WriteLine();
        Console.WriteLine(new string('═', LineWidth));
        Console.WriteLine($"  {title}");
        Console.WriteLine(new string('═', LineWidth));
    }

    private static void PrintSubHeader(string title)
    {
        Console.WriteLine();
        Console.WriteLine($"  ▸ {title}");
    }

    private static string Truncate(string text, int max)
    {
        return text.Length <= max ? text : text[..(max - 1)] + "…";
    }

    private static string Bar(double value, double max, int width = 30)
    {
        if (max <= 0)
            return "";
        int len = (int)Math.Round(value / max * width);
        return new string('█', Math.Clamp(len, 0, width));
    }

    private static string BikeName(BikeType type) => type switch
    {
        BikeType.electric_bike => "elektryczny",
        BikeType.classic_bike => "klasyczny",
        _ => "nieznany",
    };

    // ---------- zapytania ----------

    public void LINQQuery()
    {
        var balance = _database.CalculateStationDeficit().ToList();
        var bikeBalances = _database.FaultBikes().ToList();
        var dayOfTheWeekPreferences = _database.WeekendVsWeekDaysBikePreferences().ToList();
        var monthAnalysis = _database.MonthAnalysis().ToList();
        var bucketAnalysis = _database.GenerateTimeHistograms().ToList();
        var commonTrails = _database.MostCommonTrails().ToList();

        PrintStationBalance(balance, 15);
        PrintFaultBikes(bikeBalances);
        PrintWeekPreferences(dayOfTheWeekPreferences);
        PrintMonthAnalysis(monthAnalysis);
        PrintDurationHistogram(bucketAnalysis);
        PrintMostCommonTrails(commonTrails);
        Console.WriteLine();
    }

    private static void PrintStationBalance(List<StationBalance> balance, int top)
    {
        PrintHeader("1. Bilans stacji w godzinach 7:00 - 9:00 (zwroty - wypożyczenia)");
        Console.WriteLine($"  Liczba stacji: {balance.Count}");

        void PrintTable(IEnumerable<StationBalance> rows)
        {
            Console.WriteLine($"  {"Stacja",-44} {"Wyp.",7} {"Zwr.",7} {"Bilans",8}");
            Console.WriteLine($"  {new string('─', 44)} {new string('─', 7)} {new string('─', 7)} {new string('─', 8)}");
            foreach (var v in rows)
                Console.WriteLine($"  {Truncate(v.StationName, 44),-44} {v.Rents,7} {v.Returns,7} {v.NetBalance,8:+#;-#;0}");
        }

        PrintSubHeader($"Top {top} stacji z nadwyżką rowerów");
        PrintTable(balance.Take(top));

        PrintSubHeader($"Top {top} stacji z deficytem rowerów");
        PrintTable(balance.AsEnumerable().Reverse().Take(top));
    }

    private static void PrintFaultBikes(List<FaultBikesBalance> bikeBalances)
    {
        PrintHeader("2. Podejrzanie uszkodzone rowery (przejazd ≤ 1:30 min, ta sama stacja)");
        int total = bikeBalances.Sum(x => x.Count);
        Console.WriteLine($"  {"Typ roweru",-15} {"Liczba",8} {"Udział",8}");
        Console.WriteLine($"  {new string('─', 15)} {new string('─', 8)} {new string('─', 8)}");
        foreach (var v in bikeBalances.OrderByDescending(x => x.Count))
        {
            double pct = total == 0 ? 0 : 100.0 * v.Count / total;
            Console.WriteLine($"  {BikeName(v.BikeType),-15} {v.Count,8} {pct,7:F1}%");
        }
        Console.WriteLine($"  {new string('─', 15)} {new string('─', 8)} {new string('─', 8)}");
        Console.WriteLine($"  {"RAZEM",-15} {total,8}");
    }

    private static void PrintWeekPreferences(List<WeekDaysBikePreferences> prefs)
    {
        PrintHeader("3. Preferencje typu roweru: dni robocze vs weekend");
        var types = prefs.Select(p => p.BikeType).Distinct().OrderBy(t => t).ToList();
        int weekTotal = prefs.Where(p => p.Type == WeekDayType.Week).Sum(p => p.Count);
        int weekendTotal = prefs.Where(p => p.Type == WeekDayType.Weekend).Sum(p => p.Count);

        Console.WriteLine($"  {"Typ roweru",-15} {"Dni robocze",18} {"Weekend",18}");
        Console.WriteLine($"  {new string('─', 15)} {new string('─', 18)} {new string('─', 18)}");
        foreach (var type in types)
        {
            int week = prefs.Where(p => p.BikeType == type && p.Type == WeekDayType.Week).Sum(p => p.Count);
            int weekend = prefs.Where(p => p.BikeType == type && p.Type == WeekDayType.Weekend).Sum(p => p.Count);
            double weekPct = weekTotal == 0 ? 0 : 100.0 * week / weekTotal;
            double weekendPct = weekendTotal == 0 ? 0 : 100.0 * weekend / weekendTotal;
            Console.WriteLine($"  {BikeName(type),-15} {week,10} ({weekPct,4:F1}%) {weekend,10} ({weekendPct,4:F1}%)");
        }
        Console.WriteLine($"  {new string('─', 15)} {new string('─', 18)} {new string('─', 18)}");
        Console.WriteLine($"  {"RAZEM",-15} {weekTotal,10}{"",8} {weekendTotal,10}");
    }

    private static readonly string[] DayNames = ["ndz", "pon", "wt", "śr", "czw", "pt", "sob"];

    private static void PrintMonthAnalysis(List<DayAvgAnalysis> monthAnalysis)
    {
        PrintHeader("4. Liczba przejazdów dziennie (średnia krocząca 7 dni)");
        int max = monthAnalysis.Count == 0 ? 0 : monthAnalysis.Max(x => x.NumberOfRides);
        Console.WriteLine($"  {"Data",-10} {"Dzień",-5} {"Przejazdy",10} {"Śr. 7d",10}  Wykres");
        Console.WriteLine($"  {new string('─', 10)} {new string('─', 5)} {new string('─', 10)} {new string('─', 10)}  {new string('─', 30)}");
        foreach (var v in monthAnalysis)
        {
            string day = DayNames[(int)v.Day.DayOfWeek];
            Console.WriteLine($"  {v.Day:yyyy-MM-dd} {day,-5} {v.NumberOfRides,10} {v.Avg,10:F1}  {Bar(v.NumberOfRides, max)}");
        }
    }

    private static void PrintDurationHistogram(List<DurationBucketStat> buckets)
    {
        PrintHeader("5. Histogram czasu trwania przejazdów");
        double max = buckets.Count == 0 ? 0 : buckets.Max(x => x.Percentage);
        Console.WriteLine($"  {"Przedział",-20} {"Przejazdy",10} {"Udział",8}  Wykres");
        Console.WriteLine($"  {new string('─', 20)} {new string('─', 10)} {new string('─', 8)}  {new string('─', 30)}");
        foreach (var v in buckets)
            Console.WriteLine($"  {v.BucketName,-20} {v.TripCount,10} {v.Percentage,7:F1}%  {Bar(v.Percentage, max)}");
    }

    private static void PrintMostCommonTrails(List<MostCommonBikeTrails> trails)
    {
        PrintHeader($"6. Najpopularniejsze trasy (top {trails.Count})");
        Console.WriteLine($"  {"#",3} {"Stacja startowa",-30} {"Stacja końcowa",-30} {"Przejazdy",9}");
        Console.WriteLine($"  {new string('─', 3)} {new string('─', 30)} {new string('─', 30)} {new string('─', 9)}");
        int i = 1;
        foreach (var v in trails)
        {
            string end = v.StartStation == v.EndStation ? "(ta sama stacja)" : v.EndStation;
            Console.WriteLine($"  {i++,3} {Truncate(v.StartStation, 30),-30} {Truncate(end, 30),-30} {v.Count,9}");
        }
    }
}
