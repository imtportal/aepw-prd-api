namespace AEPW.Application.DTOs.Review;

/// <summary>Lightweight evidence status used to refresh the Review page without reloading the full review.</summary>
public sealed class ReviewEvidenceStatusDto
{
    public long EvidenceId { get; set; }
    public string? EvidencedValue { get; set; }
    public string? EvidenceTypeCode { get; set; }
    public string? EvidenceTypeDescription { get; set; }

    public decimal Contribution { get; set; }
    public int? Status { get; set; }
    public string StatusDisplayValue { get; set; } = string.Empty;
    public string StatusBadgeColor { get; set; } = string.Empty;
    public string StatusTextColor { get; set; } = string.Empty;


    public decimal? AvgConfidenceScore { get; set; }

}
