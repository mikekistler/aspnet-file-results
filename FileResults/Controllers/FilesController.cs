using Microsoft.AspNetCore.Mvc;
using System.Net.Mime;

namespace FileResults.Controllers;

[ApiController]
[Route("[controller]")]
public class FilesController : ControllerBase
{
    private readonly IWebHostEnvironment _env;

    public FilesController(IWebHostEnvironment env)
    {
        _env = env;
    }

    // Examples of different File result types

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

    // Examples with OpenAPI metadata


    // Support for conditional requests

    // Support for range requests

    private static byte[] GenerateReport()
    {
        // Simulated PDF content for demonstration
        return System.Text.Encoding.UTF8.GetBytes("%PDF-1.4 simulated report content");
    }
}
