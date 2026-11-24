using AEPW.Application.Contracts.Responses;
using AEPW.Application.DTOs.ReviewStatus;
using AEPW.Application.DTOs.ReviewTask;
using AEPW.Application.Interfaces.Services.ReviewTask;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
namespace AEPW.API.Controllers;

[Authorize]
[ApiController]
[Route("api/task")]
public class ReviewTaskController : ControllerBase
{
  private readonly IReviewTaskService _reviewTaskService;

  public ReviewTaskController(IReviewTaskService reviewTaskService)
  {
    _reviewTaskService = reviewTaskService;
  }

  [HttpGet]
  [Authorize]
  public async Task<IActionResult> GetReviewApprovalTasks(
      [FromQuery] GetReviewTasksRequestDto request,
      CancellationToken cancellationToken)
  {

    if (request.PeriodCode?.ToLower() == "all")
    {
      request.PeriodCode = String.Empty;
    }

    ApiResponse<PagedResponse<ReviewTaskDto>> result = await _reviewTaskService.GetReviewApprovalTasksAsync(
        request,
        cancellationToken);

    return Ok(result);
  }


  // Get Review Stage List
  [HttpGet("review-stage-list")]
  [Authorize]
  public async Task<IActionResult> GetReviewStageList(
      [FromQuery] ReviewStageRequestFilter request,
      CancellationToken cancellationToken)
 {
    var result = await _reviewTaskService.GetReviewStageListAsync(
        request,
        cancellationToken);

    return Ok(ApiResponse<object>.Ok(result));
  }
}
