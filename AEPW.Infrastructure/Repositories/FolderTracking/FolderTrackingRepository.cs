using System.Data;
using AEPW.Application.DTOs.Sharepoint;
using AEPW.Application.Interfaces.Repositories.FolderTracking;
using AEPW.Domain.Constants;
using AEPW.Infrastructure.Configurations;
using AEPW.Infrastructure.Data;
using AEPW.Infrastructure.Helpers;
using Microsoft.Extensions.Options;

namespace AEPW.Infrastructure.Repositories.FolderTracking;

public sealed class FolderTrackingRepository : BaseRepository, IFolderTrackingRepository
{
    public FolderTrackingRepository(ISqlConnectionFactory connectionFactory, IOptions<DatabaseSettings> settings)
        : base(connectionFactory, settings)
    {
    }

    public async Task SaveSummaryAsync(long impactMasterId, FolderCreationTrackingDto tracking, CancellationToken cancellationToken = default)
    {
        var (connection, command) = await CreateSpCommandAsync(StoredProcedures.FolderTracking.SaveSummary, cancellationToken);
        await using var _ = connection;
        await using var __ = command;

        command.AddInputParam("@ImpactMasterId", SqlDbType.BigInt, impactMasterId);
        command.AddInputParamNullable("@ProjectPin", SqlDbType.NVarChar, tracking.ProjectPin);
        command.AddInputParam("@Quarter", SqlDbType.NVarChar, tracking.Quarter);
        command.AddInputParam("@RecordType", SqlDbType.NVarChar, tracking.RecordType);
        command.AddInputParam("@TotalFoldersAttempted", SqlDbType.Int, tracking.Summary.TotalFoldersAttempted);
        command.AddInputParam("@SuccessfullyCreated", SqlDbType.Int, tracking.Summary.SuccessfullyCreated);
        command.AddInputParam("@AlreadyExisted", SqlDbType.Int, tracking.Summary.AlreadyExisted);
        command.AddInputParam("@Failed", SqlDbType.Int, tracking.Summary.Failed);
        command.AddInputParam("@TotalDurationTicks", SqlDbType.BigInt, tracking.Summary.TotalDuration.Ticks);
        command.AddInputParam("@Status", SqlDbType.NVarChar, tracking.Summary.Status);
        command.AddInputParamNullable("@ErrorMessage", SqlDbType.NVarChar, tracking.Summary.ErrorMessage);
        command.AddInputParam("@TrackingStartTime", SqlDbType.DateTime2, tracking.TrackingStartTime);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
