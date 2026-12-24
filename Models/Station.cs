using System.Text.Json.Serialization;

namespace YouBikeDashboard.Models;

public sealed class Station
{
    [JsonPropertyName("sno")]
    public required string Id { get; init; }

    [JsonPropertyName("sna")]
    public required string Name { get; init; }

    [JsonPropertyName("sarea")]
    public required string District { get; init; }

    [JsonPropertyName("ar")]
    public required string Address { get; init; }

    [JsonPropertyName("available_rent_bikes")]
    public required int Rentable { get; init; }

    [JsonPropertyName("available_return_bikes")]
    public required int Returnable { get; init; }

    [JsonPropertyName("act")]
    public required string ServiceCode { get; init; }

    [JsonPropertyName("mday")]
    public required string ReportedAt { get; init; }

    [JsonIgnore]
    public string DisplayName => Name.StartsWith("YouBike2.0_", StringComparison.Ordinal)
        ? Name["YouBike2.0_".Length..]
        : Name;

    [JsonIgnore]
    public bool IsOperating => ServiceCode == "1";

    [JsonIgnore]
    public string Status => !IsOperating ? "暫停服務" : Rentable switch
    {
        0 => "無車",
        <= 3 => "車輛偏少",
        _ => "可借車"
    };
}
