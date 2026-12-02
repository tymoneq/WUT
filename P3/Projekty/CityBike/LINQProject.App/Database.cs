
namespace LINQProject.App;

public enum BikeType : byte
{
    UNKNOWN = 0,
    electric_bike,
    classic_bike,
};

public enum WeekDayType : byte
{
    UNKNOWN = 0,
    Week,
    Weekend,
};


public enum MemberType : byte
{
    UNKNOWN = 0,
    member,
    casual,
}

public sealed record class Station
{
    public required string StationID;
    public required string StationName;
}

public record StationBalance(string StationName, int Rents, int Returns)
{
    public int NetBalance => Returns - Rents;
}
public record FaultBikesBalance(BikeType BikeType, int Count)
{

}
public record DayAvgAnalysis(DateTime Day, int NumberOfRides, double Avg)
{

}

public record WeekDaysBikePreferences(BikeType BikeType, int Count, WeekDayType Type)
{

}

public record MostCommonBikeTrails(string StartStation, string EndStation, int Count)
{

}

public record DurationBucketStat(string BucketName, int TripCount, double Percentage);

public record StationPopularity(string StationName, int Starts, int Ends)
{
    public int Total => Starts + Ends;
}

public record HourlyTraffic(int Hour, double WeekdayAvgPerDay, double WeekendAvgPerDay);

public record MemberTypeStats(
    MemberType Member,
    int TripCount,
    double SharePercent,
    double AvgDurationMin,
    double MedianDurationMin,
    double ElectricPercent,
    double WeekendPercent,
    int PeakHour,
    double AvgDistanceKm,
    double AvgSpeedKmh);

public sealed record class BikeTrip
{
    public required string RideID { get; init; }
    public required BikeType RideableType { get; init; }
    public required DateTime StartedAt { get; init; }
    public required DateTime EndedAt { get; init; }
    public string? StartStationID { get; init; }
    public string? EndStationID { get; init; }
    public double? StartLatitude { get; init; }
    public double? StartLongitude { get; init; }
    public double? EndLatitude { get; init; }
    public double? EndLongitude { get; init; }

    public required MemberType Member { get; init; }
}


public class Database
{
    private readonly Dictionary<string, Station> _Station = [];
    private readonly Dictionary<string, BikeTrip> _BikeTrip = [];

    public void AddStation(Station station)
    {
        var StationID = station.StationID;
        if (string.IsNullOrWhiteSpace(StationID))
            return;

        if (_Station.ContainsKey(StationID))
            return;

        if (string.IsNullOrWhiteSpace(station.StationName))
            return;

        _Station.Add(StationID, station);
    }

    public void AddBikeTrip(BikeTrip trip)
    {
        if (_BikeTrip.ContainsKey(trip.RideID))
        {
            Console.WriteLine("ID already exist");
            return;
        }
        _BikeTrip.Add(trip.RideID, trip);
    }



    public void Print()
    {
        foreach (var (k, v) in _BikeTrip)
        {
            Console.WriteLine(v);
        }
    }

    public IEnumerable<StationBalance> CalculateStationDeficit()
    {
        TimeSpan thresholdMax = new TimeSpan(9, 0, 0);
        TimeSpan thresholdMin = new TimeSpan(7, 0, 0);

        var rents = _BikeTrip.Where(v => !string.IsNullOrWhiteSpace(v.Value.StartStationID))
        .Where(v => v.Value.StartedAt.TimeOfDay >= thresholdMin && v.Value.StartedAt.TimeOfDay <= thresholdMax).GroupBy(v => v.Value.StartStationID).Select(group => new
        {
            group.Key,
            Count = group.Count(),
        });
        var returns = _BikeTrip.Where(v => !string.IsNullOrWhiteSpace(v.Value.EndStationID)).Where(v => v.Value.EndedAt.TimeOfDay >= thresholdMin && v.Value.EndedAt.TimeOfDay <= thresholdMax).GroupBy(v => v.Value.EndStationID).Select(
            group => new
            {
                group.Key,
                Count = group.Count(),
            }
        );

        return rents.Select(
             w => new { w.Key, Rents = w.Count, Returns = 0 })
             .Concat(returns.Select(r => new { r.Key, Rents = 0, Returns = r.Count }))
         .GroupBy(g => g.Key).Where(g => !string.IsNullOrWhiteSpace(g.Key)).Select(b => new StationBalance(
            b.Key!,
            b.Sum(x => x.Rents),
            b.Sum(x => x.Returns)
         )).Join(_Station, v => v.StationName, s => s.Value.StationID, (v, s) => new StationBalance(
            s.Value.StationName,
            v.Rents,
            v.Returns
         )).OrderByDescending(x => x.NetBalance);
    }
    public IEnumerable<FaultBikesBalance> FaultBikes()
    {
        TimeSpan threshold = new TimeSpan(0, 1, 30);
        return _BikeTrip.Where(v => !string.IsNullOrWhiteSpace(v.Value.StartStationID)).Where(v => v.Value.EndedAt - v.Value.StartedAt <= threshold)
       .Where(v => v.Value.StartStationID == v.Value.EndStationID)
       .GroupBy(v => v.Value.RideableType)
       .Select(g => new FaultBikesBalance(
           g.Key,
           g.Count()
       ));
    }

