using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using YouBikeDashboard.Models;

namespace YouBikeDashboard.Services;

internal static class OpenData
{
    public const string DatasetUrl = "https://data.gov.tw/dataset/137993";
    public const string FeedUrl =
        "https://tcgbusfs.blob.core.windows.net/dotapp/youbike/v2/youbike_immediate.json";

    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(20) };

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static DateTimeOffset TaipeiNow => DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8));

    public static async Task<IReadOnlyList<Station>> FetchAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, FeedUrl);
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        using var response = await Client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        return await ParseAsync(stream, cancellationToken).ConfigureAwait(false);
    }

    internal static async Task<IReadOnlyList<Station>> ParseAsync(
        Stream stream, CancellationToken cancellationToken)
    {
        var rows = await JsonSerializer.DeserializeAsync<Station[]>(stream, ReadOptions, cancellationToken)
            .ConfigureAwait(false);

        if (rows is null || rows.Length == 0 || rows.Any(row => row is null
            || string.IsNullOrWhiteSpace(row.Id) || string.IsNullOrWhiteSpace(row.Name)
            || string.IsNullOrWhiteSpace(row.District) || row.Address is null
            || row.ReportedAt is null || row.ServiceCode is not ("0" or "1")
            || row.Rentable < 0 || row.Returnable < 0)
            || rows.Select(row => row.Id).Distinct(StringComparer.Ordinal).Count() != rows.Length)
        {
            throw new JsonException("站點資料為空或格式不正確。");
        }

        return rows;
    }

    public static async Task ExportAsync(string path, IReadOnlyList<Station> rows,
        DateTimeOffset fetchedAt, CancellationToken cancellationToken)
    {
        var export = new
        {
            DataSource = DatasetUrl,
            SourceAgency = "臺北市政府交通局",
            FetchedAt = fetchedAt,
            ExportedAt = TaipeiNow,
            Count = rows.Count,
            Stations = rows
        };

        string temporaryPath = Path.Combine(Path.GetDirectoryName(path)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var output = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 4096, FileOptions.Asynchronous))
            {
                await JsonSerializer.SerializeAsync(output, export, WriteOptions, cancellationToken)
                    .ConfigureAwait(false);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
