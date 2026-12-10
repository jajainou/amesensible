using AmeSensible.Domain.Exceptions;

namespace AmeSensible.Domain.ValueObjects;

public sealed class GpsCoordinate : ValueObject
{
    private const double EarthRadiusInMeters = 6376500.0;
    private const double DegreesToRadians = Math.PI / 180.0;
    private const double RadiansToDegrees = 180.0 / Math.PI;

    /// <summary>
    /// Number of decimals kept by <see cref="Blur"/>: 3 decimals ≈ 110 m in latitude.
    /// </summary>
    public const int BlurredDecimals = 3;

    public GpsCoordinate(double latitude, double longitude)
    {
        if (double.IsNaN(latitude) || latitude is < -90 or > 90)
            throw new DomainException("gps.invalid-latitude", "Latitude must be between -90 and 90.");
        if (double.IsNaN(longitude) || longitude is < -180 or > 180)
            throw new DomainException("gps.invalid-longitude", "Longitude must be between -180 and 180.");

        Latitude = latitude;
        Longitude = longitude;
    }

    public double Latitude { get; private set; }
    public double Longitude { get; private set; }

    protected override IEnumerable<object?> GetAtomicValues()
    {
        yield return Latitude;
        yield return Longitude;
    }

    /// <summary>
    /// Great-circle distance in meters (haversine formula).
    /// </summary>
    public double DistanceTo(GpsCoordinate other)
    {
        var lat1 = Latitude * DegreesToRadians;
        var lat2 = other.Latitude * DegreesToRadians;
        var deltaLat = lat2 - lat1;
        var deltaLon = (other.Longitude - Longitude) * DegreesToRadians;

        var a = Math.Pow(Math.Sin(deltaLat / 2.0), 2.0)
              + Math.Cos(lat1) * Math.Cos(lat2) * Math.Pow(Math.Sin(deltaLon / 2.0), 2.0);

        return EarthRadiusInMeters * (2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a)));
    }

    /// <summary>
    /// Distance in meters between two coordinates.
    /// </summary>
    public static double operator -(GpsCoordinate gps1, GpsCoordinate gps2) => gps1.DistanceTo(gps2);

    /// <summary>
    /// Approximate position (~100 m grid) used to protect the privacy of vulnerable people.
    /// </summary>
    public GpsCoordinate Blur() =>
        new(Math.Round(Latitude, BlurredDecimals, MidpointRounding.AwayFromZero),
            Math.Round(Longitude, BlurredDecimals, MidpointRounding.AwayFromZero));

    /// <summary>
    /// Bounding box (in degrees) containing every point within <paramref name="distanceInMeters"/>.
    /// </summary>
    public (double MinLat, double MaxLat, double MinLon, double MaxLon) GetBoundingBox(double distanceInMeters)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distanceInMeters);

        // angular distance in radians on a great circle
        var radDist = distanceInMeters / EarthRadiusInMeters;
        var radLat = Latitude * DegreesToRadians;
        var radLon = Longitude * DegreesToRadians;

        var minLat = (radLat - radDist) * RadiansToDegrees;
        var maxLat = (radLat + radDist) * RadiansToDegrees;

        // Near the poles (or for huge distances) the longitude range covers the whole globe.
        var sinRatio = Math.Sin(radDist) / Math.Cos(radLat);
        if (minLat <= -90 || maxLat >= 90 || double.IsNaN(sinRatio) || Math.Abs(sinRatio) >= 1)
            return (Math.Max(minLat, -90), Math.Min(maxLat, 90), -180, 180);

        var deltaLon = Math.Asin(sinRatio);
        var minLon = (radLon - deltaLon) * RadiansToDegrees;
        var maxLon = (radLon + deltaLon) * RadiansToDegrees;

        // Crossing the antimeridian: keep a (slightly larger) contiguous range.
        if (minLon < -180 || maxLon > 180)
            return (minLat, maxLat, -180, 180);

        return (minLat, maxLat, minLon, maxLon);
    }
}
