# Civitas.Id.Sweden.AspNetCore

ASP.NET Core integration for `Civitas.Id.Sweden`:

- Minimal-API binding of route, query and form values via `IParsable<T>` for `PersonalId`, `CoordinationId`, `OrganisationId` and `PartialBirthDate`.
- MVC controller binding through the same parsers + DataAnnotations validators.
- System.Text.Json converter wiring on both `Microsoft.AspNetCore.Http.Json.JsonOptions` and `Microsoft.AspNetCore.Mvc.JsonOptions`.
- `IExceptionHandler` adapter that turns `InvalidIdNumberException` into RFC 7807 `ProblemDetails`.
- OpenAPI schema transformer for `PersonalId`, `CoordinationId`, `PhysicalPersonId`, `OrganisationId`, `SwedishOfficialId` and `PartialBirthDate` (opt-in via `AddCivitasIdSwedenSchemas` on `OpenApiOptions`). The element of a list, an array or a dictionary of these types is written in place, and only schema transformers added after `AddCivitasIdSwedenSchemas` see it, so add one that marks personal data after the call.
- Startup-time validator (`IHostedService`) that fails fast if the HTTP JSON options cannot serialize `ProblemDetails`.

## Getting started

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCivitasIdSwedenAspNetCore();           // converters, exception handler, ProblemDetails
builder.Services.AddControllers().AddCivitasIdSweden();    // type of automatic 400 responses (only if you use MVC)
builder.Services.AddOpenApi(o => o.AddCivitasIdSwedenSchemas()); // opt-in OpenAPI schemas

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapOpenApi();
app.MapControllers();
app.MapGet("/customers/{id}", (PersonalId id) => Results.Ok(id));
app.Run();
```

## Response shapes

When the library returns a 400 for an invalid Swedish ID, the response body shape depends on which surface triggered the failure. Rows 1, 3, 4 and 5 have the `type` URI `{ProblemDetailsTypeBaseUri}bad-request`, row 2 has `{ProblemDetailsTypeBaseUri}invalid-id-number`.

The `bad-request` type is app-wide: every 400 `ProblemDetails` whose `type` is empty or ASP.NET Core's default gets it, also on endpoints without an ID.

Your own `CustomizeProblemDetails` runs after the library's, whichever was registered first, so your values win on every row below. Change the `ProblemDetails` you are given: MVC (rows 3 to 5) ignores a replaced instance. Three limits:

- A `PostConfigure<ProblemDetailsOptions>` registered later that assigns it replaces both.
- An `IProblemDetailsWriter` or MVC `ProblemDetailsFactory` of your own decides itself whether to run it.
- It runs only when a `ProblemDetails` is written. If the client accepts no JSON, row 1 has none: set up as above, the parameter failure gives ASP.NET Core's plain-text status page when it is not thrown (the default outside Development), and a 400 with an empty body when it is. Row 2 is the same JSON whatever the client accepts; only `traceId` may be in another form, and a `status` your callback leaves empty is filled in when the client accepts no JSON.

An exception from your callback, or from serializing what it adds, is not caught by the library. Register the types you add in `Microsoft.AspNetCore.Http.Json.JsonOptions`; the startup check covers `ProblemDetails` only. On row 2, `UseExceptionHandler()` logs the exception and rethrows the `InvalidIdNumberException`; the library and `UseExceptionHandler()` write no body, a developer exception page outside them may.

Row 2 sends an `input` with every character masked, so only its length shows, up to 100 characters. To send another text, set `RedactInput`. To leave the member out entirely, remove it:

```csharp
builder.Services.AddProblemDetails(o =>
    o.CustomizeProblemDetails = c => c.ProblemDetails.Extensions.Remove("input"));
