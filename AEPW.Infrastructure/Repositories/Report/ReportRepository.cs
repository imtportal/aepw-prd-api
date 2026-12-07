using System.Text.Json;
using AEPW.Application.DTOs.Report.Summary;
using AEPW.Application.DTOs.Report.ReviewMetricTracker;
using AEPW.Application.Interfaces.Repositories.Report;
using AEPW.Application.DTOs.Report.ProjectReportCpm;
using AEPW.Application.DTOs.Report.PerTopLevelMetric;
using AEPW.Application.DTOs.Report.ProjectsOnly;
using AEPW.Application.DTOs.Report.AnnualPortfolio;
using System.Data;
using Microsoft.Data.SqlClient;
using AEPW.Infrastructure.Data;
using AEPW.Domain.Constants;
using AEPW.Application.Report.PerTopLevelMetric;
using AEPW.Application.DTOs.Report;

namespace AEPW.Infrastructure.Repositories.Report
{
  public class ReportRepository : IReportRepository
  {
    private readonly Data.ISqlConnectionFactory _sqlConnectionFactory;
    private readonly int commandTimeoutSeconds = 600;

    public ReportRepository(ISqlConnectionFactory sqlConnectionFactory)
    {
      _sqlConnectionFactory = sqlConnectionFactory;
    }


    // SUMMARY

    public async Task<DataSet> GetSummaryReportAsync(
        SummaryReportRequestDto request,
        CancellationToken cancellationToken)
    {
      await using var connection =
          await _sqlConnectionFactory.CreateOpenConnectionAsync(
              cancellationToken);

      await using var command = new SqlCommand(
          StoredProcedures.Reports.GetSummarySinceInceptionReport,
          connection)
      {
        CommandType = CommandType.StoredProcedure
      };

      command.Parameters.Add(
          "@L1MetricIds",
          SqlDbType.NVarChar,
          -1).Value =
          JsonSerializer.Serialize(request.L1MetricIds ?? []);

      command.Parameters.Add(
          "@ProjectNameIds",
          SqlDbType.NVarChar,
          -1).Value =
          JsonSerializer.Serialize(request.ProjectNameIds ?? []);

      command.Parameters.Add(
          "@CpmIds",
          SqlDbType.NVarChar,
          -1).Value =
          JsonSerializer.Serialize(request.CpmIds ?? []);

      command.Parameters.Add(
          "@ProgramIds",
          SqlDbType.NVarChar,
          -1).Value =
          JsonSerializer.Serialize(request.ProgramIds ?? []);

      command.Parameters.Add(
          "@CountryCityIds",
          SqlDbType.NVarChar,
          -1).Value =
          JsonSerializer.Serialize(request.CountryCityIds ?? []);

      command.Parameters.Add(
          "@ProjectStatusIds",
          SqlDbType.NVarChar,
          -1).Value =
          JsonSerializer.Serialize(request.ProjectStatusIds ?? []);

      command.Parameters.Add(
          "@ProjectCategoryIds",
          SqlDbType.NVarChar,
          -1).Value =
          JsonSerializer.Serialize(request.ProjectCategoryIds ?? []);

      command.Parameters.Add(
          "@SourceTypeIds",
          SqlDbType.NVarChar,
          -1).Value =
          JsonSerializer.Serialize(request.SourceTypeIds ?? []);

      command.Parameters.Add(
          "@RecordStatusIds",
          SqlDbType.NVarChar,
          -1).Value =
          JsonSerializer.Serialize(request.RecordStatusIds ?? []);

      command.Parameters.Add(
          "@UserId",
          SqlDbType.NVarChar,
          100).Value =
          (object?)request.UserId ?? DBNull.Value;

      return await ExecuteDataSetAsync(
          command,
          commandTimeoutSeconds,
          cancellationToken);
    }


    // Review Metric 


