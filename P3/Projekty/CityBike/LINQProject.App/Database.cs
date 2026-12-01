using System.ComponentModel;
using System.Linq.Expressions;

namespace LINQProject.APP;

public enum BikeType : byte
{
    UNKNOWN = 0,
    electric_bike,
    classic_bike,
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

public record StationBalance(string StationId, int Rents, int Returns)
{
    public int NetBalance => Returns - Rents;
}
public record FaultBikesBalance(BikeType BikeType, int Count)
{

}

public sealed record class BikeTrip
{
    public required string RideID { get; init; }
    public required BikeType RideableType { get; init; }
    public required DateTime StartedAt { get; init; }
    public required DateTime EndedAt { get; init; }
    public string? StartStationID { get; init; }
    public string? EndStationID { get; init; }
    public double StartLatitude { get; init; }
    public double StartLongitude { get; init; }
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
        if (StationID == null)
            return;

        if (_Station.ContainsKey(StationID))
            return;

        if (station.StationName == null)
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

        var rents = _BikeTrip.Where(v => !string.IsNullOrWhiteSpace(v.Value.StartStationID)).Where(v => v.Value.StartedAt.TimeOfDay >= thresholdMin && v.Value.StartedAt.TimeOfDay <= thresholdMax).GroupBy(v => v.Value.StartStationID).Select(group => new
        {
            Key = group.Key,
            Count = group.Count(),
        });
        var returns = _BikeTrip.Where(v => !string.IsNullOrWhiteSpace(v.Value.StartStationID)).Where(v => v.Value.StartedAt.TimeOfDay >= thresholdMin && v.Value.StartedAt.TimeOfDay <= thresholdMax).GroupBy(v => v.Value.EndStationID).Select(
            group => new
            {
                Key = group.Key,
                Count = group.Count(),
            }
        );

        return rents.Select(
             w => new { w.Key, Rents = w.Count, Returns = 0 })
             .Concat(returns.Select(r => new { r.Key, Rents = 0, Returns = r.Count }))
         .GroupBy(g => g.Key).Select(b => new StationBalance(
            b.Key,
            b.Sum(x => x.Rents),
            b.Sum(x => x.Returns)
         ));
    }
    public IEnumerable<FaultBikesBalance> FaultBikes()
    {
        TimeSpan threshold = new TimeSpan(0, 1, 30);
        return _BikeTrip.Where(v => !string.IsNullOrWhiteSpace(v.Value.StartStationID)).Where(v => v.Value.StartedAt.TimeOfDay + threshold >= v.Value.EndedAt.TimeOfDay)
       .Where(v => v.Value.StartStationID == v.Value.EndStationID)
       .GroupBy(v => v.Value.RideableType)
       .Select(g => new FaultBikesBalance(
           g.Key,
           g.Count()
       ));
    }

}