```

Row 2 also answers an `InvalidIdNumberException` that your endpoint gets while it reads a stored number, and then `reason` and `input` describe that number and not one the caller sent. A samordningsnummer in a `PersonalId` column gives `InvalidDate`, for example. Catch the exception around stored and upstream data, or remove `reason` in the same way.

| # | Trigger | Body type | Has `errors` dict |
|---|---|---|---|
| 1 | Minimal API route param `IParsable<T>` parse fail | `ProblemDetails` | No |
| 2 | Minimal API endpoint throws `InvalidIdNumberException` | `ProblemDetails` (+ `reason` / `input` extensions) | No |
| 3 | MVC `[ApiController]` ModelState invalid via `[ValidPersonalId]` | `ValidationProblemDetails` | Yes |
| 4 | MVC `[FromBody]` STJ parse fail (typed `PersonalId` property) | `ValidationProblemDetails` (`errors` keyed by the empty string and the action parameter's name) | Yes |
| 5 | MVC route, query, form or header value that cannot be bound to an ID type or a `PartialBirthDate` | `ValidationProblemDetails` (`errors` keyed by the name the value is bound under) | Yes |

Row 5 does not repeat the rejected value. Its message is ASP.NET Core's "The supplied value is invalid.", or "The supplied value is invalid for {name}." where MVC has a display or property name. To change the wording, call `SetNonPropertyUnknownValueIsInvalidAccessor` and `SetUnknownValueIsInvalidAccessor` on `MvcOptions.ModelBindingMessageProvider`; they set it for every type in the app. Other types keep ASP.NET Core's message, which quotes the value, so an ID bound to a `long` is not covered.

Two ways an ID can still reach an MVC 400 response:

- **Json.NET bodies.** With `AddNewtonsoftJson()`, Json.NET writes the message for row 4 itself and quotes the rejected value. Set `AllowInputFormatterExceptionMessages = false` in the options of `AddNewtonsoftJson` to get a generic message. The default System.Text.Json formatter does not quote it.
- **Dictionary keys and collection indexes.** MVC puts them in the keys of `errors`, so do not use an ID as one. A dictionary key that is not a valid ID gives a message of its own, without the value. In a System.Text.Json body, an invalid ID key is reported as an invalid ID value is (row 4); a valid ID key becomes a key of `errors`, and is logged, when anything in its entry fails to read.

Row 1 surfaces through ASP.NET Core's status-code 400 path, which the library customizes via `CustomizeProblemDetails` to set the `type` URI to `{ProblemDetailsTypeBaseUri}bad-request`. Although [`aspnetcore#62066`](https://github.com/dotnet/aspnetcore/pull/62066) added `HttpValidationProblemDetails` for minimal-API endpoint-filter validation in .NET 10 GA, typed-route-parameter parse failures for `IParsable<T>` bindings do not go through that filter — they short-circuit to a 400 from the binding layer with no field-level `errors` dictionary.

In Development, ASP.NET Core throws `BadHttpRequestException` for a malformed parameter instead, because `RouteHandlerOptions.ThrowOnBadRequest` is on there. `UseExceptionHandler()` alone then answers 500. `AddCivitasIdSwedenAspNetCore()` makes a `BadHttpRequestException` answer with its own status, on every endpoint of the app. If you configure `StatusCodeSelector`, `ExceptionHandler` or `ExceptionHandlingPath`, or pass settings directly to `UseExceptionHandler(...)`, your app decides the status, and ASP.NET Core's default there is still 500. Use `Configure<ExceptionHandlerOptions>` for that; a `PostConfigure` registered after `AddCivitasIdSwedenAspNetCore()` runs too late to be seen. An `IExceptionHandler` service starts from the exception's status instead of 500, and one that sets 404 without handling the exception is answered as 404.

ASP.NET Core logs that exception at Error level with the submitted value, and its developer exception page shows it. Set `ThrowOnBadRequest = false` to avoid both; the binding failure is then logged at Debug level only. Independently of this, request logs at Information level contain the URL, and the request path is in the `RequestPath` log scope, which a provider that records scopes attaches to entries of every level. Both contain any ID in the route.

Only row 2 goes through the `InvalidIdNumberException` handler, which writes `reason` and (redacted) `input` extensions onto the `ProblemDetails`.

### Example responses

Row 1 — minimal API malformed route param:

```http
GET /customers/19811218bad9 HTTP/1.1
```

Short-form input is accepted equivalently (`PersonalId` / `CoordinationId` / `OrganisationId` all implement `IParsable<T>` over both long and short forms):

```http
GET /customers/811218bad9 HTTP/1.1
```

Both return 400 with body:

```json
{
  "type": "https://civitas-id.dev/errors/bad-request",
  "title": "Bad Request",
  "status": 400,
  "traceId": "00-..."
}
```

Row 2 — minimal API throw via the exception handler:

```http
GET /customers-strict/198113180000 HTTP/1.1
```

Returns 400 with body:

```json
{
  "type": "https://civitas-id.dev/errors/invalid-id-number",
  "title": "Invalid Swedish ID number",
  "status": 400,
  "detail": "The provided value is not a valid Swedish official ID.",
  "reason": "InvalidDate",
  "input": "************",
  "traceId": "00-..."
}
```

