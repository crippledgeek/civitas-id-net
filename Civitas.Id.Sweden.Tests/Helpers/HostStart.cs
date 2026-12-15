using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     Starting a generic host, which validates every options type registered with <c>ValidateOnStart</c> before
///     anything resolves it.
/// </summary>
internal static class HostStart
{
    /// <summary>
    ///     Fails unless a host with the services <paramref name="register" /> adds fails to start with one
    ///     validation failure, whose message contains <paramref name="expected" />. Failures of several options types
    ///     would arrive as an <see cref="AggregateException" />.
    /// </summary>
    public static async Task AssertFailsValidation(Action<IServiceCollection> register, string expected)
    {
        using var host = new HostBuilder().ConfigureServices(register).Build();

        var start = host.StartAsync();
        var exception = await Assert.That(() => start).Throws<OptionsValidationException>();

        await Assert.That(exception!.Failures.Count()).IsEqualTo(1);
        await Assert.That(exception.Message).Contains(expected);
    }
}