    public async Task<DataSet> GetReviewMetricTrackerReportAsync(
        ReviewMetricTrackerFiltersDto request,
        CancellationToken cancellationToken)
    {
      await using var connection =
          await _sqlConnectionFactory.CreateOpenConnectionAsync(
              cancellationToken);

      await using var command = new SqlCommand(
          StoredProcedures.Reports.GetReviewMetricTrackerReport,
          connection)
      {
        CommandType = CommandType.StoredProcedure
      };

      command.Parameters.Add(
          "@ReviewPeriodCodes",
          SqlDbType.NVarChar,
          -1).Value =
          request.ReviewPeriodCodes is { Count: > 0 }
              ? JsonSerializer.Serialize(request.ReviewPeriodCodes)
              : DBNull.Value;

      command.Parameters.Add(
          "@TopicIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.TopicIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.TopicIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@TopLevelMetricIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.TopLevelMetricIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.TopLevelMetricIds)
              : DBNull.Value;

      // L1MetricIds intentionally excluded, as in original code.

      command.Parameters.Add(
          "@ProjectIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.ProjectIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.ProjectIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@ProjectNameIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.ProjectNameIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.ProjectNameIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@CpmIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.CpmIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.CpmIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@ProgramLeaderIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.ProgramLeaderIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.ProgramLeaderIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@GlobalExecutionLeaderIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.GlobalExecutionLeaderIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.GlobalExecutionLeaderIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@FundingRecipientIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.FundingRecipientIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.FundingRecipientIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@ProgramIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.ProgramIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.ProgramIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@CountryCityIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.CountryCityIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.CountryCityIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@ProjectStatusIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.ProjectStatusIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.ProjectStatusIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@ProjectCategoryIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.ProjectCategoryIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.ProjectCategoryIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@RecordStatusIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.RecordStatusIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.RecordStatusIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@SourceTypeIds",
          SqlDbType.NVarChar,
          -1).Value =
          request.SourceTypeIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.SourceTypeIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@StartDate",
          SqlDbType.Date).Value =
          request.StartDate.HasValue
              ? request.StartDate.Value.Date
              : DBNull.Value;

      command.Parameters.Add(
          "@EndDate",
          SqlDbType.Date).Value =
          request.EndDate.HasValue
              ? request.EndDate.Value.Date
              : DBNull.Value;

      command.Parameters.Add(
          "@UserId",
          SqlDbType.NVarChar,
          100).Value =
          (object?)request.UserId ?? DBNull.Value;

      return await ExecuteDataSetAsync(
          command,
          commandTimeoutSeconds,
          cancellationToken);
    }


    // Project Report CPM
    


    public async Task<DataSet> GetProjectReportCpmReportAsync(
        ProjectReportCpmFiltersDto request,
        CancellationToken cancellationToken)
    {
      await using var connection =
          await _sqlConnectionFactory.CreateOpenConnectionAsync(
              cancellationToken);

      await using var command = new SqlCommand(
          StoredProcedures.Reports.GetProjectReportCPM,
          connection)
      {
        CommandType = CommandType.StoredProcedure
      };

      var filterJson = JsonSerializer.Serialize(
          request,
          new JsonSerializerOptions
          {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
          });

      command.Parameters.Add(
          "@FilterJson",
          SqlDbType.NVarChar,
          -1).Value = filterJson;

      return await ExecuteDataSetAsync(
          command,
          commandTimeoutSeconds,
          cancellationToken);
    }




    // PER TOP-LEVEL METRIC
   


    public async Task<DataSet> GetPerTopLevelMetricReportAsync(
        PerTopLevelMetricRequestDto request,
        CancellationToken cancellationToken)
    {
      await using var connection =
          await _sqlConnectionFactory.CreateOpenConnectionAsync(
              cancellationToken);

      await using var command = new SqlCommand(
          StoredProcedures.Reports.GetPerTopLevelMetric,
          connection)
      {
        CommandType = CommandType.StoredProcedure
      };

      var filterJson = JsonSerializer.Serialize(
          request,
          new JsonSerializerOptions
          {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
          });

      command.Parameters.Add(
          "@FilterJson",
          SqlDbType.NVarChar,
          -1
      ).Value = filterJson;

      return await ExecuteDataSetAsync(
          command,
          commandTimeoutSeconds, cancellationToken);
    }

    //For project only

