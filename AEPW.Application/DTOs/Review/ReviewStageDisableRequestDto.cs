namespace AEPW.Application.DTOs.Review
{
    public sealed class ReviewStageDisableRequestDto
    {
        // JSON array of stage codes, e.g. "[2,3]"
        public string StageCodesJson { get; set; } = default!;

        public long UserId { get; set; }
    }
}
