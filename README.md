# aspnet-file-results

## File response results

The HTTP protocol includes support for [conditional requests] and [range requests], and these are commonly used for serving "file-like" results. These features aren't limited to file downloads—they apply broadly across HTTP—but ASP.NET Core's built-in helpers for them are grouped under the name "file results."

[conditional requests]: https://httpwg.org/specs/rfc9110.html#conditional.requests
[range requests]: https://httpwg.org/specs/rfc9110.html#range.requests

**Conditional requests** allow clients to avoid downloading content they already have. A client sends a header like `If-None-Match` (with an ETag) or `If-Modified-Since` (with a timestamp), and the server responds with `304 Not Modified`—skipping the response body entirely—if the content hasn't changed. This saves bandwidth and improves perceived performance.

**Range requests** allow clients to request only a portion of a file rather than the entire content. A client sends a `Range` header specifying byte offsets, and the server responds with `206 Partial Content` containing just those bytes. This enables resumable downloads, parallel chunked downloads, and efficient seeking in media players.

Range requests can also be conditional: the client sends an `If-Range` header and an `If-None-Match` or `If-Modified-Since` header, and the server returns the partial content only if the resource hasn't changed since then. If it has changed, the server returns the full resource instead.

Note that the ETag in a range response always identifies the whole resource, not just the bytes in the partial response.

### Overview of file results in ASP.NET Core

Minimal API endpoints can return file content using the [`TypedResults.File`](/dotnet/api/microsoft.aspnetcore.http.typedresults.file) and [`TypedResults.Bytes`](/dotnet/api/microsoft.aspnetcore.http.typedresults.bytes) helper methods. These methods create result objects that write file content to the response, with built-in support for range requests and conditional responses.

### File result types

`TypedResults.File` returns a different result type depending on the input:

| Input | Return type | Description |
|-------|-------------|-------------|
| `byte[]` or `ReadOnlyMemory<byte>` | <xref:Microsoft.AspNetCore.Http.HttpResults.FileContentHttpResult> | Writes in-memory bytes to the response |
| `Stream` | <xref:Microsoft.AspNetCore.Http.HttpResults.FileStreamHttpResult> | Streams content to the response |

The following example returns a PNG image as a file download:

```csharp
app.MapGet("/download", () =>
{
    byte[] imageBytes = GetImageBytes();
    return TypedResults.File(imageBytes, "image/png", "photo.png");
});
```

### Range requests and conditional responses

File results support HTTP range requests and conditional responses when the appropriate parameters are provided. This enables scenarios like resumable downloads and bandwidth-efficient cache validation.

| Parameter | Purpose |
|-----------|---------|
| `enableRangeProcessing` | When `true`, the endpoint handles `Range` request headers. Returns `206 Partial Content` with the requested byte range, or `416 Range Not Satisfiable` if the range is invalid. |
| `lastModified` | Sets the `Last-Modified` response header. If the client sends an `If-Modified-Since` header and the file hasn't changed, the framework returns `304 Not Modified` with no body. |
| `entityTag` | Sets the `ETag` response header. If the client sends an `If-None-Match` header with a matching ETag, the framework returns `304 Not Modified`. Also enables conditional range requests via the `If-Range` header. |

The following example enables range processing and conditional responses for a video streaming endpoint:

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

With this configuration, the framework automatically handles the following HTTP interactions:

* **Full request** &mdash; Returns `200 OK` with the complete file, plus `ETag` and `Last-Modified` headers.
* **Range request** (`Range: bytes=0-1023`) &mdash; Returns `206 Partial Content` with the `Content-Range` header and only the requested bytes.
* **Conditional request** (`If-None-Match: "<etag>"`) &mdash; Returns `304 Not Modified` if the ETag matches. No response body is sent.
* **Conditional range request** (`If-Range: "<etag>"` + `Range: bytes=...`) &mdash; Returns the partial content only if the ETag still matches. Otherwise returns the full file.
* **Invalid range** &mdash; Returns `416 Range Not Satisfiable`.

### How file results execute

When the framework receives a request for an endpoint that returns a file result, it calls <xref:Microsoft.AspNetCore.Http.IResult.ExecuteAsync%2A> on the result object. During execution, the file result:

1. Inspects the request headers (`Range`, `If-Modified-Since`, `If-None-Match`, `If-Range`).
1. Determines the appropriate status code (`200`, `206`, `304`, or `416`).
1. Sets response headers (`Content-Type`, `Content-Range`, `Content-Disposition`, `ETag`, `Last-Modified`).
1. Writes the file content (or the appropriate byte slice for range requests) to the response body. For `304` responses, no body is written.

This logic is handled internally by the framework. You don't need to parse range headers or implement conditional response logic yourself.

### OpenAPI metadata for file endpoints

Unlike other `TypedResults` helpers such as `TypedResults.Ok<T>` or `TypedResults.NotFound`, the file result types don't implement `IEndpointMetadataProvider`. This means they don't automatically contribute response metadata to the generated OpenAPI document.

The reason is that the content type for file results is a runtime parameter passed to `TypedResults.File(...)`, not a type-level property. The static metadata system can't determine the content type from the return type alone. Without explicit metadata, the generated OpenAPI document shows only a bare 200 response with no `content` entry:

```json
"200": {
  "description": "OK"
}
```

To generate correct OpenAPI documentation for file endpoints, use the `.Produces()` extension method to declare the response type and content type:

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

For controller-based APIs, use the [`[Produces]`](/aspnet/core/web-api/advanced/formatting#the-produces-filter) attribute:

```csharp
[HttpGet("content")]
[Produces("application/octet-stream")]
public FileContentResult GetFileContent()
{
    var bytes = Encoding.UTF8.GetBytes("Hello, World!");
    return File(bytes, "application/octet-stream", "hello.txt");
}
```

### Benefits of TypedResults.File over a manual IResult

The file result types returned by `TypedResults.File` provide:

* **Automatic HTTP protocol handling** &mdash; Range requests, conditional responses, and content-disposition headers are handled by the framework without custom code.
* **Strong typing** &mdash; The concrete return type (`FileContentHttpResult` or `FileStreamHttpResult`) enables compile-time type safety when using `Results<T1, T2>` union types for endpoints with multiple return paths.
* **Testability** &mdash; Unit tests can inspect properties like `ContentType`, `FileContents`, `FileDownloadName`, and `EnableRangeProcessing` directly on the result object without casting from `IResult`.


