namespace WhereIsBackyardBuilder;

public static class GeoCalculator
{
    private const double EarthRadiusMeters = 6_371_000;

    public static double ComputeBearing(double userLat, double userLon, double targetLat, double targetLon)
    {
        var lat1 = ToRadians(userLat);
        var lat2 = ToRadians(targetLat);
        var dLon = ToRadians(targetLon - userLon);

        var x = Math.Sin(dLon) * Math.Cos(lat2);
        var y = Math.Cos(lat1) * Math.Sin(lat2) - Math.Sin(lat1) * Math.Cos(lat2) * Math.Cos(dLon);

        return (ToDegrees(Math.Atan2(x, y)) + 360) % 360;
    }

    public static double ComputeDistance(double userLat, double userLon, double targetLat, double targetLon)
    {
        var lat1 = ToRadians(userLat);
        var lat2 = ToRadians(targetLat);
        var dLat = ToRadians(targetLat - userLat);
        var dLon = ToRadians(targetLon - userLon);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(lat1) * Math.Cos(lat2)
              * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        return EarthRadiusMeters * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
    private static double ToDegrees(double radians) => radians * 180 / Math.PI;
}