    public async Task<DataSet> GetProjectsOnlyReportAsync(
        ProjectsOnlyRequestDto request,
        CancellationToken cancellationToken)
    {
      await using var connection =
          await _sqlConnectionFactory.CreateOpenConnectionAsync(
              cancellationToken);

      await using var command = new SqlCommand(
          StoredProcedures.Reports.GetProjectsOnlyReport,
          connection)
      {
        CommandType = CommandType.StoredProcedure
      };

      var filters = request.Filters;

      command.Parameters.Add(
          "@ReviewPeriodCodes",
          SqlDbType.NVarChar,
          -1).Value =
          filters.ReviewPeriodCodes is { Count: > 0 }
              ? JsonSerializer.Serialize(filters.ReviewPeriodCodes)
              : DBNull.Value;

      command.Parameters.Add(
          "@ProjectIds",
          SqlDbType.NVarChar,
          -1).Value =
          filters.ProjectIds is { Count: > 0 }
              ? JsonSerializer.Serialize(filters.ProjectIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@CpmIds",
          SqlDbType.NVarChar,
          -1).Value =
          filters.CpmIds is { Count: > 0 }
              ? JsonSerializer.Serialize(filters.CpmIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@ProgramLeaderIds",
          SqlDbType.NVarChar,
          -1).Value =
          filters.ProgramLeaderIds is { Count: > 0 }
              ? JsonSerializer.Serialize(filters.ProgramLeaderIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@GlobalExecutionLeaderIds",
          SqlDbType.NVarChar,
          -1).Value =
          filters.GlobalExecutionLeaderIds is { Count: > 0 }
              ? JsonSerializer.Serialize(filters.GlobalExecutionLeaderIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@FundingRecipientIds",
          SqlDbType.NVarChar,
          -1).Value =
          filters.FundingRecipientIds is { Count: > 0 }
              ? JsonSerializer.Serialize(filters.FundingRecipientIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@ProgramIds",
          SqlDbType.NVarChar,
          -1).Value =
          filters.ProgramIds is { Count: > 0 }
              ? JsonSerializer.Serialize(filters.ProgramIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@CountryCityIds",
          SqlDbType.NVarChar,
          -1).Value =
          filters.CountryCityIds is { Count: > 0 }
              ? JsonSerializer.Serialize(filters.CountryCityIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@ProjectStatusIds",
          SqlDbType.NVarChar,
          -1).Value =
          filters.ProjectStatusIds is { Count: > 0 }
              ? JsonSerializer.Serialize(filters.ProjectStatusIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@ProjectCategoryIds",
          SqlDbType.NVarChar,
          -1).Value =
          filters.ProjectCategoryIds is { Count: > 0 }
              ? JsonSerializer.Serialize(filters.ProjectCategoryIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@RecordStatusIds",
          SqlDbType.NVarChar,
          -1).Value =
          filters.RecordStatusIds is { Count: > 0 }
              ? JsonSerializer.Serialize(filters.RecordStatusIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@UserId",
          SqlDbType.NVarChar,
          100).Value =
          !string.IsNullOrWhiteSpace(filters.UserId)
              ? filters.UserId
              : DBNull.Value;

      return await ExecuteDataSetAsync(
          command,
          commandTimeoutSeconds,
          cancellationToken);
    }


    //Annual Report
    


    //Annual Report
    public async Task<DataSet> GetAnnualPortfolioRiskAdjustedReportAsync(
        AnnualPortfolioRequestDto request,
        CancellationToken cancellationToken)
    {
      await using var connection =
          await _sqlConnectionFactory.CreateOpenConnectionAsync(
              cancellationToken);

      await using var command = new SqlCommand(
          StoredProcedures.Reports.GetAnnualPortfolioRiskAdjusted,
          connection)
      {
        CommandType = CommandType.StoredProcedure
      };

      var filterJson = JsonSerializer.Serialize(
          request,
          new JsonSerializerOptions
          {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
          });

      command.Parameters.Add(
          "@FilterJson",
          SqlDbType.NVarChar,
          -1).Value = filterJson;

      return await ExecuteDataSetAsync(
          command,
          commandTimeoutSeconds,
          cancellationToken);
    }



    //-------------------------------------------------------------- below is Filter options ---------------------------------------------------------------





private static async Task<DataSet> ExecuteDataSetAsync(
    SqlCommand command,
    int? commandTimeoutSeconds = null,
    CancellationToken cancellationToken = default)
  {
    if (commandTimeoutSeconds.HasValue)
    {
      command.CommandTimeout = commandTimeoutSeconds.Value;
    }



    var dataSet = new DataSet();

    await using SqlDataReader reader =
        await command.ExecuteReaderAsync(cancellationToken);

    do
    {
      if (reader.FieldCount == 0)
      {
        continue;
      }

      var dataTable = new DataTable();

      // Create columns
      for (int i = 0; i < reader.FieldCount; i++)
      {
        dataTable.Columns.Add(
            reader.GetName(i),
            reader.GetFieldType(i));
      }

      // Read rows asynchronously
      while (await reader.ReadAsync(cancellationToken))
      {
        var values = new object[reader.FieldCount];
        reader.GetValues(values);
        dataTable.Rows.Add(values);
      }

      dataSet.Tables.Add(dataTable);

    } while (await reader.NextResultAsync(cancellationToken));

    return dataSet;
  }

