namespace Nearby.Application.Abstractions;

/// <summary>
/// A plain latitude/longitude pair. Deliberately not a vendor SDK type — every external
/// provider adapter (Infrastructure) maps its own response shape into this before it crosses
/// into Application (constitution Principle XII).
/// </summary>
public readonly record struct GeoCoordinate(double Latitude, double Longitude);
