using System;
using System.Collections.Generic;
using System.Text;

namespace AEPW.Application.DTOs.ReviewStatus
{
 
    public class ReviewStageRequestFilter
  {
    // Search
    public string? Search { get; set; }

    // Filters
    public long? ReviewStageId { get; set; }
    public string? ReportingPeriod { get; set; }
    public int? Year { get; set; }
    public string? Quarter { get; set; }

    public long? TLMId { get; set; }
    public long? ProgramId { get; set; }
    public long? L1UserId { get; set; }
    public long? AssignedUserId { get; set; }

    public long? RecordTypeId { get; set; }

    // Current / All
    public string ReviewScope { get; set; } = "Current";

    // Pagination
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;

    // Sorting
    public string? SortBy { get; set; }
    public string SortDirection { get; set; } = "ASC";
  }
}
