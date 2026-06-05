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

    // Basic file download (equivalent to Results.File("data.bin") in Minimal APIs)
    [HttpGet("download")]
    public VirtualFileResult Download()
    {
        return File("data.bin", "application/octet-stream");
    }

    // Returning byte content directly
    [HttpGet("report")]
    public FileContentResult Report()
    {
        byte[] pdf = GenerateReport();
        return File(pdf, "application/pdf", "report.pdf");
    }

    // With [Produces] — OpenAPI shows the content type in the response
    [HttpGet("report-with-metadata")]
    [Produces("application/pdf")]
    public FileContentResult ReportWithMetadata()
    {
        byte[] pdf = GenerateReport();
        return File(pdf, "application/pdf", "report.pdf");
    }

    // FileStreamResult - returns a Stream as a file download
    [HttpGet("stream")]
    public FileStreamResult GetFileStream()
    {
        var path = Path.Combine(_env.ContentRootPath, "Data", "stream.txt");
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
        return File(stream, "text/plain", "stream.txt");
    }

    // FileStreamResult with [Produces] for OpenAPI metadata
    [HttpGet("stream-with-metadata")]
    [Produces("text/plain")]
    public FileStreamResult GetFileStreamWithMetadata()
    {
        var path = Path.Combine(_env.ContentRootPath, "Data", "stream.txt");
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
        return File(stream, "text/plain", "stream.txt");
    }

    private static byte[] GenerateReport()
    {
        // Simulated PDF content for demonstration
        return System.Text.Encoding.UTF8.GetBytes("%PDF-1.4 simulated report content");
    }
}
