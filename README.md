# aspnet-file-results

## File response results

An HTTP response that serves file-like content typically specifies a content type in the `Content-Type` header
and an optional file name in the `Content-Disposition` header.

The HTTP protocol also includes support for [conditional requests] and [range requests], and these are commonly used for serving "file-like" results. These features aren't limited to file downloads -- they apply broadly across HTTP -- but ASP.NET Core's built-in helpers for them are grouped under the name "file results."

[conditional requests]: https://httpwg.org/specs/rfc9110.html#conditional.requests
[range requests]: https://httpwg.org/specs/rfc9110.html#range.requests

**Conditional requests** allow clients to make requests whose outcome depends on whether a resource has changed. There are two families of conditional headers:

- **Cache validation** (`If-None-Match`, `If-Modified-Since`) -- The client asks "has this changed?" If not, the server responds with `304 Not Modified` and no body, saving bandwidth.
- **Preconditions** (`If-Match`, `If-Unmodified-Since`) -- The client asks "is this still the version I expect?" If not, the server responds with `412 Precondition Failed` and no body, preventing lost updates.

**Range requests** allow clients to request only a portion of a file rather than the entire content. A client sends a `Range` header specifying byte offsets, and the server responds with `206 Partial Content` containing just those bytes. This enables resumable downloads, parallel chunked downloads, and efficient seeking in media players.

Range requests can also be conditional: the client sends an `If-Range` header containing an ETag or date alongside the `Range` header, and the server returns the partial content only if the resource hasn't changed since then. If it has changed, the server ignores the range and returns the full resource instead.

Note that the ETag in a range response always identifies the whole resource, not just the bytes in the partial response.

### Overview of file results in ASP.NET Core

ASP.NET Core provides file result helpers for both Minimal APIs and controller-based APIs. The caller provides the resource content and specifies a content type and an optional file download name. The helper sets the `Content-Type` header and, when a file name is provided, the `Content-Disposition` header.

The file result helpers also handle conditional requests. The caller provides the current state of the resource (ETag or last modified date), and the helper determines whether to send a response body at all--returning `304 Not Modified` or `412 Precondition Failed` as appropriate.

And file result helpers can handle range requests. The caller provides the entire resource content, and the helper determines which byte range to send based on the `Range` header.

In Minimal APIs, use the [`TypedResults.File`](xref:Microsoft.AspNetCore.Http.TypedResults.File%2A) and [`TypedResults.Bytes`](xref:Microsoft.AspNetCore.Http.TypedResults.Bytes%2A) methods. In controllers, use the [`ControllerBase.File`](xref:Microsoft.AspNetCore.Mvc.ControllerBase.File%2A) helper method (inherited from `ControllerBase`).

### File result types

Both Minimal APIs and controllers produce file results that vary by input type:

| Input | Minimal API result type | Controller result type |
|-------|------------------------|----------------------|
| `byte[]` or `ReadOnlyMemory<byte>` | [`FileContentHttpResult`](xref:Microsoft.AspNetCore.Http.HttpResults.FileContentHttpResult) | [`FileContentResult`](xref:Microsoft.AspNetCore.Mvc.FileContentResult) |
| `Stream` | [`FileStreamHttpResult`](xref:Microsoft.AspNetCore.Http.HttpResults.FileStreamHttpResult) | [`FileStreamResult`](xref:Microsoft.AspNetCore.Mvc.FileStreamResult) |
| Virtual path (relative to web root) | &mdash; | [`VirtualFileResult`](xref:Microsoft.AspNetCore.Mvc.VirtualFileResult) |
| Physical file path | [`PhysicalFileHttpResult`](xref:Microsoft.AspNetCore.Http.HttpResults.PhysicalFileHttpResult) | [`PhysicalFileResult`](xref:Microsoft.AspNetCore.Mvc.PhysicalFileResult) |

The helper methods (`TypedResults.File` / `Controller.File`) are factories: they accept your content and parameters, and return a result object. The framework then executes that result object, which handles all the HTTP response logic internally.

