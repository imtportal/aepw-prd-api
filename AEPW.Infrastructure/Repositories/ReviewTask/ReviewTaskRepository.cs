using AEPW.Application.Contracts.Responses;
using AEPW.Application.DTOs.ReviewStatus;
using AEPW.Application.DTOs.ReviewTask;
using AEPW.Application.Interfaces.Repositories.ReviewTask;
using AEPW.Domain.Constants;
using AEPW.Infrastructure.Data;
using Azure.AI.Projects.Evaluation;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.Data.SqlClient;
using Microsoft.Graph.Models;
using System.Data;

namespace AEPW.Infrastructure.Repositories.ReviewTask;

public sealed class ReviewTaskRepository : IReviewTaskRepository
{
    private readonly ISqlConnectionFactory _sqlConnectionFactory;

    public ReviewTaskRepository(ISqlConnectionFactory sqlConnectionFactory)
    {
        _sqlConnectionFactory = sqlConnectionFactory;
  }

  public async Task<ApiResponse<PagedResponse<ReviewTaskDto>>> GetReviewApprovalTasksAsync(
      GetReviewTasksRequestDto request,
      CancellationToken cancellationToken = default)
  {
    await using var connection =
        await _sqlConnectionFactory.CreateOpenConnectionAsync(
            cancellationToken);

    await using var command = new SqlCommand(
        StoredProcedures.ReviewTask.GetReviewApprovalTasks,
        connection);

    command.CommandType = CommandType.StoredProcedure;

    command.Parameters.AddWithValue("@PageNumber", request.PageNumber);
    command.Parameters.AddWithValue("@PageSize", request.PageSize);
    command.Parameters.AddWithValue("@StageCode", request.StageCode);
    command.Parameters.AddWithValue("@PeriodCode", request.PeriodCode);
    command.Parameters.AddWithValue("@UserId", request.UserId);

    //await using var reader =
    //    await command.ExecuteReaderAsync(cancellationToken);

    var tasks = new List<ReviewTaskDto>();
    List<string> periodCodesHavingData = new List<string>();
    string periodsHavingData = String.Empty;
    int totalRecords = 0;

    DataSet ds = new DataSet();
    await Task.Run(() =>
    {
      using var adapter = new SqlDataAdapter(command);
      adapter.Fill(ds);

      DataTable tasksDataTable = ds.Tables[0];
      DataTable dataPresentInTable = ds.Tables[1];


      DataRowCollection taskDataRows;
      if (tasksDataTable != null)
      {
        taskDataRows = tasksDataTable.Rows;
      }

      DataRowCollection dataPresentInRows = tasksDataTable.Rows;
      if (dataPresentInTable != null)
      {
        dataPresentInRows = dataPresentInTable.Rows;
      }


      foreach (DataRow row in tasksDataTable.Rows)
      {
        tasks.Add(
                new ReviewTaskDto()
                {
                  ReviewId = row.Field<long>("ReviewId"),
                  ImpactMasterId = row.Field<long>("ImpactMasterId"),
                  Pin = row.Field<string>("Pin") ?? string.Empty,
                  Title = row.Field<string>("Title") ?? string.Empty,
                  RecordTypeId = row.Field<long>("RecordTypeId"),
                  RecordTypeName = row.Field<string>("RecordTypeName") ?? string.Empty,
                  StatusId = row.Field<long>("StatusId"),
                  StatusName = row.Field<string>("StatusName") ?? string.Empty,

                  PeriodCode = row.Field<string?>("PeriodCode"),

                  Stage = row.Field<int>("Stage"),
                  StageName = row.Field<string>("StageName") ?? string.Empty,
                  StageDisplayValue = row.Field<string>("StageDisplayValue") ?? string.Empty,

                  MetricCategories = row.Field<string?>("MetricCategories"),

                  CreatedOnUTC = row.Field<DateTime>("CreatedOnUTC"),

                  UpdatedOnUTC = row.IsNull("UpdatedOnUTC")
                        ? (DateTime?)null
                        : row.Field<DateTime>("UpdatedOnUTC")
                }
            );


        if (totalRecords == 0)
        {
          totalRecords = row.Field<int>("TotalRecords");
        }

      }



      foreach (DataRow row in dataPresentInTable.Rows)
      {
        periodCodesHavingData.Add(row.Field<string>("PeriodCode"));
      }
    });

    //while (await reader.ReadAsync(cancellationToken))
    //{
    //    if (totalRecords == 0)
    //    {
    //        totalRecords = reader.GetInt32(
    //            reader.GetOrdinal("TotalRecords"));
    //    }

    //tasks.Add(new ReviewTaskDto
    //{
    //    ReviewId = reader.GetInt64(reader.GetOrdinal("ReviewId")),
    //    ImpactMasterId = reader.GetInt64(reader.GetOrdinal("ImpactMasterId")),
    //    Pin = reader["Pin"]?.ToString() ?? string.Empty,
    //    Title = reader["Title"]?.ToString() ?? string.Empty,
    //    RecordTypeId = reader.GetInt64(reader.GetOrdinal("RecordTypeId")),
    //    RecordTypeName = reader["RecordTypeName"]?.ToString() ?? string.Empty,
    //    StatusId = reader.GetInt64(reader.GetOrdinal("StatusId")),
    //    StatusName = reader["StatusName"]?.ToString() ?? string.Empty,
    //    PeriodCode = reader.IsDBNull(reader.GetOrdinal("PeriodCode"))
    //        ? null
    //        : reader["PeriodCode"]?.ToString(),
    //    Stage = reader.GetInt32(reader.GetOrdinal("Stage")),
    //    StageName = reader["StageName"]?.ToString() ?? string.Empty,
    //    StageDisplayValue = reader["StageDisplayValue"]?.ToString() ?? string.Empty,

    //    MetricCategories = reader.IsDBNull(reader.GetOrdinal("MetricCategories"))
    //        ? null
    //        : reader["MetricCategories"]?.ToString(),
    //    CreatedOnUTC = reader.GetDateTime(reader.GetOrdinal("CreatedOnUTC")),
    //    UpdatedOnUTC = reader.IsDBNull(reader.GetOrdinal("UpdatedOnUTC"))
    //        ? null
    //        : reader.GetDateTime(reader.GetOrdinal("UpdatedOnUTC"))
    //});
    //}
    periodsHavingData = String.Join(", ", periodCodesHavingData);

    return new ApiResponse<PagedResponse<ReviewTaskDto>>()
    {
      Data = new PagedResponse<ReviewTaskDto>()
      {
        Items = tasks,
        TotalRecords = totalRecords,
        PageNumber = request.PageNumber,
        PageSize = request.PageSize
      },
      Success = true,
      Message = periodsHavingData
    };

  }

