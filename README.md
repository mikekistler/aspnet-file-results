# aspnet-file-results

## File response results

An HTTP response that serves file-like content typically specifies a content type and an optional file name—via the `Content-Disposition` header—so the browser knows how to handle the download.

The HTTP protocol also includes support for [conditional requests] and [range requests], and these are commonly used for serving "file-like" results. These features aren't limited to file downloads—they apply broadly across HTTP—but ASP.NET Core's built-in helpers for them are grouped under the name "file results."

[conditional requests]: https://httpwg.org/specs/rfc9110.html#conditional.requests
[range requests]: https://httpwg.org/specs/rfc9110.html#range.requests

**Conditional requests** allow clients to avoid downloading content they already have. A client sends a header like `If-None-Match` (with an ETag) or `If-Modified-Since` (with a timestamp), and the server responds with `304 Not Modified`—skipping the response body entirely—if the content hasn't changed. This saves bandwidth and improves perceived performance.

**Range requests** allow clients to request only a portion of a file rather than the entire content. A client sends a `Range` header specifying byte offsets, and the server responds with `206 Partial Content` containing just those bytes. This enables resumable downloads, parallel chunked downloads, and efficient seeking in media players.

Range requests can also be conditional: the client sends an `If-Range` header containing an ETag or date alongside the `Range` header, and the server returns the partial content only if the resource hasn't changed since then. If it has changed, the server ignores the range and returns the full resource instead.

Note that the ETag in a range response always identifies the whole resource, not just the bytes in the partial response.

### Overview of file results in ASP.NET Core

ASP.NET Core provides file result helpers for both Minimal APIs and controller-based APIs. The caller specifies a content type and an optional file download name, and provides the resource content. The helper sets the `Content-Type` header and, when a file name is provided, the `Content-Disposition` header so the browser treats the response as a download.

The file result helpers also handle conditional requests and range requests. The caller provides the entire resource content, and the helper determines whether to send a response body at all (for conditional requests) and which byte range to send (for range requests). Implementing this correctly is complex, but the helpers handle it automatically.

In Minimal APIs, use the <xref:Microsoft.AspNetCore.Http.TypedResults.File%2A> and <xref:Microsoft.AspNetCore.Http.TypedResults.Bytes%2A> methods. In controllers, use the <xref:Microsoft.AspNetCore.Mvc.ControllerBase.File%2A> helper method (inherited from `ControllerBase`).

### File result types

Both Minimal APIs and controllers produce file results that vary by input type:

| Input | Minimal API result type | Controller result type |
|-------|------------------------|----------------------|
| `byte[]` or `ReadOnlyMemory<byte>` | <xref:Microsoft.AspNetCore.Http.HttpResults.FileContentHttpResult> | <xref:Microsoft.AspNetCore.Mvc.FileContentResult> |
| `Stream` | <xref:Microsoft.AspNetCore.Http.HttpResults.FileStreamHttpResult> | <xref:Microsoft.AspNetCore.Mvc.FileStreamResult> |
| Virtual path (relative to web root) | &mdash; | <xref:Microsoft.AspNetCore.Mvc.VirtualFileResult> |
| Physical file path | <xref:Microsoft.AspNetCore.Http.HttpResults.PhysicalFileHttpResult> | <xref:Microsoft.AspNetCore.Mvc.PhysicalFileResult> |

The following example returns a PNG image as a file download.

**Minimal API:**

```csharp
app.MapGet("/download", () =>
{
    byte[] imageBytes = GetImageBytes();
    return TypedResults.File(imageBytes, "image/png", "photo.png");
});
```

**Controller:**

```csharp
[HttpGet("download")]
public IActionResult Download()
{
    byte[] imageBytes = GetImageBytes();
    return File(imageBytes, "image/png", "photo.png");
}
```

### Range requests and conditional responses

File results support HTTP range requests and conditional responses when the appropriate parameters are provided. This enables scenarios like resumable downloads and bandwidth-efficient cache validation. The parameters are the same across both Minimal APIs and controllers:

| Parameter | Purpose |
|-----------|---------|
| `enableRangeProcessing` | When `true`, the endpoint handles `Range` request headers. Returns `206 Partial Content` with the requested byte range, or `416 Range Not Satisfiable` if the range is invalid. |
| `lastModified` | Sets the `Last-Modified` response header. If the client sends an `If-Modified-Since` header and the file hasn't changed, the framework returns `304 Not Modified` with no body. |
| `entityTag` | Sets the `ETag` response header. If the client sends an `If-None-Match` header with a matching ETag, the framework returns `304 Not Modified`. Also enables conditional range requests via the `If-Range` header. |

