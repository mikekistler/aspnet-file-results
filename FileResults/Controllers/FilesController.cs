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

    // Controller-based file result with [Produces] for OpenAPI metadata (from README)
    [HttpGet("content")]
    [Produces("application/octet-stream")]
    public FileContentResult GetFileContent()
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes("Hello, World!");
        return File(bytes, "application/octet-stream", "hello.txt");
    }

    // FileStreamResult - returns a Stream as a file download
    [HttpGet("stream")]
    [Produces(MediaTypeNames.Application.Octet)]
    public FileStreamResult GetFileStream()
    {
        var filePath = Path.Combine(_env.ContentRootPath, "Data", "document.txt");
        var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        return File(stream, MediaTypeNames.Application.Octet, "document.txt");
    }

    private static byte[] GenerateReport()
    {
        // Simulated PDF content for demonstration
        return System.Text.Encoding.UTF8.GetBytes("%PDF-1.4 simulated report content");
    }
}
