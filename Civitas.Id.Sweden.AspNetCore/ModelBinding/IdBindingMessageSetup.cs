using Civitas.Id.Sweden.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.AspNetCore.ModelBinding;

/// <summary>
/// Keeps a value MVC cannot bind to an ID or a <see cref="PartialBirthDate"/> out of the 400 response: for those types,
/// the messages that quote the attempted value are replaced by the ones MVC has for an unknown value. Other types keep
/// theirs.
/// </summary>
/// <remarks>
/// MVC gives every bound type its own copy of <see cref="MvcOptions.ModelBindingMessageProvider"/>, so the app's
/// wording is kept and the change does not reach other types.
/// </remarks>
internal sealed class IdBindingMessageSetup : IConfigureOptions<MvcOptions>, IBindingMetadataProvider
{
    /// <inheritdoc />
    public void Configure(MvcOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.ModelMetadataDetailsProviders.Add(this);
    }

    /// <inheritdoc />
    public void CreateBindingMetadata(BindingMetadataProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!IsPersonalData(context.Key.ModelType)
            || context.BindingMetadata.ModelBindingMessageProvider is not { } messages)
        {
            return;
        }

        messages.SetAttemptedValueIsInvalidAccessor((_, name) => messages.UnknownValueIsInvalidAccessor(name));
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(
            _ => messages.NonPropertyUnknownValueIsInvalidAccessor());
    }

    private static bool IsPersonalData(Type type)
    {
        return typeof(SwedishOfficialId).IsAssignableFrom(type)
               || type == typeof(PartialBirthDate)
               || type == typeof(PartialBirthDate?);
    }
}
