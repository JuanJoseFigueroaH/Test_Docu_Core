using DocuCore.Application.Commands;
using DocuCore.Application.Common;
using DocuCore.Application.DTOs;
using DocuCore.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocuCore.Api.Controllers;

[ApiController]
[Route("api/v1/records")]
[Produces("application/json")]
[Authorize]
public sealed class RecordsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Admin,Editor")]
    [ProducesResponseType(typeof(RecordDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create([FromBody] CreateRecordCommand command, CancellationToken cancellationToken)
    {
        string? idempotencyKey = Request.Headers.TryGetValue("Idempotency-Key", out var headerValue)
            ? headerValue.ToString()
            : null;

        var commandWithKey = string.IsNullOrWhiteSpace(idempotencyKey)
            ? command
            : command with { IdempotencyKey = idempotencyKey };

        var result = await sender.Send(commandWithKey, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRecordByIdQuery(id), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("by-code/{code}")]
    [ProducesResponseType(typeof(RecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(string code, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRecordByCodeQuery(code), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<RecordSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? recordTypeId,
        [FromQuery] string? status,
        [FromQuery] string? sortBy,
        [FromQuery] bool sortDescending = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(
            new GetRecordsQuery(recordTypeId, status, sortBy, sortDescending, page, pageSize),
            cancellationToken);
        return Ok(result);
    }

    [HttpPost("search")]
    [ProducesResponseType(typeof(PagedResult<RecordSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search([FromBody] SearchRecordsQuery query, CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(result);
    }
}