```mermaid
flowchart LR
    A["Your code calls helper<br/>(TypedResults.File or Controller.File)"] --> B{Input type?}
    B -->|"byte[]"| C[FileContentHttpResult<br/>or FileContentResult]
    B -->|Stream| D[FileStreamHttpResult<br/>or FileStreamResult]
    B -->|Physical path| E[PhysicalFileHttpResult<br/>or PhysicalFileResult]
    C --> F["Framework calls ExecuteAsync"]
    D --> F
    E --> F
    F --> G["Sets headers, evaluates<br/>conditions, writes response"]
```
The following examples demonstrate common file result scenarios. Each shows both the Minimal API and controller approach.

### Serving a file from the web root

The simplest use of a file result is serving a static file by its virtual path (relative to `wwwroot`).

**Minimal API:**

```csharp
app.MapGet("/download", () => Results.File("data.bin"));
```

**Controller:**

```csharp
[HttpGet("download")]
public VirtualFileResult Download()
{
    return File("data.bin", "application/octet-stream");
}
```

In the Minimal API version, `Results.File` accepts a virtual path and defaults the content type to `application/octet-stream` when none is specified. In the controller version, the `File()` helper requires an explicit content type and returns a [`VirtualFileResult`](xref:Microsoft.AspNetCore.Mvc.VirtualFileResult) that resolves the path relative to `wwwroot`. Neither approach infers the content type from the file extension -- to serve the file with the correct MIME type, pass the `contentType` parameter explicitly. Both approaches include a `Last-modified` header set to the current date and time when no `lastModified` parameter is provided. A `fileDownloadName` parameter can also be passed to add a `Content-Disposition: attachment` header, which prompts the browser to save the response as a file with the given name.

### Returning byte content directly

When the file content is generated or loaded in memory, pass a byte array directly. This approach is typical for dynamically generated content like reports or exports. Specify `contentType` to set the `Content-Type` header and `fileDownloadName` to set the `Content-Disposition` header so the browser downloads the response as a file with the given name.

**Minimal API:**

```csharp
app.MapGet("/report", () =>
{
    byte[] pdf = GenerateReport();
    return TypedResults.File(pdf, "application/pdf", "report.pdf");
});
```

**Controller:**

```csharp
[HttpGet("report")]
public FileContentResult Report()
{
    byte[] pdf = GenerateReport();
    return File(pdf, "application/pdf", "report.pdf");
}
```

The `contentType` parameter sets the `Content-Type` response header. The `fileDownloadName` parameter adds a `Content-Disposition: attachment; filename="report.pdf"` header, which tells the browser to save the response as a file rather than displaying it inline.

Separate overloads accept a `Stream` instead of a byte array, with the same `contentType` and `fileDownloadName` parameters. This avoids buffering the entire file in memory, which is preferable for large files or content read from disk or a database. The framework disposes the stream automatically after writing the response.

### OpenAPI metadata for file endpoints

File result types don't automatically contribute response metadata to the generated OpenAPI document. The content type for file results is a runtime parameter, not a type-level property, so the static metadata system can't determine it from the return type alone. Without explicit metadata, the generated OpenAPI document shows only a bare 200 response with no `content` entry:

```json
"200": {
  "description": "OK"
}
```

To get a proper response description, add metadata explicitly.

**Minimal API** -- use the [`Produces<TResponse>()`](xref:Microsoft.AspNetCore.Http.OpenApiRouteHandlerBuilderExtensions.Produces) extension method to declare the response content type:

```csharp
app.MapGet("/report-with-metadata", () =>
{
    byte[] pdf = GenerateReport();
    return TypedResults.File(pdf, "application/pdf", "report.pdf");
})
.Produces<byte[]>(StatusCodes.Status200OK, "application/pdf");
```

> [!IMPORTANT]
> You must provide a non-null response type (such as `byte[]`) in the `.Produces()` call. If the response type is `null`, the OpenAPI generator doesn't create a `content` entry even when a content type is specified. The generic form `.Produces<byte[]>(...)` is the simplest way to ensure this.