The following example enables range processing and conditional responses for a video streaming endpoint.

**Minimal API:**

```csharp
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
});
```

**Controller:**

```csharp
[HttpGet("video/{id}")]
public IActionResult GetVideo(string id)
{
    var (bytes, lastWriteTime) = LoadVideo(id);
    var etag = new EntityTagHeaderValue($"\"{Convert.ToHexString(SHA256.HashData(bytes))}\"");

    return File(
        bytes,
        contentType: "video/mp4",
        fileDownloadName: "video.mp4",
        enableRangeProcessing: true,
        lastModified: lastWriteTime,
        entityTag: etag);
}
```

With this configuration, the framework automatically handles the following HTTP interactions:

* **Full request** &mdash; Returns `200 OK` with the complete file, plus `ETag` and `Last-Modified` headers.
* **Range request** (`Range: bytes=0-1023`) &mdash; Returns `206 Partial Content` with the `Content-Range` header and only the requested bytes.
* **Conditional request** (`If-None-Match: "<etag>"`) &mdash; Returns `304 Not Modified` if the ETag matches. No response body is sent.
* **Conditional range request** (`If-Range: "<etag>"` + `Range: bytes=...`) &mdash; Returns the partial content only if the ETag still matches. Otherwise returns the full file.
* **Invalid range** &mdash; Returns `416 Range Not Satisfiable`.

### How file results execute

When the framework receives a request for an endpoint that returns a file result, it executes the result object. During execution, the file result:

1. Inspects the request headers (`Range`, `If-Modified-Since`, `If-None-Match`, `If-Range`).
1. Determines the appropriate status code (`200`, `206`, `304`, or `416`).
1. Sets response headers (`Content-Type`, `Content-Range`, `Content-Disposition`, `ETag`, `Last-Modified`).
1. Writes the file content (or the appropriate byte slice for range requests) to the response body. For `304` responses, no body is written.

This logic is handled internally by the framework. You don't need to parse range headers or implement conditional response logic yourself.

In Minimal APIs, the framework calls <xref:Microsoft.AspNetCore.Http.IResult.ExecuteAsync%2A> on the result object. In controllers, the framework calls <xref:Microsoft.AspNetCore.Mvc.FileResult.ExecuteResultAsync%2A> on the `FileResult`—but the underlying behavior is the same.

### OpenAPI metadata for file endpoints

File result types don't automatically contribute response metadata to the generated OpenAPI document. The content type for file results is a runtime parameter, not a type-level property, so the static metadata system can't determine it from the return type alone. Without explicit metadata, the generated OpenAPI document shows only a bare 200 response with no `content` entry:

```json
"200": {
  "description": "OK"
}
```

**Minimal API** &mdash; use the `.Produces()` extension method to declare the response type and content type:

```csharp
app.MapGet("/download", () =>
{
    byte[] imageBytes = GetImageBytes();
    return TypedResults.File(imageBytes, "image/png", "photo.png");
})
.Produces<byte[]>(StatusCodes.Status200OK, "image/png");
```

> [!IMPORTANT]
> You must provide a non-null response type (such as `byte[]`) in the `.Produces()` call. If the response type is `null`, the OpenAPI generator doesn't create a `content` entry even when a content type is specified. The generic form `.Produces<byte[]>(...)` is the simplest way to ensure this.

**Controller** &mdash; use the [`[Produces]`] attribute:

[`[Produces]`]: https://learn.microsoft.com/aspnet/core/web-api/advanced/formatting#the-produces-filter

```csharp
[HttpGet("content")]
[Produces("application/octet-stream")]
public FileContentResult GetFileContent()
{
    var bytes = Encoding.UTF8.GetBytes("Hello, World!");
    return File(bytes, "application/octet-stream", "hello.txt");
}
```

### Benefits of file result helpers

The file result types provide:

* **Automatic HTTP protocol handling** &mdash; Range requests, conditional responses, and content-disposition headers are handled by the framework without custom code.
* **Strong typing** &mdash; In Minimal APIs, the concrete return type (`FileContentHttpResult` or `FileStreamHttpResult`) enables compile-time type safety when using `Results<T1, T2>` union types. In controllers, the concrete types (`FileContentResult`, `FileStreamResult`, etc.) enable similar type safety.
* **Testability** &mdash; Unit tests can inspect properties like `ContentType`, `FileContents`, `FileDownloadName`, and `EnableRangeProcessing` directly on the result object without additional casting.


