namespace AEPW.Application.DTOs.Review
{
    // One affected top-level metric/stage action returned by dbo.uspReviewStageDisable.
    // Serialized as-is into NotificationMessageDto.ReviewMetrics.
    public sealed class ReviewStageDisableNotificationDto
    {
        public long ReviewId { get; set; }

        public string MetricCode { get; set; } = default!;

        public int StageCode { get; set; }

        public string Decision { get; set; } = default!;
    }
}
