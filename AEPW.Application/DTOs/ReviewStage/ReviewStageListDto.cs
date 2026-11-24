using System;
using System.Collections.Generic;
using System.Text;

namespace AEPW.Application.DTOs.ReviewStatus
{
  public class ReviewStageListDto
  {
    public long? ReviewApprovalId { get; set; }
    public string? Pin { get; set; }
    public long? ImpactMasterId { get; set; }
    public string? ProjectTitle { get; set; }
    public string? ProjectType  { get; set; }
    public string? ReportingPeriod { get; set; }
    public string? TopLevelMetric { get; set; }
    public string? ReviewStage { get; set; }
    public long? ApproverId { get; set; }
    public string? ApproverName { get; set; }
    public string? ProjectStatusCode { get; set; }
    public string? ProjectStatus { get; set; }
    public string? ReviewStageStatusCode { get; set; }
    public string? ReviewStageStatus { get; set; }

    public long? ProgramId { get; set; }
    public string? Program { get; set; }
    public long? AssignedUserId { get; set; }
    public string? AssignedUserName { get; set; }
    public DateTime? UpdatedOn { get; set; }
  }
}
