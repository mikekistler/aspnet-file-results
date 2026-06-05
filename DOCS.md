# Plan for doc updatea

## Release notes

<!-- https://github.com/dotnet/aspnetcore/pull/64562 -->

In .NET 11, preview 4, endpoints that return `FileStreamResult`, `FileContentHttpResult`, and `FileStreamHttpResult` are now described as binary string schemas in generated OpenAPI documents, so clients see accurate response shapes for endpoints that stream files (dotnet/aspnetcore #64562). Annotate the endpoint with `.Produces<FileContentHttpResult>(contentType: "application/pdf")` (or the equivalent *StreamHttpResult/FileStreamResult type) so OpenAPI sees the result type and emits the binary schema.

## Create Responses article

The content in the README.md file should be placed in a new section in the [Creating Responses] article,
between the "IResult return values" section and the "Modifying Headers" section.

Also, remove the "File" subection from the "IResult return values" section.

[Creating Responses]: https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/responses?view=aspnetcore-10.0

## API Reference updates

- Produces extension methods
    - Produces(RouteHandlerBuilder, Int32, Type, String, String[])
    - Produces<TResponse>(RouteHandlerBuilder, Int32, String, String[])
- Produces Attributes
    - ProducesAttribute(Int32, Type, String, String[])
    - ProducesAttribute(Type, String, String[])
- ProducesResponseType Attributes
    - ProducesResponseTypeAttribute(Int32, Type, String, String[])
    - ProducesResponseTypeAttribute(Type, String, String[])

Clarify that the `Type` parameter is the type of the response body content.

Then add a section in the "Remarks" to explain that, for support of legacy applications, ASP.NET Core also supports
certain values of the `Type` parameter that are actually the type of the API result. Then refer to the conceptual docs
for details.
