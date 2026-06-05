using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Net.Http.Headers;
using System.Net.Mime;
using System.Security.Cryptography;

namespace FileResults;

public static class FileEndpoints
{
    public static void MapFileResults(this WebApplication app)
    {
        // --- Example 1: Basic file download ---

        app.MapGet("/download", () => Results.File("data.bin"));

        // --- Example 2: Returning byte content directly ---

        app.MapGet("/report", () =>
        {
            byte[] pdf = GenerateReport();
            return TypedResults.File(pdf, "application/pdf", "report.pdf");
        });

        // --- Example 3: Stream-based file result ---

        app.MapGet("/stream", (IWebHostEnvironment env) =>
        {
            var path = Path.Combine(env.ContentRootPath, "Data", "stream.txt");
            var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
            return TypedResults.File(stream, "text/plain", "stream.txt");
        });

        // --- Example 4: OpenAPI metadata ---

        app.MapGet("/report-with-metadata", () =>
        {
            byte[] pdf = GenerateReport();
            return TypedResults.File(pdf, "application/pdf", "report.pdf");
        })
        .Produces<byte[]>(StatusCodes.Status200OK, "application/pdf");

        app.MapGet("/stream-with-metadata", (IWebHostEnvironment env) =>
        {
            var path = Path.Combine(env.ContentRootPath, "Data", "stream.txt");
            var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
            return TypedResults.File(stream, "text/plain", "stream.txt");
        })
        .Produces<FileStream>(StatusCodes.Status200OK, "text/plain");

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
