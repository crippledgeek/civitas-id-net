using System.Collections.ObjectModel;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     Starting a generic host, which validates every options type registered with <c>ValidateOnStart</c> before
///     anything resolves it.
/// </summary>
internal static class HostStart
{
    /// <summary>
    ///     Fails unless a host with the services <paramref name="register" /> adds fails to start, and every failure is
    ///     an <see cref="OptionsValidationException" /> whose message contains <paramref name="expected" />.
    /// </summary>
    public static async Task AssertFailsValidation(Action<IServiceCollection> register, string expected)
    {
        using var host = new HostBuilder().ConfigureServices(register).Build();

        var start = host.StartAsync();
        var exception = await Assert.That(() => start).Throws<Exception>();

        var failures = Failures(exception!);
        await Assert.That(failures).IsNotEmpty();
        foreach (var failure in failures)
        {
            await Assert.That(failure).IsTypeOf<OptionsValidationException>();
            await Assert.That(failure.Message).Contains(expected);
        }
    }

    // The host throws the exception of a lone failing options type as it is, and those of several together.
    private static ReadOnlyCollection<Exception> Failures(Exception exception) =>
        exception is AggregateException aggregate ? aggregate.InnerExceptions : new ReadOnlyCollection<Exception>([exception]);
}
