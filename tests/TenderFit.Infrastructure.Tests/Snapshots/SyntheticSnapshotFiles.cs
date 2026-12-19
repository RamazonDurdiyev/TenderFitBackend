using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TenderFit.Infrastructure.Tests.Snapshots;

/// <summary>
/// Writes SYNTHETIC snapshot directories in the fetcher's format (manifest + raw pages with
/// SHA-256), in a temporary root that is deleted on dispose.
/// </summary>
internal sealed class SyntheticSnapshotFiles : IDisposable
{
    public SyntheticSnapshotFiles()
    {
        Root = Path.Combine(Path.GetTempPath(), "tenderfit-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    /// <summary>A SYNTHETIC tender row in the source format (Tashkent local times, raw field names).</summary>
    public static JsonObject TenderRow(long id, string name = "SYNTHETIC maktab mebeli", string? region = "Самарқанд вилояти ", string endDate = "2026-12-21T18:23:11") => new()
    {
        ["id"] = id,
        ["display_no"] = $"2611001{id:D7}",
        ["name"] = name,
        ["start_date"] = "2026-12-14T18:23:11",
        ["end_date"] = endDate,
        ["cost"] = 1882100000.0,
        ["seller_name"] = "SYNTHETIC буюртмачи",
        ["seller_tin"] = "900000001",
        ["region_name"] = region,
        ["district_name"] = "SYNTHETIC тумани",
        ["category_name"] = null,
        ["currency_codeabc"] = "UZS",
        ["type_id"] = 1,
    };

    /// <summary>A SYNTHETIC deal row in the source format.</summary>
    public static JsonObject DealRow(
        long id,
        string? providerInn = "900000100",
        string? providerName = "SYNTHETIC OOO",
        string status = "Баённома шакллантирилган",
        int? participants = 3,
        string dealDate = "2026-11-02T16:34:39") => new()
        {
            ["deal_date"] = dealDate,
            ["deal_id"] = id,
            ["trade_id"] = id + 500000,
            ["display_no"] = $"2611001{id + 500000:D7}",
            ["start_cost"] = 3606053595.0,
            ["deal_cost"] = 3569992073.0,
            ["currency_name"] = "Сум",
            ["participants_count"] = participants,
            ["customer_name"] = "SYNTHETIC буюртмачи",
            ["customer_inn"] = "900000001",
            ["provider_name"] = providerName,
            ["provider_inn"] = providerInn,
            ["deal_status_name"] = status,
            ["category_name"] = "SYNTHETIC мебел xaridi",
        };

    /// <summary>Writes a run and returns its directory.</summary>
    public string WriteRun(
        string runId,
        IReadOnlyList<JsonObject> tenders,
        IReadOnlyList<JsonObject> deals,
        string status = "complete",
        Func<string, string>? corruptSha = null)
    {
        var directory = Path.Combine(Root, runId);
        var entries = new JsonArray();
        AddPage(directory, entries, "tenders", "open", tenders, corruptSha);
        AddPage(directory, entries, "deals-keyword", "01-mebel", deals, corruptSha);

        var manifest = new JsonObject
        {
            ["runId"] = runId,
            ["source"] = "https://etender.uzex.uz",
            ["startedAt"] = "2026-12-19T11:27:19.883Z",
            ["finishedAt"] = status == "complete" ? "2026-12-19T11:27:52.035Z" : null,
            ["status"] = status,
            ["stopReason"] = null,
            ["policy"] = new JsonObject(),
            ["entries"] = entries,
        };
        File.WriteAllText(Path.Combine(directory, "manifest.json"), manifest.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        return directory;
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // Best effort: a leftover temp folder must not fail a test.
        }
    }

    private static void AddPage(string directory, JsonArray entries, string dataset, string query, IReadOnlyList<JsonObject> rows, Func<string, string>? corruptSha)
    {
        var relative = $"raw/{dataset}/{query}/0001.json";
        var path = Path.Combine(directory, "raw", dataset, query, "0001.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var body = new JsonArray([.. rows.Select(row => (JsonNode)row.DeepClone())]).ToJsonString();
        File.WriteAllText(path, body, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        var sha = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(body)));
        entries.Add(new JsonObject
        {
            ["dataset"] = dataset,
            ["query"] = query,
            ["page"] = 1,
            ["file"] = relative,
            ["rows"] = rows.Count,
            ["fetchedAt"] = "2026-12-19T11:27:40.000Z",
            ["sha256"] = corruptSha?.Invoke(sha) ?? sha,
        });
    }
}
