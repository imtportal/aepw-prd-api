namespace AEPW.Application.DTOs.Report.ProjectsOnly
{
  public class ProjectsOnlyMetricDto
  {
    public int MetricId { get; set; }

    public int? ParentMetricId { get; set; }

    public bool IsTopLevel { get; set; }

    public string MetricCode { get; set; } = string.Empty;

    public string MetricName { get; set; } = string.Empty;

    public ProjectsOnlyQuarterDataDto OriginalData { get; set; } = new();

    public ProjectsOnlyQuarterDataDto RiskAdjustedData { get; set; } = new();

    public ProjectsOnlyQuarterDataDto BaselineData { get; set; } = new();
  }
}