    public IEnumerable<WeekDaysBikePreferences> WeekendVsWeekDaysBikePreferences()
    {
        var weekDays = _BikeTrip.Where(v => v.Value.StartedAt.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
        .GroupBy(v => v.Value.RideableType).Select(
            g => new
            {
                BikeType = g.Key,
                Count = g.Count(),
            }
        );
        var weekendDays = _BikeTrip.Where(v => v.Value.StartedAt.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        .GroupBy(v => v.Value.RideableType).Select(
            g => new
            {
                BikeType = g.Key,
                Count = g.Count(),
            }
        );

        return weekDays.Select(
            w => new { w.BikeType, w.Count, Type = WeekDayType.Week }
        ).Concat(weekendDays.Select(v => new { v.BikeType, v.Count, Type = WeekDayType.Weekend }))
        .Select(b => new WeekDaysBikePreferences(
            b.BikeType,
            b.Count,
            b.Type
        ));
    }

    public IEnumerable<DayAvgAnalysis> MonthAnalysis()
    {
        int window = 7;

        var monthAnalysis = _BikeTrip.GroupBy(v => v.Value.StartedAt.Date)
        .Select(v => new
        {
            Date = v.Key,
            NumberOfRides = v.Count()
        }).OrderBy(v => v.Date).ToList();

        return monthAnalysis.Select((day, index) =>
        {
            int windowStart = Math.Max(index - window + 1, 0);
            int windowSize = index - windowStart + 1;

            double avg = monthAnalysis.Skip(windowStart).Take(windowSize).Average(x => x.NumberOfRides);

            return new DayAvgAnalysis(
                 day.Date,
                day.NumberOfRides,
                Math.Round(avg, 1)
            );

        });
    }

    public IEnumerable<DurationBucketStat> GenerateTimeHistograms()
    {
        int totalRides = _BikeTrip.Count;
        if (totalRides == 0)
            return Enumerable.Empty<DurationBucketStat>();

        var v = _BikeTrip.Select(v => (v.Value.EndedAt - v.Value.StartedAt).TotalMinutes)
        .Where(minutes => minutes >= 0).Select(minutes => minutes switch
        {
            < 5 => "1. Poniżej 5 min",
            < 15 => "2. 5 - 15 min",
            < 30 => "3. 15 - 30 min",
            < 60 => "4. 30 - 60 min",
            _ => "5. Powyżej 60 min"
        }).ToList();
        totalRides = v.Count;

        return v.GroupBy(bucket => bucket).Select(g => new DurationBucketStat(
            g.Key,
            g.Count(),
            Math.Round((double)g.Count() / (double)totalRides * 100, 1)
        )).OrderBy(x => x.BucketName);
    }
    public IEnumerable<MostCommonBikeTrails> MostCommonTrails(int top = 15)
    {
        return _BikeTrip.Where(v => v.Value.EndStationID != null)
        .GroupBy(v => (v.Value.StartStationID, v.Value.EndStationID))
        .Select(v => new
        {
            StartStationID = v.Key.StartStationID,
            EndStationID = v.Key.EndStationID,
            Count = v.Count()
        })
        .Join(_Station, trip => trip.StartStationID, station => station.Value.StationID, (trip, station) => new { trip, StartName = station.Value.StationName })
        .Join(_Station, trip => trip.trip.EndStationID, station => station.Value.StationID, (trip, station) => new MostCommonBikeTrails(
            trip.StartName,
            station.Value.StationName,
            trip.trip.Count
         ))
        .OrderByDescending(t => t.Count)
        .Take(top);
    }

    public IEnumerable<StationPopularity> MostPopularStations(int top = 15)
    {
        var starts = _BikeTrip.Values
            .Where(t => t.StartStationID != null)
            .GroupBy(t => t.StartStationID!)
            .Select(g => new { StationID = g.Key, Starts = g.Count(), Ends = 0 });
        var ends = _BikeTrip.Values
            .Where(t => t.EndStationID != null)
            .GroupBy(t => t.EndStationID!)
            .Select(g => new { StationID = g.Key, Starts = 0, Ends = g.Count() });

        return starts.Concat(ends)
            .GroupBy(x => x.StationID)
            .Select(g => new { StationID = g.Key, Starts = g.Sum(x => x.Starts), Ends = g.Sum(x => x.Ends) })
            .Join(_Station, x => x.StationID, s => s.Key, (x, s) => new StationPopularity(s.Value.StationName, x.Starts, x.Ends))
            .OrderByDescending(x => x.Total)
            .Take(top);
    }
}