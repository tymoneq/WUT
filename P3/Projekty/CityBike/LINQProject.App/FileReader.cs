namespace LINQProject.APP;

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

    // Puste lub niepoprawne pole -> null (a nie 0 / -1)
    private static double? ParseOptionalDouble(string? val)
    {
        if (string.IsNullOrWhiteSpace(val))
            return null;
        if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && double.IsFinite(result))
            return result;
        return null;
    }

    public ReadAndParseFile(string filePath)
    {

        _database = new Database();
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
                RideableType = _database.GetBikeType(rideableType),
                StartedAt = startedAtDate,
                EndedAt = endedAtDate,
                StartStationID = startStationID,
                EndStationID = endStationID,
                StartLatitude = ParseOptionalDouble(startLat),
                StartLongitude = ParseOptionalDouble(startLng),
                EndLatitude = ParseOptionalDouble(endLat),
                EndLongitude = ParseOptionalDouble(endLng),
                Member = _database.GetMemberType(memberCasual)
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

    public void LINQQuery()
    {
        var balance = _database.CalculateStationDeficit();
        var bikeBalances = _database.FaultBikes();
        var dayOfTheWeekPreferences = _database.WeekendVsWeekDaysBikePreferences();
        var monthAnalysis = _database.MonthAnalysis();
        var bucketAnalysis = _database.GenerateTimeHistograms();
        foreach (var v in balance)
        {
            Console.WriteLine($"StationID: {v.StationId} balance: {v.NetBalance}");
        }
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        foreach (var v in bikeBalances)
        {
            Console.WriteLine($"BikeType: {v.BikeType} balance: {v.Count}");
        }
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        foreach (var v in dayOfTheWeekPreferences)
        {
            Console.WriteLine($"BikeType: {v.BikeType} balance: {v.Count} WeekDayType {v.Type}");
        }
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        foreach (var v in monthAnalysis)
        {
            Console.WriteLine($"Day of the Month: {v.Day} TotalRides: {v.NumberOfRides} AVG: {v.Avg}");
        }
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("-------------------------------------------");
        foreach (var v in bucketAnalysis)
        {
            Console.WriteLine($"Bucket {v.BucketName} TotalRides: {v.TripCount} Percentage: {v.Percentage}");
        }
    }




}