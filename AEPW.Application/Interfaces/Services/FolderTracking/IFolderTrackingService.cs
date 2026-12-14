using AEPW.Application.DTOs.Sharepoint;
using System.Threading.Tasks;

namespace AEPW.Application.Interfaces.Services.FolderTracking
{
    /// <summary>
    /// Service for tracking folder creation operations in SharePoint
    /// </summary>
    public interface IFolderTrackingService
    {
        /// <summary>
        /// Starts tracking a new folder creation operation
        /// </summary>
        void StartTracking(string? projectPin, string quarter, string recordType);

        /// <summary>
        /// Records a successful folder operation
        /// </summary>
        void RecordFolderCreated(string folderName, string folderPath, string? folderId, string? folderUrl);

        /// <summary>
        /// Records that a folder already existed
        /// </summary>
        void RecordFolderExisted(string folderName, string folderPath, string? folderId, string? folderUrl);

        /// <summary>
        /// Records a failed folder operation
        /// </summary>
        void RecordFolderFailed(string folderName, string folderPath, string? errorMessage);

        /// <summary>
        /// Completes the tracking and returns the summary
        /// </summary>
        FolderCreationTrackingDto CompleteTracking(string? errorMessage = null);

        /// <summary>
        /// Gets the current tracking data without completing
        /// </summary>
        FolderCreationTrackingDto GetCurrentTracking();
    }
}