**Controller** -- use the [`[Produces]`] attribute:

[`[Produces]`]: https://learn.microsoft.com/aspnet/core/web-api/advanced/formatting#the-produces-filter

```csharp
[HttpGet("report-with-metadata")]
[Produces("application/pdf")]
public FileContentResult ReportWithMetadata()
{
    byte[] pdf = GenerateReport();
    return File(pdf, "application/pdf", "report.pdf");
}
```

With this metadata in place, the OpenAPI document includes the content type in the response:

```json
"200": {
  "description": "OK",
  "content": {
    "application/pdf": {
      "schema": {
        "type": "string",
        "format": "byte"
      }
    }
  }
}
```

### Range requests and conditional responses

File results support HTTP range requests and conditional responses when the appropriate parameters are provided. This enables scenarios like resumable downloads and bandwidth-efficient cache validation. The parameters are the same across both Minimal APIs and controllers:

| Parameter | Purpose |
|-----------|---------|
| `enableRangeProcessing` | When `true`, the endpoint handles `Range` request headers. Returns `206 Partial Content` with the requested byte range, or `416 Range Not Satisfiable` if the range is invalid. |
| `lastModified` | Sets the `Last-Modified` response header. If the client sends an `If-Modified-Since` header and the file hasn't changed, the framework returns `304 Not Modified` with no body. If the client sends an `If-Unmodified-Since` header and the file *has* changed, the framework returns `412 Precondition Failed`. |
| `entityTag` | Sets the `ETag` response header. If the client sends an `If-None-Match` header with a matching ETag, the framework returns `304 Not Modified`. If the client sends an `If-Match` header and the ETag doesn't match, the framework returns `412 Precondition Failed`. Also enables conditional range requests via the `If-Range` header. |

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
* **Precondition check** (`If-Match: "<etag>"`) &mdash; Returns `412 Precondition Failed` if the ETag doesn't match. No response body is sent.
* **Precondition check** (`If-Unmodified-Since: <date>`) &mdash; Returns `412 Precondition Failed` if the file has been modified since the given date.
* **Conditional range request** (`If-Range: "<etag>"` + `Range: bytes=...`) &mdash; Returns the partial content only if the ETag still matches. Otherwise returns the full file.
* **Invalid range** &mdash; Returns `416 Range Not Satisfiable`.

### How file results execute

When the framework receives a request for an endpoint that returns a file result, it executes the result object. During execution, the file result:

1. Inspects the request headers (`If-Match`, `If-Unmodified-Since`, `If-None-Match`, `If-Modified-Since`, `Range`, `If-Range`).
1. Determines the appropriate status code (`200`, `206`, `304`, `412`, or `416`).
1. Sets response headers (`Content-Type`, `Content-Range`, `Content-Disposition`, `ETag`, `Last-Modified`).
1. Writes the file content (or the appropriate byte slice for range requests) to the response body. For `304` responses, no body is written.

This logic is handled internally by the framework. You don't need to parse range headers or implement conditional response logic yourself.

In Minimal APIs, the framework calls [`ExecuteAsync`](xref:Microsoft.AspNetCore.Http.IResult.ExecuteAsync%2A) on the result object. In controllers, the framework calls [`ExecuteResultAsync`](xref:Microsoft.AspNetCore.Mvc.FileResult.ExecuteResultAsync%2A) on the `FileResult`, but the underlying behavior is the same.

### Benefits of file result helpers

The file result types provide:

* **Automatic HTTP protocol handling** &mdash; Range requests, conditional responses, and content-disposition headers are handled by the framework without custom code.
* **Strong typing** &mdash; In Minimal APIs, the concrete return type (`FileContentHttpResult` or `FileStreamHttpResult`) enables compile-time type safety when using `Results<T1, T2>` union types. In controllers, the concrete types (`FileContentResult`, `FileStreamResult`, etc.) enable similar type safety.
* **Testability** &mdash; Unit tests can inspect properties like `ContentType`, `FileContents`, `FileDownloadName`, and `EnableRangeProcessing` directly on the result object without additional casting.