The `reason` value is the first rule that the input broke, in this order: `Empty`, `InvalidLength`, `InvalidFormat`, `InvalidDate`, `InvalidChecksum`. One exception: a month or a day that the type never has, such as month 13, is found before the serial 000, which is an `InvalidFormat`. `SwedishOfficialId.ParseAny` asks several types, so it gives `UnsupportedIdType` for everything but the first two.

Row 3 — MVC `[ApiController]` ModelState failure:

```http
POST /legacy HTTP/1.1
Content-Type: application/json

{"id": "19811218bad9"}
```

Returns 400 with body:

```json
{
  "type": "https://civitas-id.dev/errors/bad-request",
  "title": "Bad Request",
  "status": 400,
  "errors": { "Id": ["..."] }
}
```

Row 4 — MVC `[FromBody]` JSON parse failure (when a typed `PersonalId` property fails to deserialize):

```http
POST /customer-create HTTP/1.1
Content-Type: application/json

{"id": "19811218bad9"}
```

When the Civitas converter throws `InvalidIdNumberException` during STJ deserialization, ASP.NET Core MVC's `[ApiController]` ModelState filter intercepts the failure and emits `ValidationProblemDetails`. Its keys are the empty string and the action parameter's name, here `dto`, not a JSON path:

```json
{
  "type": "https://civitas-id.dev/errors/bad-request",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "": ["..."],
    "dto": ["..."]
  }
}
```

This is the ASP.NET Core default for `[FromBody]` deserialization failures — the converter's `InvalidIdNumberException` does NOT propagate to `InvalidIdNumberExceptionHandler` because MVC converts it to a ModelState error first. If you need the `ProblemDetails` + `reason` shape for MVC body failures, parse the ID in the action body (or use a `string` property + manual parse) so the exception escapes ModelState.

## Consumer requirements

### csproj — `<InterceptorsNamespaces>`

Consumer csproj must add the OpenAPI source-generator interceptor namespace when using `MapOpenApi` with this library's schema transformer:

```xml
<PropertyGroup>
  <InterceptorsNamespaces>$(InterceptorsNamespaces);Microsoft.AspNetCore.OpenApi.Generated</InterceptorsNamespaces>
</PropertyGroup>
```

The XML-comment source generator for OpenAPI emits interceptors in this namespace; without the opt-in entry the generated code fails to compile. Library packages cannot ship this MSBuild property transitively.

### Client-side `JsonSerializerOptions`

`HttpClient.PostAsJsonAsync`, and any other client-side System.Text.Json call, needs no setup to send a DTO with a typed `PersonalId` property: the client needs only `Civitas.Id.Sweden`. The number is sent in `LongFormat`, which the server reads whatever its `JsonFormat`.

### A null ID in a JSON body

A JSON `null` for an ID reads as null. MVC answers 400 for a non-nullable property of an `[ApiController]` action's model. A minimal API handler gets the null, even when the property is not nullable; to answer 400 instead:

```csharp
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.RespectNullableAnnotations = true);
```

Neither checks the elements of a collection: `[null]` gives a `List<PersonalId>` that holds a null, so check those yourself.

### `[ValidPersonalId]` on C# records — attribute placement

When applying `[ValidPersonalId]` (or any Civitas `ValidationAttribute`) to a positional record property, place the attribute DIRECTLY on the constructor parameter, NOT via `[property:]`:

```csharp
// ✅ Correct
public sealed record CreateCustomerDto([ValidPersonalId] string Id, string Name);

// ❌ Wrong — throws InvalidOperationException at runtime
// ("validation metadata defined on property... will be ignored")
public sealed record CreateCustomerDto([property: ValidPersonalId] string Id, string Name);
```

This is ASP.NET Core MVC's documented attribute-target behaviour for record validation: the ModelState binder reads parameter-level attributes, not property-level attributes.

## See also

- Top-level [README](../README.md) — core parser/formatter library overview.
- [`Civitas.Id.Sweden.DataAnnotations`](../Civitas.Id.Sweden.DataAnnotations) — `[ValidPersonalId]` / `[ValidCoordinationId]` / `[ValidOrganisationId]` attributes.
- [`Civitas.Id.Sweden.Json`](../Civitas.Id.Sweden.Json) — JSON options and the source-generated `JsonSerializerContext`. Its README describes the JSON formats.
