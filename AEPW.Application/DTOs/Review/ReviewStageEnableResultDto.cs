namespace AEPW.Application.DTOs.Review
{
    // Operation summary returned by dbo.uspReviewStageEnable.
    public sealed class ReviewStageEnableResultDto
    {
        public bool Success { get; set; }

        public int InsertedCount { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
