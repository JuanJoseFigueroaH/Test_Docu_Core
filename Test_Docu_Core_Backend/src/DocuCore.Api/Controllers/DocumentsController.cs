using DocuCore.Application.Commands;
using DocuCore.Application.DTOs;
using DocuCore.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocuCore.Api.Controllers;

[ApiController]
[Route("api/v1/records/{recordId:guid}/documents")]
[Tags("Documents")]
[Authorize]
public sealed class DocumentsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Admin,Editor")]
    [Consumes("multipart/form-data")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [RequestSizeLimit(21 * 1024 * 1024)] // 21 MiB to allow for multipart overhead
    public async Task<IActionResult> Upload(
        Guid recordId,
        IFormFile file,
        [FromForm] string? description,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new ProblemDetails
            {
                Title = "File is required",
                Detail = "A non-empty PDF file must be provided.",
                Status = StatusCodes.Status400BadRequest
            });

        using var stream = file.OpenReadStream();
        var command = new UploadDocumentCommand(
            recordId,
            file.FileName,
            file.ContentType,
            file.Length,
            stream,
            description);

        var result = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { recordId, documentId = result.Id }, result);
    }

    [HttpGet]
    [Produces("application/json")]
    [ProducesResponseType(typeof(List<DocumentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAll(Guid recordId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRecordDocumentsQuery(recordId), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{documentId:guid}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid recordId, Guid documentId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDocumentByIdQuery(recordId, documentId), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{documentId:guid}/download")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Download(Guid recordId, Guid documentId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DownloadDocumentQuery(recordId, documentId), cancellationToken);
        return File(result.FileStream, result.ContentType, result.FileName);
    }
}
