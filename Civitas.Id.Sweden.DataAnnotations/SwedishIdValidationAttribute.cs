using System.ComponentModel.DataAnnotations;
using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.DataAnnotations;

/// <summary>
///     The common base of the four <c>Valid*Id</c> attributes: <see langword="null" /> passes, a string passes when it
///     is a number of the expected kind, an instance passes when it is a <typeparamref name="TId" />, and anything else
///     fails with the attribute's error message. Its constructor is private protected, so code outside this library and
///     its friend assemblies cannot derive from it.
/// </summary>
/// <remarks>
///     <para>
///         By DataAnnotations convention, <see langword="null" /> short-circuits to
///         <see cref="ValidationResult.Success" />. Combine with <see cref="RequiredAttribute" /> to reject null
///         inputs.
///     </para>
///     <para>
///         A <see cref="ValidationContext" /> is optional. <see cref="ValidationAttribute.IsValid(object)" /> calls the
///         context overload with <see langword="null" /> and reads only whether the result is
///         <see cref="ValidationResult.Success" />, so a failure without a context carries no message. With a context a
///         failure names the field by <see cref="ValidationContext.DisplayName" /> and carries
///         <see cref="ValidationContext.MemberName" />, as the base class does for its own failures.
///     </para>
/// </remarks>
/// <typeparam name="TId">The ID type accepted as an instance.</typeparam>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
[PublicAPI]
public abstract class SwedishIdValidationAttribute<TId> : ValidationAttribute
    where TId : SwedishOfficialId
{
    private readonly Func<string, bool> _parses;

    private protected SwedishIdValidationAttribute(string defaultMessage, Func<string, bool> parses)
        : base(defaultMessage)
    {
        _parses = parses;
    }

    /// <inheritdoc />
    protected sealed override ValidationResult? IsValid(object? value, ValidationContext? validationContext)
    {
        return value switch
        {
            null => ValidationResult.Success,
            string text when _parses(text) => ValidationResult.Success,
            TId => ValidationResult.Success,
            _ => Rejected(validationContext)
        };
    }

    private ValidationResult Rejected(ValidationContext? validationContext)
    {
        if (validationContext is null) return new ValidationResult(null);

        var message = FormatErrorMessage(validationContext.DisplayName);
        return validationContext.MemberName is { } member
            ? new ValidationResult(message, [member])
            : new ValidationResult(message);
    }
}
