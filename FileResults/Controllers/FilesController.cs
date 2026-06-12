using Microsoft.AspNetCore.Mvc;
using System.Net.Mime;

namespace FileResults.Controllers;

[ApiController]
[Route("[controller]")]
public class FilesController : ControllerBase
{
    // -------- Examples of different File result types ---------

    [HttpGet("report")]
    public FileContentResult Report()
    {
        // File() with a byte[] returns a FileContentResult
        byte[] pdf = GenerateReport();
        return File(pdf, "application/pdf", "report.pdf");
    }

    [HttpGet("download")]
    public FileStreamResult Download()
    {
        // File() with a Stream returns a FileStreamResult
        Stream stream = new MemoryStream("Hello, World!"u8.ToArray());
        return File(stream, "application/octet-stream");
    }

    // -------- Examples with OpenAPI metadata ---------

    [HttpGet("image")]
    // Use FileContentResult to produce the correct schema in OpenAPI (format: binary)
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, MediaTypeNames.Image.Bmp)]
    public FileContentResult Image()
    {
        // A 1x1 red pixel BMP (bitmap header + single pixel)
        byte[] data = [0x42, 0x4D, 0x1E, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
                       0x1A, 0x00, 0x00, 0x00, 0x0C, 0x00, 0x00, 0x00, 0x01, 0x00,
                       0x01, 0x00, 0x01, 0x00, 0x18, 0x00, 0x00, 0x00, 0xFF, 0x00];
        return File(data, "image/bmp", "pixel.bmp");
    }

    [HttpGet("text")]
    [ProducesResponseType<string>(StatusCodes.Status200OK, MediaTypeNames.Text.Plain)]
    public FileContentResult Text()
    {
        byte[] data = "Hello, World!"u8.ToArray();
        return File(data, "text/plain");
    }

    // -------- Support for conditional requests ---------

    // -------- Support for range requests ---------

    private static byte[] GenerateReport()
    {
        // Simulated PDF content for demonstration
        return System.Text.Encoding.UTF8.GetBytes("%PDF-1.4 simulated report content");
    }
}
