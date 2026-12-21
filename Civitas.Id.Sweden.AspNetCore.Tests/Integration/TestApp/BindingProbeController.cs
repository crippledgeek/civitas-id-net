using System.Diagnostics.CodeAnalysis;
using Civitas.Id.Sweden.Core;
using Microsoft.AspNetCore.Mvc;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Integration.TestApp;

/// <summary>MVC actions that bind an ID from a route, query, form or header value.</summary>
[ApiController]
[Route(Route)]
public sealed class BindingProbeController : ControllerBase
{
    internal const string Route = "binding-probe";

    /// <summary>Binds from the route.</summary>
    [HttpGet("personal/{id}")]
    public IActionResult FromPath([FromRoute] PersonalId id) => Ok(id);

    /// <summary>Binds from the route.</summary>
    [HttpGet("coordination/{id}")]
    public IActionResult FromPath([FromRoute] CoordinationId id) => Ok(id);

    /// <summary>Binds from the route.</summary>
    [HttpGet("organisation/{id}")]
    public IActionResult FromPath([FromRoute] OrganisationId id) => Ok(id);

    /// <summary>Binds from the query.</summary>
    [HttpGet("query")]
    public IActionResult FromQueryString([FromQuery] PersonalId id) => Ok(id);

    /// <summary>Binds each element of a list from the query.</summary>
    [HttpGet("list")]
    public IActionResult ListFromQueryString([FromQuery] IReadOnlyList<PersonalId> id) => Ok(id);

    /// <summary>Binds a property of a model from the query.</summary>
    [HttpGet("model")]
    public IActionResult ModelFromQueryString([FromQuery] BindingProbeModel model) => Ok(model);

    /// <summary>Binds from a form field.</summary>
    [HttpPost("form")]
    public IActionResult FromFormField([FromForm] PersonalId id) => Ok(id);

    /// <summary>Binds a birth date from the query.</summary>
    [HttpGet("born")]
    public IActionResult BornFromQueryString([FromQuery] PartialBirthDate born) => Ok(born);

    /// <summary>Binds a birth date that can be missing from the query.</summary>
    [HttpGet("born-optional")]
    public IActionResult OptionalBornFromQueryString([FromQuery] PartialBirthDate? born) => Ok(born);

    /// <summary>Binds a birth date from a form field.</summary>
    [HttpPost("born")]
    public IActionResult BornFromFormField([FromForm] PartialBirthDate born) => Ok(born);

    /// <summary>Binds a birth date that is a property of a model from a form.</summary>
    [HttpPost("born-model")]
    public IActionResult BornModelFromForm([FromForm] BirthDateProbeModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return Ok(model.Born);
    }

    /// <summary>Binds from a header.</summary>
    [HttpGet("header")]
    public IActionResult FromRequestHeader([FromHeader(Name = "id")] PersonalId id) => Ok(id);
}

/// <summary>A model with a birth date property.</summary>
/// <param name="Born">The bound birth date.</param>
public sealed record BirthDateProbeModel(PartialBirthDate Born);

/// <summary>A model with an ID property.</summary>
public sealed class BindingProbeModel
{
    /// <summary>The bound ID.</summary>
    [SuppressMessage("ReSharper", "UnusedMember.Global", Justification = "Set by MVC model binding.")]
    public PersonalId? Id { get; set; }
}
