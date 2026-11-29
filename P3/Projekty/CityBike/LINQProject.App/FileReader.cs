namespace LINQProject.APP;

using CsvHelper;

public class ReadAndParseFile
{

    private Database _database;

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
            var startLat = reader.GetString("start_lat");
            var startLng = reader.GetString("start_lng");
            var endLat = reader.GetString("end_lat");
            var endLng = reader.GetString("end_lng");
            var memberCasual = reader.GetString("member_casual");

            var startStation = new Station { StationID = startStationID, StationName = startStationName };
            var endStation = new Station { StationID = endStationID, StationName = endStationName };

            var memberType = _database.GetMemberType(memberCasual);
            var bikeType = _database.GetBikeType(rideableType);

            _database.AddStation(startStation);
            _database.AddStation(endStation);

            if (startLat == "")
            {
                startLat = "-1";
            }
            if (startLng == "")
            {
                startLng = "-1";
            }
            if (endLat == "")
            {
                endLat = "-1";
            }
            if (endLng == "")
            {
                endLng = "-1";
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

        _database.Print();

    }




}