 public async Task<PagedResponse<ReviewStageListDto>> GetReviewStageListAsync( ReviewStageRequestFilter request,
                CancellationToken cancellationToken = default)
  {
    await using var connection =
        await _sqlConnectionFactory.CreateOpenConnectionAsync(
            cancellationToken);

    await using var command = new SqlCommand(
        StoredProcedures.ReviewTask.GetReviewStageList,
        connection);

    command.CommandType = CommandType.StoredProcedure;

    // Search
    command.Parameters.Add(
        "@Search", SqlDbType.NVarChar, 200
    ).Value = (object?)request.Search ?? DBNull.Value;

    // Filters
    command.Parameters.Add(
        "@ReviewStageId", SqlDbType.BigInt
    ).Value = (object?)request.ReviewStageId ?? DBNull.Value;

    command.Parameters.Add(
        "@ReportingPeriod", SqlDbType.VarChar, 50
    ).Value = (object?)request.ReportingPeriod ?? DBNull.Value;

    //command.Parameters.Add(
    //    "@Year", SqlDbType.Int
    //).Value = (object?)request.Year ?? DBNull.Value;

    //command.Parameters.Add(
    //    "@Quarter", SqlDbType.VarChar, 20
    //).Value = (object?)request.Quarter ?? DBNull.Value;

    command.Parameters.Add(
        "@TLMId", SqlDbType.BigInt
    ).Value = (object?)request.TLMId ?? DBNull.Value;

    command.Parameters.Add(
        "@ProgramId", SqlDbType.BigInt
    ).Value = (object?)request.ProgramId ?? DBNull.Value;

    command.Parameters.Add(
        "@L1UserId", SqlDbType.BigInt
    ).Value = (object?)request.L1UserId ?? DBNull.Value;

    command.Parameters.Add(
        "@AssignedUserId", SqlDbType.BigInt
    ).Value = (object?)request.AssignedUserId ?? DBNull.Value;

    command.Parameters.Add(
     "@RecordTypeId", SqlDbType.BigInt
    ).Value = (object?)request.RecordTypeId ?? DBNull.Value;

    // Review Scope
    command.Parameters.Add(
        "@ReviewScope", SqlDbType.VarChar, 20
    ).Value = request.ReviewScope;

    // Pagination
    command.Parameters.Add(
        "@PageNumber", SqlDbType.Int
    ).Value = request.PageNumber;

    command.Parameters.Add(
        "@PageSize", SqlDbType.Int
    ).Value = request.PageSize;

    // Sorting
    command.Parameters.Add(
        "@SortBy", SqlDbType.VarChar, 50
    ).Value = (object?)request.SortBy ?? DBNull.Value;

    command.Parameters.Add(
        "@SortDirection", SqlDbType.VarChar, 4
    ).Value = request.SortDirection;

    //// Total Count Output Parameter
    //var totalCountParameter = command.Parameters.Add(
    //    "@TotalCount", SqlDbType.BigInt);

    //totalCountParameter.Direction = ParameterDirection.Output;

    var reviewStages = new List<ReviewStageListDto>();

    int totalRecords = 0;

    await using (var reader =
        await command.ExecuteReaderAsync(cancellationToken))
    {
      // Cache column ordinals
      int reviewApprovalIdOrdinal =
          reader.GetOrdinal("ReviewApprovalId");

      int pinOrdinal =
          reader.GetOrdinal("Pin");

      int impactMasterIdOrdinal =
          reader.GetOrdinal("ImpactMasterId");

      int projectTitleOrdinal =
          reader.GetOrdinal("ProjectTitle");

      int projectTypeOrdinal =
          reader.GetOrdinal("ProjectType");

      int reportingPeriodOrdinal =
          reader.GetOrdinal("ReportingPeriod");

      int topLevelMetricOrdinal =
          reader.GetOrdinal("TopLevelMetric");

      int reviewStageOrdinal =
          reader.GetOrdinal("ReviewStage");

      int approverIdOrdinal =
          reader.GetOrdinal("ApproverId");

      int approverNameOrdinal =
          reader.GetOrdinal("ApproverName");

      int reviewStageStatusCodeOrdinal =
          reader.GetOrdinal("ReviewStageStatusCode");

      int reviewStageStatusOrdinal =
          reader.GetOrdinal("ReviewStageStatus");

      int projectStatusCodeOrdinal =
          reader.GetOrdinal("ProjectStatusCode");

      int projectStatusOrdinal =
          reader.GetOrdinal("ProjectStatus");

      int programIdOrdinal =
          reader.GetOrdinal("ProgramId");

      int programOrdinal =
          reader.GetOrdinal("Program");

      int assignedUserIdOrdinal =
          reader.GetOrdinal("AssignedUserId");

      int assignedUserNameOrdinal =
          reader.GetOrdinal("AssignedUserName");

      int updatedOnOrdinal =
          reader.GetOrdinal("UpdatedOn");

      while (await reader.ReadAsync(cancellationToken))
      {
        reviewStages.Add(new ReviewStageListDto
        {
          ReviewApprovalId =
                reader.IsDBNull(reviewApprovalIdOrdinal)
                ? null
                : reader.GetInt64(reviewApprovalIdOrdinal),

          Pin =
                reader.IsDBNull(pinOrdinal)
                ? null
                : reader.GetString(pinOrdinal),

          ImpactMasterId =
                reader.IsDBNull(impactMasterIdOrdinal)
                ? null
                : reader.GetInt64(impactMasterIdOrdinal),

          ProjectTitle =
                reader.IsDBNull(projectTitleOrdinal)
                ? null
                : reader.GetString(projectTitleOrdinal),

          ProjectType =
                reader.IsDBNull(projectTypeOrdinal)
                ? null
                : reader.GetString(projectTypeOrdinal),

          ReportingPeriod =
                reader.IsDBNull(reportingPeriodOrdinal)
                ? null
                : reader.GetString(reportingPeriodOrdinal),

          TopLevelMetric =
                reader.IsDBNull(topLevelMetricOrdinal)
                ? null
                : reader.GetString(topLevelMetricOrdinal),

          ReviewStage =
                reader.IsDBNull(reviewStageOrdinal)
                ? null
                : reader.GetString(reviewStageOrdinal),

          ApproverId =
                reader.IsDBNull(approverIdOrdinal)
                ? null
                : reader.GetInt64(approverIdOrdinal),

          ApproverName =
                reader.IsDBNull(approverNameOrdinal)
                ? null
                : reader.GetString(approverNameOrdinal),

          ReviewStageStatusCode =
                reader.IsDBNull(reviewStageStatusCodeOrdinal)
                ? null
                : reader.GetString(reviewStageStatusCodeOrdinal),

          ReviewStageStatus =
                reader.IsDBNull(reviewStageStatusOrdinal)
                ? null
                : reader.GetString(reviewStageStatusOrdinal),

          ProjectStatusCode =
                reader.IsDBNull(projectStatusCodeOrdinal)
                ? null
                : reader.GetString(projectStatusCodeOrdinal),

          ProjectStatus =
                reader.IsDBNull(projectStatusOrdinal)
                ? null
                : reader.GetString(projectStatusOrdinal),

          ProgramId =
                reader.IsDBNull(programIdOrdinal)
                ? null
                : reader.GetInt64(programIdOrdinal),

          Program =
                reader.IsDBNull(programOrdinal)
                ? null
                : reader.GetString(programOrdinal),

          AssignedUserId =
                reader.IsDBNull(assignedUserIdOrdinal)
                ? null
                : reader.GetInt64(assignedUserIdOrdinal),

          AssignedUserName =
                reader.IsDBNull(assignedUserNameOrdinal)
                ? null
                : reader.GetString(assignedUserNameOrdinal),

          UpdatedOn =
                reader.IsDBNull(updatedOnOrdinal)
                ? null
                : reader.GetDateTime(updatedOnOrdinal)
        });

        
      }

      // Result Set 2: Read total count
      if (await reader.NextResultAsync())
      {
        if (await reader.ReadAsync())
        {
          totalRecords = reader.GetInt32(
              reader.GetOrdinal("TotalRecords"));
        }
      }
    }

    return new PagedResponse<ReviewStageListDto>
    {
      Items = reviewStages,
      TotalRecords = totalRecords,
      PageNumber = request.PageNumber,
      PageSize = request.PageSize
    };
  

}
}
