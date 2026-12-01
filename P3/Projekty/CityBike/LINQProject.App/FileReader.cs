namespace LINQProject.APP;

using CsvHelper;

public class ReadAndParseFile
{

    private Database _database;

    private string FillNanDouble(string val)
    {
        if (val == "")
            return "-1";
        return val;
    }

    public ReadAndParseFile(string filePath)
    {

        _database = new Database();
        using var reader = CsvReader.FromFile(filePath);
        while (reader.Read())
        {
            var rideID = reader.GetString("ride_id");
            var rideableType = reader.GetString("rideable_type");
            var startedAt = reader.GetString("started_at");
            var endedAt = reader.GetString("ended_at");
            var startStationName = reader.GetString("start_station_name");
            var startStationID = reader.GetString("start_station_id");
            var endStationName = reader.GetString("end_station_name");
            var endStationID = reader.GetString("end_station_id");
            var startLat = FillNanDouble(reader.GetString("start_lat"));
            var startLng = FillNanDouble(reader.GetString("start_lng"));
            var endLat = FillNanDouble(reader.GetString("end_lat"));
            var endLng = FillNanDouble(reader.GetString("end_lng"));
            var memberCasual = reader.GetString("member_casual");

            var startStation = new Station { StationID = startStationID, StationName = startStationName };
            var endStation = new Station { StationID = endStationID, StationName = endStationName };

            var memberType = _database.GetMemberType(memberCasual);
            var bikeType = _database.GetBikeType(rideableType);

            _database.AddStation(startStation);
            _database.AddStation(endStation);

            if (rideID == "" || startStationID == "" || startedAt == "" || endedAt == "")
            {
                continue;
            }

            var bikeTripRecord = new BikeTrip
            {
                RideID = rideID,
                RideableType = bikeType,
                StartedAt = DateTime.Parse(startedAt),
                EndedAt = DateTime.Parse(endedAt),
                StartStationID = startStationID,
                EndStationID = endStationID,
                StartLatitude = Convert.ToDouble(startLat),
                StartLongitude = Convert.ToDouble(startLng),
                EndLatitude = Convert.ToDouble(endLat),
                EndLongitude = Convert.ToDouble(endLng),
                Member = memberType
            };
            _database.AddBikeTrip(bikeTripRecord);

        }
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
            Console.WriteLine($"DBucket {v.BucketName} TotalRides: {v.TripCount} Percentage: {v.Percentage}");
        }
    }




}