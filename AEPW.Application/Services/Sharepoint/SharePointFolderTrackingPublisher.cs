using AEPW.Application.DTOs.Notification;
using AEPW.Application.DTOs.Sharepoint;
using AEPW.Application.Interfaces.Services.Notification;
using AEPW.Application.Contracts.Responses;
using System.Text.Json;
using System.Threading.Tasks;

namespace AEPW.Application.Services.Sharepoint
{
    /// <summary>
    /// Service for publishing SharePoint folder creation tracking data to Service Bus
    /// </summary>
    public sealed class SharePointFolderTrackingPublisher
    {
        private readonly IServiceBusService _serviceBusService;

        public SharePointFolderTrackingPublisher(IServiceBusService serviceBusService)
        {
            _serviceBusService = serviceBusService;
        }

        /// <summary>
        /// Publishes folder creation tracking data to Service Bus
        /// </summary>
        public async Task<ApiResponse<bool>> PublishFolderTrackingAsync(
            FolderCreationTrackingDto tracking)
        {
            if (tracking == null)
                return ApiResponse<bool>.Fail("Tracking data is null");

            try
            {
                // Serialize tracking data to JSON
                var trackingJson = JsonSerializer.Serialize(tracking, new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                var notification = new NotificationMessageDto
                {
                    NotificationType = "FolderCreationTracking",
                    FolderTrackingData = trackingJson
                };

                return await _serviceBusService.PublishNotificationAsync(notification);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail($"Failed to publish folder tracking: {ex.Message}");
            }
        }

        /// <summary>
        /// Publishes folder creation summary to Service Bus (complete tracking data)
        /// </summary>
        public async Task<ApiResponse<bool>> PublishFolderSummaryAsync(
            FolderCreationTrackingDto tracking)
        {
            if (tracking == null)
                return ApiResponse<bool>.Fail("Tracking data is null");

            if (tracking.Summary == null)
                return ApiResponse<bool>.Fail("Tracking summary is null");

            try
            {
                var summaryJson = JsonSerializer.Serialize(tracking, new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                var notification = new NotificationMessageDto
                {
                    NotificationType = "FolderCreationSummary",
                    FolderTrackingData = summaryJson
                };

                return await _serviceBusService.PublishNotificationAsync(notification);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail($"Failed to publish folder summary: {ex.Message}");
            }
        }
    }
}
