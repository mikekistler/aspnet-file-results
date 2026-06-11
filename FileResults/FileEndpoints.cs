using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Net.Http.Headers;
using System.Net.Mime;
using System.Security.Cryptography;

namespace FileResults;

public static class FileEndpoints
{
    public static void MapFileResults(this WebApplication app)
    {
        // Examples of different File result types

        app.MapGet("/report", () =>
        {
            // TypedResults.File with a byte[] returns a FileContentHttpResult
            byte[] pdf = GenerateReport();
            return TypedResults.File(pdf, "application/pdf", "report.pdf");
        });

        app.MapGet("/download", () =>
        {
            // TypedResults.File with a Stream returns a FileStreamHttpResult
            Stream stream = new MemoryStream("Hello, World!"u8.ToArray());
            return TypedResults.File(stream, "application/octet-stream");
        });

        // Examples with OpenAPI metadata

        // --- Example 3: Range requests and conditional responses (from README) ---

        app.MapGet("/video/{id}", (string id) =>
        {
            var (bytes, lastWriteTime) = GetVideo(id);
            var etag = new EntityTagHeaderValue($"\"{Convert.ToHexString(SHA256.HashData(bytes))}\"");

            return TypedResults.File(
                bytes,
                contentType: "video/mp4",
                fileDownloadName: "video.mp4",
                enableRangeProcessing: true,
                lastModified: lastWriteTime,
                entityTag: etag);
        })
        .Produces<byte[]>(StatusCodes.Status200OK, "video/mp4");
    }

    private static (byte[] bytes, DateTimeOffset lastWriteTime) GetVideo(string id)
    {
        // Simulated video content for demonstration
        var content = $"Simulated video content for id={id}";
        var bytes = System.Text.Encoding.UTF8.GetBytes(content);
        var lastWriteTime = new DateTimeOffset(2025, 6, 15, 10, 30, 0, TimeSpan.Zero);
        return (bytes, lastWriteTime);
    }

    private static byte[] GenerateReport()
    {
        // Simulated PDF content for demonstration
        return System.Text.Encoding.UTF8.GetBytes("%PDF-1.4 simulated report content");
    }
}