  public async Task<DataSet> ReportIndependentFilterOptions(
        List<string>? projectIds,
        CancellationToken cancellationToken = default)
    {
      await using var connection =
          await _sqlConnectionFactory.CreateOpenConnectionAsync(
              cancellationToken);

      await using var command = new SqlCommand(
          StoredProcedures.Reports.ReportIndependentFilterOptions,
          connection)
      {
        CommandType = CommandType.StoredProcedure
      };

      var projectIdsJson =
          projectIds is { Count: > 0 }
              ? JsonSerializer.Serialize(projectIds)
              : null;

      command.Parameters.Add(
          "@ProjectIds",
          SqlDbType.NVarChar,
          -1
      ).Value = (object?)projectIdsJson ?? DBNull.Value;

      return await ExecuteDataSetAsync(command, commandTimeoutSeconds, cancellationToken);
    }


    public async Task<DataSet> ReportMetricFilterOptions(
        MetricFilterRequestDto request,
        CancellationToken cancellationToken = default)
    {
      await using var connection =
          await _sqlConnectionFactory.CreateOpenConnectionAsync(
              cancellationToken);

      await using var command = new SqlCommand(
          StoredProcedures.Reports.MetricFilterOptions,
          connection)
      {
        CommandType = CommandType.StoredProcedure
      };

      command.Parameters.Add(
          "@TopicIds",
          SqlDbType.NVarChar,
          -1
      ).Value =
          request.TopicIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.TopicIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@TopLevelMetricIds",
          SqlDbType.NVarChar,
          -1
      ).Value =
          request.TopLevelMetricIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.TopLevelMetricIds)
              : DBNull.Value;

      command.Parameters.Add(
          "@L1MetricIds",
          SqlDbType.NVarChar,
          -1
      ).Value =
          request.L1MetricIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.L1MetricIds)
              : DBNull.Value;

      return await ExecuteDataSetAsync(command, commandTimeoutSeconds, cancellationToken);
    }



    public async Task<DataSet> ReportFilterProjectCascadingOptions(
        ReportFilterProjectCascadingRequestDto request,
        CancellationToken cancellationToken = default)
    {
      await using var connection =
          await _sqlConnectionFactory.CreateOpenConnectionAsync(
              cancellationToken);

      await using var command = new SqlCommand(
          StoredProcedures.Reports.ReportFilterProjectCascadingOptions,
          connection)
      {
        CommandType = CommandType.StoredProcedure
      };

      command.Parameters.Add("@ProjectIds", SqlDbType.NVarChar, -1).Value =
          request.ProjectIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.ProjectIds)
              : DBNull.Value;

      command.Parameters.Add("@CPMUserIds", SqlDbType.NVarChar, -1).Value =
          request.CPMUserIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.CPMUserIds)
              : DBNull.Value;

      command.Parameters.Add("@GELUserIds", SqlDbType.NVarChar, -1).Value =
          request.GELUserIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.GELUserIds)
              : DBNull.Value;

      command.Parameters.Add("@PLUserIds", SqlDbType.NVarChar, -1).Value =
          request.PLUserIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.PLUserIds)
              : DBNull.Value;

      command.Parameters.Add("@FundingRecipientIds", SqlDbType.NVarChar, -1).Value =
          request.FundingRecipientIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.FundingRecipientIds)
              : DBNull.Value;

      command.Parameters.Add("@ProgramIds", SqlDbType.NVarChar, -1).Value =
          request.ProgramIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.ProgramIds)
              : DBNull.Value;

      command.Parameters.Add("@CountryCodes", SqlDbType.NVarChar, -1).Value =
          request.CountryCodes is { Count: > 0 }
              ? JsonSerializer.Serialize(request.CountryCodes)
              : DBNull.Value;

      command.Parameters.Add("@CityIds", SqlDbType.NVarChar, -1).Value =
          request.CityIds is { Count: > 0 }
              ? JsonSerializer.Serialize(request.CityIds)
              : DBNull.Value;

      command.Parameters.Add("@ReportingYears", SqlDbType.NVarChar, -1).Value =
          request.ReportingYears is { Count: > 0 }
              ? JsonSerializer.Serialize(request.ReportingYears)
              : DBNull.Value;

      command.Parameters.Add("@QuarterCodes", SqlDbType.NVarChar, -1).Value =
          request.QuarterCodes is { Count: > 0 }
              ? JsonSerializer.Serialize(request.QuarterCodes)
              : DBNull.Value;

      command.Parameters.Add("@SelectedReportType", SqlDbType.NVarChar, 100).Value =
          !string.IsNullOrWhiteSpace(request.SelectedReportType)
              ? request.SelectedReportType
              : DBNull.Value;

      return await ExecuteDataSetAsync(command, commandTimeoutSeconds, cancellationToken);
    }


  }
}
