using System.Net;
using System.Text.Json;

namespace TenderFit.Api.Tests;

internal static class JsonAssert
{
    public static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(expected == response.StatusCode, $"Expected {(int)expected}, got {(int)response.StatusCode}: {body}");
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    /// <summary>Asserts the error envelope and returns its details as (path, issue) pairs.</summary>
    public static async Task<(string Path, string Issue)[]> ErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var json = await ReadAsync(response, status);
        Assert.Equal(["error"], json.EnumerateObject().Select(property => property.Name));
        var error = json.GetProperty("error");
        Assert.Equal(code, error.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("message").GetString()));
        return [.. error.GetProperty("details").EnumerateArray()
            .Select(detail => (detail.GetProperty("path").GetString() ?? string.Empty, detail.GetProperty("issue").GetString() ?? string.Empty))];
    }

    public static string Str(this JsonElement element, string name) => element.GetProperty(name).GetString() ?? string.Empty;
}
