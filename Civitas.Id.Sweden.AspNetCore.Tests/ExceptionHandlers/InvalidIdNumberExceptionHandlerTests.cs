using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Civitas.Id.Sweden.AspNetCore.ExceptionHandlers;
using Civitas.Id.Sweden.AspNetCore.Extensions;
using Civitas.Id.Sweden.AspNetCore.Options;
using Civitas.Id.Sweden.Errors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Logging.Abstractions;

namespace Civitas.Id.Sweden.AspNetCore.Tests.ExceptionHandlers;

public class InvalidIdNumberExceptionHandlerTests
{
    /// <summary>
    /// <see cref="IProblemDetailsService"/> stub that always returns
    /// <see langword="false"/> so the handler engages its hand-written
    /// AOT-safe fallback path — which is what these unit tests assert.
    /// Integration tests exercise the <see cref="IProblemDetailsService"/>
    /// success path against a real service-provider build.
    /// </summary>
    private sealed class FallbackOnlyProblemDetailsService : IProblemDetailsService
    {
        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context) => new(false);

        public ValueTask WriteAsync(ProblemDetailsContext context) => ValueTask.CompletedTask;
    }

    /// <summary><see cref="IProblemDetailsService"/> stub whose <see cref="TryWriteAsync"/> throws.</summary>
    private sealed class ThrowingProblemDetailsService : IProblemDetailsService
    {
        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context) => throw new NotSupportedException();

        public ValueTask WriteAsync(ProblemDetailsContext context) => ValueTask.CompletedTask;
    }

    private static InvalidIdNumberExceptionHandler Make(
        Func<string, string>? redact = null,
        IProblemDetailsService? service = null)
    {
        var opts = Microsoft.Extensions.Options.Options.Create(
            new CivitasIdSwedenAspNetCoreOptions { RedactInput = redact });
        return new InvalidIdNumberExceptionHandler(
            opts,
            new InvalidIdProblemWriter(
                service ?? new FallbackOnlyProblemDetailsService(),
                Microsoft.Extensions.Options.Options.Create(new ProblemDetailsOptions()),
                Microsoft.Extensions.Options.Options.Create(new JsonOptions())),
            NullLogger<InvalidIdNumberExceptionHandler>.Instance);
    }

    private static DefaultHttpContext MakeContext()
    {
        return new DefaultHttpContext { Response = { Body = new MemoryStream() } };
    }

    public class TryHandleAsync
    {
        [Test]
        public async Task ReturnsTrue_ForInvalidIdNumberException()
        {
            var handler = Make();
            var ctx = MakeContext();
            var ex = new InvalidIdNumberException(OfficialNumbers.Modern.WithLettersInSerial, InvalidIdNumberReason.InvalidFormat);

            var handled = await handler.TryHandleAsync(ctx, ex, CancellationToken.None).ConfigureAwait(false);

            await Assert.That(handled).IsTrue();
            await Assert.That(ctx.Response.StatusCode).IsEqualTo(StatusCodes.Status400BadRequest);
        }

        [Test]
        public async Task ReturnsFalse_ForOtherException()
        {
            var handler = Make();
            var ctx = MakeContext();
            var ex = new InvalidOperationException("not ours");

            var handled = await handler.TryHandleAsync(ctx, ex, CancellationToken.None).ConfigureAwait(false);

            await Assert.That(handled).IsFalse();
        }

        [Test]
        public async Task UsesCustomRedaction_WhenProvided()
        {
            var handler = Make(_ => "REDACTED");
            var ctx = MakeContext();
            var ex = new InvalidIdNumberException(OfficialNumbers.Modern.Long, InvalidIdNumberReason.InvalidChecksum);

            await handler.TryHandleAsync(ctx, ex, CancellationToken.None).ConfigureAwait(false);

            ctx.Response.Body.Position = 0;
            var body = await JsonSerializer.DeserializeAsync<JsonObject>(ctx.Response.Body).ConfigureAwait(false);
            await Assert.That(body!["input"]?.ToString()).IsEqualTo("REDACTED");
        }

        [Test]
        public async Task FallsBackTo_ExceptionRedactedInput_WhenNoCustomRedact()
        {
            var handler = Make();
            var ctx = MakeContext();
            var ex = new InvalidIdNumberException(OfficialNumbers.Modern.Long, InvalidIdNumberReason.InvalidChecksum);

            await handler.TryHandleAsync(ctx, ex, CancellationToken.None).ConfigureAwait(false);

            ctx.Response.Body.Position = 0;
            var body = await JsonSerializer.DeserializeAsync<JsonObject>(ctx.Response.Body).ConfigureAwait(false);
            await Assert.That(body!["input"]?.ToString()).IsEqualTo(ex.RedactedInput);
        }

        [Test]
        public async Task WritesNullPlaceholder_WhenExceptionCarriesNoInput()
        {
            var handler = Make();
            var ctx = MakeContext();

            await handler.TryHandleAsync(ctx, new InvalidIdNumberException(), CancellationToken.None).ConfigureAwait(false);

            ctx.Response.Body.Position = 0;
            var body = await JsonSerializer.DeserializeAsync<JsonObject>(ctx.Response.Body).ConfigureAwait(false);
            await Assert.That(body!["input"]?.ToString()).IsEqualTo("[null]");
        }

        [Test]
        public async Task PassesNullPlaceholder_ToCustomRedaction()
        {
            var handler = Make(static s => $"<{s}>");
            var ctx = MakeContext();

            await handler.TryHandleAsync(ctx, new InvalidIdNumberException(), CancellationToken.None).ConfigureAwait(false);

            ctx.Response.Body.Position = 0;
            var body = await JsonSerializer.DeserializeAsync<JsonObject>(ctx.Response.Body).ConfigureAwait(false);
            await Assert.That(body!["input"]?.ToString()).IsEqualTo("<[null]>");
        }

        [Test]
        public async Task HandWrittenFallback_UsesRequestTraceIdentifier_WithoutActivity()
        {
            // TUnit runs each test inside an Activity of its own, so clear it to reach the fallback.
            var ambient = Activity.Current;
            Activity.Current = null;
            try
            {
                var handler = Make();
                var ctx = MakeContext();
                ctx.TraceIdentifier = "test-trace-1234";
                var ex = new InvalidIdNumberException(OfficialNumbers.Modern.Long, InvalidIdNumberReason.InvalidChecksum);

                await handler.TryHandleAsync(ctx, ex, CancellationToken.None).ConfigureAwait(false);

                ctx.Response.Body.Position = 0;
                var body = await JsonSerializer.DeserializeAsync<JsonObject>(ctx.Response.Body).ConfigureAwait(false);
                await Assert.That(body!["traceId"]?.ToString()).IsEqualTo("test-trace-1234");
            }
            finally
            {
                Activity.Current = ambient;
            }
        }

        [Test]
        public async Task HandWrittenFallback_UsesActivityTraceId_WhenActivityIsCurrent()
        {
            // Started with no parent, so its trace id is its own rather than the one inherited from TUnit's Activity.
            var ambient = Activity.Current;
            Activity.Current = null;
            try
            {
                using var activity = new Activity("test");
                activity.Start();
                var handler = Make();
                var ctx = MakeContext();
                ctx.TraceIdentifier = "test-trace-1234";
                var ex = new InvalidIdNumberException(OfficialNumbers.Modern.Long, InvalidIdNumberReason.InvalidChecksum);

                await handler.TryHandleAsync(ctx, ex, CancellationToken.None).ConfigureAwait(false);

                ctx.Response.Body.Position = 0;
                var body = await JsonSerializer.DeserializeAsync<JsonObject>(ctx.Response.Body).ConfigureAwait(false);
                await Assert.That(body!["traceId"]?.ToString()).IsEqualTo(activity.TraceId.ToString());
                await Assert.That(activity.TraceId).IsNotEqualTo(ambient?.TraceId ?? default);
            }
            finally
            {
                Activity.Current = ambient;
            }
        }

        [Test]
        public async Task IncludesReasonInExtensions()
        {
            var handler = Make();
            var ctx = MakeContext();
            var ex = new InvalidIdNumberException(OfficialNumbers.Modern.WithLettersInSerial, InvalidIdNumberReason.InvalidChecksum);

            await handler.TryHandleAsync(ctx, ex, CancellationToken.None).ConfigureAwait(false);

            ctx.Response.Body.Position = 0;
            var body = await JsonSerializer.DeserializeAsync<JsonObject>(ctx.Response.Body).ConfigureAwait(false);
            await Assert.That(body!["reason"]?.ToString()).IsEqualTo("InvalidChecksum");
        }

        [Test]
        public async Task NullHttpContext_Throws()
        {
            var handler = Make();
            var ex = new InvalidIdNumberException(OfficialNumbers.Modern.Long, InvalidIdNumberReason.InvalidChecksum);

            await Assert.That(async () =>
                    await handler.TryHandleAsync(null!, ex, CancellationToken.None).ConfigureAwait(false))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task NullException_Throws()
        {
            var handler = Make();
            var ctx = MakeContext();

            await Assert.That(async () =>
                    await handler.TryHandleAsync(ctx, null!, CancellationToken.None).ConfigureAwait(false))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task TryWriteAsync_Throws_PropagatesAndWritesNothing()
        {
            var handler = Make(service: new ThrowingProblemDetailsService());
            var ctx = MakeContext();
            var ex = new InvalidIdNumberException("not-an-id", InvalidIdNumberReason.InvalidFormat);

            await Assert.That(async () => await handler.TryHandleAsync(ctx, ex, CancellationToken.None).ConfigureAwait(false))
                .ThrowsExactly<NotSupportedException>();
            await Assert.That(ctx.Response.Body.Length).IsEqualTo(0);
        }

        [Test]
        public async Task SuccessPath_IncludesTraceId_InResponseBody()
        {
            // Start an Activity so Activity.Current?.TraceId is non-default.
            using var activity = new Activity("test");
            activity.Start();

            var services = new ServiceCollection();
            services.AddCivitasIdSwedenAspNetCore();
            services.AddLogging();
            var sp = services.BuildServiceProvider();

            var handler = sp.GetServices<IExceptionHandler>()
                .OfType<InvalidIdNumberExceptionHandler>().Single();

            var ctx = new DefaultHttpContext
            {
                RequestServices = sp,
                Response = { Body = new MemoryStream() }
            };
            ctx.Request.Headers.Accept = "application/problem+json";

            var ex = new InvalidIdNumberException(OfficialNumbers.Modern.WithWrongCheckDigit, InvalidIdNumberReason.InvalidChecksum);
            var handled = await handler.TryHandleAsync(ctx, ex, CancellationToken.None).ConfigureAwait(false);

            await Assert.That(handled).IsTrue();
            ctx.Response.Body.Position = 0;
            var doc = await JsonDocument.ParseAsync(ctx.Response.Body).ConfigureAwait(false);
            await Assert.That(doc.RootElement.TryGetProperty("traceId", out var traceIdProp)).IsTrue();
            var traceId = traceIdProp.GetString();
            await Assert.That(traceId).IsNotNull();
            // Microsoft's DefaultProblemDetailsWriter populates traceId from Activity.Current.Id
            // (W3C traceparent format: "00-{TraceId}-{SpanId}-01") when the success path runs.
            // Assert the emitted value carries our started activity's TraceId.
            await Assert.That(traceId!).Contains(activity.TraceId.ToString());
        }
    }
}
