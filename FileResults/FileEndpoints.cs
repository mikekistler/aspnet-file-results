using Microsoft.Net.Http.Headers;
using System.Net.Mime;
using System.Security.Cryptography;

namespace FileResults;

public static class FileEndpoints
{
    public static void MapFileResults(this WebApplication app)
    {
        // --- Example 1: Basic file download (from README "File result types" section) ---

        app.MapGet("/download", () =>
        {
            byte[] imageBytes = GetImageBytes();
            return TypedResults.File(imageBytes, "image/png", "photo.png");
        })
        .Produces<byte[]>(StatusCodes.Status200OK, "image/png");

        // --- Example 2: Range requests and conditional responses (from README) ---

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

        // --- Example 3: Stream-based file result ---

        app.MapGet("/stream-download", () =>
        {
            var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("Hello from a stream!"));
            return TypedResults.File(stream, MediaTypeNames.Application.Octet, "hello.txt");
        })
        .Produces<byte[]>(StatusCodes.Status200OK, MediaTypeNames.Application.Octet);

        // --- Example 4: Without .Produces() — demonstrates bare OpenAPI output ---

        app.MapGet("/no-metadata", () =>
        {
            byte[] data = System.Text.Encoding.UTF8.GetBytes("No OpenAPI content metadata");
            return TypedResults.File(data, MediaTypeNames.Text.Plain);
        });
    }

    private static byte[] GetImageBytes()
    {
        // Minimal valid 1x1 PNG
        return new byte[]
        {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
            0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
            0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4,
            0x89, 0x00, 0x00, 0x00, 0x0A, 0x49, 0x44, 0x41,
            0x54, 0x78, 0x9C, 0x62, 0x00, 0x00, 0x00, 0x02,
            0x00, 0x01, 0xE5, 0x27, 0xDE, 0xFC, 0x00, 0x00,
            0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42,
            0x60, 0x82
        };
    }

    private static (byte[] bytes, DateTimeOffset lastWriteTime) GetVideo(string id)
    {
        // Simulated video content for demonstration
        var content = $"Simulated video content for id={id}";
        var bytes = System.Text.Encoding.UTF8.GetBytes(content);
        var lastWriteTime = new DateTimeOffset(2025, 6, 15, 10, 30, 0, TimeSpan.Zero);
        return (bytes, lastWriteTime);
    }
}
