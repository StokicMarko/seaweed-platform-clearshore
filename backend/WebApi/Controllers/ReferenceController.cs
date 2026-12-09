using ApiContracts.ChangeRequests;
using ApiContracts.Reference;
using Entities;
using Microsoft.AspNetCore.Mvc;
using Services;
using WebApi.Mappers;

namespace WebApi.Controllers;

/// Tier 2, REST entry point of Adjust reference total (UC07). Receive calls, hand to service.
[ApiController]
[Route("api/reference")]
public class ReferenceController(IReferenceAdjustmentService adjustmentService) : ControllerBase
{
    // Country data plus adjustments (the reference_total view).
    [HttpGet("total")]
    public async Task<ActionResult<ReferenceTotalDto>> GetTotal()
    {
        ReferenceTotal total = await adjustmentService.GetTotalAsync();
        return DtoMapper.ToDto(total);
    }

    // UC07: propose an adjustment. Nothing changes until the Main Admin approves, so 202 Accepted.
    // ALT1 / ALT2 -> 400 with the messages in "errors"; an adjustment already waiting -> 409.
    [HttpPost("adjustments")]
    public async Task<ActionResult<ChangeRequestDto>> Adjust(
        [FromBody] ReferenceAdjustmentRequestDto request, CancellationToken cancellationToken)
    {
        ChangeRequest changeRequest = await adjustmentService.SubmitAsync(
            ReferenceAdjustmentMapper.ToCommand(request), cancellationToken);
        return Accepted(DtoMapper.ToDto(changeRequest));
    }
}