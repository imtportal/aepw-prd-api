using AEPW.Application.DTOs.Sharepoint;

namespace AEPW.Application.Interfaces.Repositories.FolderTracking;

public interface IFolderTrackingRepository
{
    Task SaveSummaryAsync(long impactMasterId, FolderCreationTrackingDto tracking, CancellationToken cancellationToken = default);
}
