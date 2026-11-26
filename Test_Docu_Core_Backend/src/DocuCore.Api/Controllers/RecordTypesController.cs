using DocuCore.Application.Commands;
using DocuCore.Application.DTOs;
using DocuCore.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocuCore.Api.Controllers;

[ApiController]
[Route("api/v1/record-types")]
[Produces("application/json")]
[Tags("Record Types")]
[Authorize]
public sealed class RecordTypesController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Admin,Editor")]
    [ProducesResponseType(typeof(RecordTypeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create([FromBody] CreateRecordTypeCommand command, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<RecordTypeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetAllRecordTypesQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RecordTypeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRecordTypeByIdQuery(id), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{id:guid}/versions")]
    [ProducesResponseType(typeof(List<RecordTypeVersionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVersions(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRecordTypeVersionsQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}/versions/{versionNumber:int}")]
    [ProducesResponseType(typeof(RecordTypeVersionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVersionByNumber(Guid id, int versionNumber, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRecordTypeVersionByIdQuery(id, versionNumber), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("{id:guid}/evolve")]
    [Authorize(Roles = "Admin,Editor")]
    [ProducesResponseType(typeof(RecordTypeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Evolve(Guid id, [FromBody] EvolveRecordTypeRequest request, CancellationToken cancellationToken)
    {
        var command = new EvolveRecordTypeCommand(id, request.Fields);
        var result = await sender.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/versions")]
    [Authorize(Roles = "Admin,Editor")]
    [ProducesResponseType(typeof(RecordTypeVersionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateVersion(Guid id, [FromBody] CreateRecordTypeVersionRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateRecordTypeVersionCommand(id, request.Fields, request.ChangeDescription);
        var result = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetVersionByNumber), new { id, versionNumber = result.VersionNumber }, result);
    }

    [HttpPost("{id:guid}/versions/preview")]
    [ProducesResponseType(typeof(VersionPreviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> PreviewChanges(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new PreviewRecordTypeChangesQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/versions/{versionNumber:int}/publish")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PublishVersionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> PublishVersion(Guid id, int versionNumber, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new PublishRecordTypeVersionCommand(id, versionNumber), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}/versions/history")]
    [ProducesResponseType(typeof(List<VersionHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVersionHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRecordTypeVersionHistoryQuery(id), cancellationToken);
        return Ok(result);
    }
}

public sealed record EvolveRecordTypeRequest(List<CreateFieldDefinitionDto> Fields);
