using Nearby.Application.Abstractions;

namespace Nearby.TestSupport;

/// <summary>
/// A simple Haversine distance calculator used only by the fake providers to filter their own
/// in-memory seed data. NOT the production distance strategy — production distance/radius
/// filtering uses SQL Server's <c>geography.STDistance()</c> (plan.md §9); this exists solely so
/// the fake can behave plausibly without a database.
/// </summary>
public static class HaversineDistance
{
    private const double EarthRadiusKm = 6371.0;

    public static double Kilometers(GeoCoordinate a, GeoCoordinate b)
    {
        var dLat = ToRadians(b.Latitude - a.Latitude);
        var dLng = ToRadians(b.Longitude - a.Longitude);

        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
            + Math.Cos(ToRadians(a.Latitude)) * Math.Cos(ToRadians(b.Latitude))
            * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);

        return EarthRadiusKm * 2 * Math.Atan2(Math.Sqrt(h), Math.Sqrt(1 - h));
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
}
