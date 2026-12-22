namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>A <c>TryParse</c> overload that takes the input and the date or clock it is read on.</summary>
internal delegate bool TryReadOn<in TInput, in TContext, T>(TInput input, TContext context, out T? result)
    where TInput : allows ref struct;
