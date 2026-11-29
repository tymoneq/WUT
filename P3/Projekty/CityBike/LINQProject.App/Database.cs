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
        foreach (var (k, v) in _Station)
        {
            Console.WriteLine(v);
        }
    }

}