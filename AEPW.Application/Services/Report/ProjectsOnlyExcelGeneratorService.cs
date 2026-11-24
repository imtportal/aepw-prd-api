using ClosedXML.Excel;
using AEPW.Application.DTOs.Report.ProjectsOnly;
using Microsoft.AspNetCore.Hosting;

namespace AEPW.Application.Services.Report
{
  public class ProjectsOnlyExcelGeneratorService
  {
    private readonly IWebHostEnvironment _environment;

    private static readonly HashSet<string> ExcludedMetricCodes =
        new(StringComparer.OrdinalIgnoreCase)
        {

                "MC1.11",
                "MC1.13",
                "MC1.21",
                "MC1.23"
        };

    private enum MetricValueType
    {
      Original,
      Baseline,
      RiskAdjusted
    }

    public ProjectsOnlyExcelGeneratorService(
            IWebHostEnvironment environment)
    {
      _environment = environment;
    }

    public byte[] GenerateProjectsOnlyExcel(
        ProjectsOnlyReportDto report)
    {
      var templatePath = Path.Combine(
          _environment.ContentRootPath,
          "Templates",
          "Report",
          "ProjectOn_Template.xlsx"
      );

      if (!File.Exists(templatePath))
      {
        throw new FileNotFoundException(
            "Projects Only Excel template was not found.",
            templatePath
        );
      }

      using var workbook = new XLWorkbook(templatePath);

      var worksheet = workbook.Worksheets.FirstOrDefault();

      if (worksheet == null)
      {
        throw new InvalidOperationException(
            "The Projects Only template does not contain a worksheet."
        );
      }

      const int headerRow = 2;
      const int dataStartRow = 3;

      //      const int pinColumn = 2;
      //      const int titleColumn = 3;
      //const int reportingPeriodColumn = 4;
      //const int firstMetricColumn = 5;

      const int pinColumn = 1;             // A
      const int titleColumn = 2;           // B
      const int reportingPeriodColumn = 3; // C
      const int firstMetricColumn = 4;     // D

      //var metricCodes = GetMetricCodes(report);
      // Get unique metric definitions
      // Get unique metric definitions
      var metricDefinitions = GetMetricDefinitions(report);

      // Build required Excel column order
      var columnLayout = BuildMetricColumnLayout(metricDefinitions);

      // Generate Excel headers and columns
      CreateMetricColumns(
          worksheet,
          headerRow,
          firstMetricColumn,
          columnLayout
      );

      // Calculate last metric column
      var lastMetricColumn =
          firstMetricColumn + columnLayout.Count - 1;



      //var lastMetricColumn =
      //          firstMetricColumn + (metricCodes.Count * 2) - 1;

      // Add generation metadata in Row 1.
      SetGenerationData(
          worksheet,
          report,
          Math.Max(5, lastMetricColumn)
      );

      var lastExistingRow =
                worksheet.LastRowUsed()?.RowNumber() ?? headerRow;

      if (lastExistingRow >= dataStartRow)
      {
        worksheet
            .Rows(dataStartRow, lastExistingRow)
            .Clear(XLClearOptions.Contents);
      }

      var currentRow = dataStartRow;


      // Check whether data is available
      if (report.Projects == null || !report.Projects.Any())
      {
        var templateRow = dataStartRow;

        // Display message in the Excel report
        //var messageRange = worksheet.Range(
        //    templateRow, 1,
        //    templateRow, 8
        //);

        var messageRange = worksheet.Range(
              templateRow, 1,
              templateRow, Math.Max(8, lastMetricColumn)
          );

        if (!messageRange.IsMerged())
        {
          messageRange.Merge();
        }

        worksheet.Cell(templateRow, 1).Value =
            "No data available for the selected filters";

        worksheet.Cell(templateRow, 1).Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        worksheet.Cell(templateRow, 1).Style.Alignment.Vertical =
            XLAlignmentVerticalValues.Center;

        worksheet.Cell(templateRow, 1).Style.Font.Bold = true;

        worksheet.Row(templateRow).Height = 25;

        // Return the generated Excel file containing the message
        using var emptyStream = new MemoryStream();

        workbook.SaveAs(emptyStream);

        return emptyStream.ToArray();
      }


      foreach (var project in report.Projects)
      {
        CopyRowStyle(
            worksheet,
            dataStartRow,
            currentRow,
            pinColumn,
            lastMetricColumn
        );

        worksheet.Cell(currentRow, pinColumn).Value =
            project.Pin;

        worksheet.Cell(currentRow, titleColumn).Value =
            project.ProjectTitle;

        worksheet.Cell(currentRow, reportingPeriodColumn).Value =
    project.ReportingPeriod;

        var currentColumn = firstMetricColumn;
        // -------------------------------------------------
        // Write Metric Values in Generated Column Order
        // -------------------------------------------------

        for (var i = 0; i < columnLayout.Count; i++)
        {
          var columnDefinition = columnLayout[i];

          decimal? metricValue = null;

          switch (columnDefinition.ValueType)
          {
            case MetricValueType.Original:

              project.OriginalMetrics.TryGetValue(
                  columnDefinition.MetricCode,
                  out metricValue
              );

              break;

            case MetricValueType.Baseline:

              project.BaselineMetrics.TryGetValue(
                  columnDefinition.MetricCode,
                  out metricValue
              );

              break;

            case MetricValueType.RiskAdjusted:

              project.RiskAdjustedMetrics.TryGetValue(
                  columnDefinition.MetricCode,
                  out metricValue
              );

              break;
          }

          SetDecimalValue(
              worksheet.Cell(
                  currentRow,
                  firstMetricColumn + i
              ),
              metricValue
          );
        }

        currentRow++;
      }

        ApplyDataFormatting(
        worksheet,
        dataStartRow,
        currentRow - 1,
        pinColumn,
        titleColumn,
        reportingPeriodColumn,
        firstMetricColumn,
        lastMetricColumn
    );



      using var stream = new MemoryStream();

      workbook.SaveAs(stream);

      return stream.ToArray();
    }

    //private static List<string> GetMetricCodes(
    //    ProjectsOnlyReportDto report)
    //{
    //    var metricCodes = new List<string>();

    //    foreach (var project in report.Projects)
    //    {
    //        foreach (var metricCode in project.OriginalMetrics.Keys)
    //        {
    //            if (string.IsNullOrWhiteSpace(metricCode))
    //            {
    //                continue;
    //            }

    //            if (ExcludedMetricCodes.Contains(metricCode))
    //            {
    //                continue;
    //            }

    //            if (!metricCodes.Contains(
    //                metricCode,
    //                StringComparer.OrdinalIgnoreCase))
    //            {
    //                metricCodes.Add(metricCode);
    //            }
    //        }

    //        foreach (var metricCode in project.RiskAdjustedMetrics.Keys)
    //        {
    //            if (string.IsNullOrWhiteSpace(metricCode))
    //            {
    //                continue;
    //            }

    //            if (ExcludedMetricCodes.Contains(metricCode))
    //            {
    //                continue;
    //            }

    //            if (!metricCodes.Contains(
    //                metricCode,
    //                StringComparer.OrdinalIgnoreCase))
    //            {
    //                metricCodes.Add(metricCode);
    //            }
    //        }
    //    }

    //    return metricCodes;
    //}
    private static List<ProjectsOnlyMetricDto> GetMetricDefinitions(
    ProjectsOnlyReportDto report)
    {
      var metricDefinitions = new List<ProjectsOnlyMetricDto>();

      var seenMetricIds = new HashSet<int>();

      foreach (var project in report.Projects)
      {
        foreach (var metric in project.Metrics)
        {
          if (string.IsNullOrWhiteSpace(metric.MetricCode))
            continue;

          if (ExcludedMetricCodes.Contains(metric.MetricCode))
            continue;

          if (seenMetricIds.Add(metric.MetricId))
          {
            metricDefinitions.Add(metric);
          }
        }
      }

      return metricDefinitions;
    }

    private static List<(
    string MetricCode,
    string Header,
    MetricValueType ValueType
)> BuildMetricColumnLayout(
    List<ProjectsOnlyMetricDto> metricDefinitions)
    {
      var columnLayout = new List<(
          string MetricCode,
          string Header,
          MetricValueType ValueType
      )>();

      // Get all Top-Level Metrics
      var topLevelMetrics = metricDefinitions
          .Where(x => x.IsTopLevel)
          .ToList();

      foreach (var topLevelMetric in topLevelMetrics)
      {
        var parentCode = topLevelMetric.MetricCode;

        // ---------------------------------------------
        // 1. TOP-LEVEL METRIC
        // Original -> Baseline -> Risk Adjusted
        // ---------------------------------------------

        columnLayout.Add((
            parentCode,
            $"{parentCode}",
            MetricValueType.Original
        ));

        columnLayout.Add((
            parentCode,
            $"{parentCode} Baseline",
            MetricValueType.Baseline
        ));

        columnLayout.Add((
            parentCode,
            $"{parentCode} (Risk Adjusted)",
            MetricValueType.RiskAdjusted
        ));

        // ---------------------------------------------
        // Get only children of current Top-Level Metric
        // ---------------------------------------------

        var childMetrics = metricDefinitions
            .Where(x =>
                !x.IsTopLevel &&
                x.ParentMetricId == topLevelMetric.MetricId)
            .ToList();

        // ---------------------------------------------
        // 2. L1 ORIGINAL METRICS
        // ---------------------------------------------

        foreach (var child in childMetrics)
        {
          columnLayout.Add((
              child.MetricCode,
              $"{child.MetricCode}",
              MetricValueType.Original
          ));
        }

        // ---------------------------------------------
        // 3. L1 BASELINE METRICS
        // ---------------------------------------------

        foreach (var child in childMetrics)
        {
          columnLayout.Add((
              child.MetricCode,
              $"{child.MetricCode} Baseline",
              MetricValueType.Baseline
          ));
        }

        // ---------------------------------------------
        // 4. L1 RISK ADJUSTED METRICS
        // ---------------------------------------------

        foreach (var child in childMetrics)
        {
          columnLayout.Add((
              child.MetricCode,
              $"{child.MetricCode} (Risk Adjusted)",
              MetricValueType.RiskAdjusted
          ));
        }
      }

      return columnLayout;
    }

    //private static void CreateMetricColumns(
    //        IXLWorksheet worksheet,
    //        int headerRow,
    //        int firstMetricColumn,
    //        List<string> metricCodes)
    //    {
    //        var templateOriginalColumn =
    //            firstMetricColumn;

    //        var templateRiskAdjustedColumn =
    //            firstMetricColumn + 1;

    //        var maxTemplateRow =
    //            worksheet.LastRowUsed()?.RowNumber() ?? headerRow;

    //  for (var i = 0; i < metricCodes.Count; i++)
    //  {
    //    var originalColumn =
    //        firstMetricColumn + (i * 2);

    //    var riskAdjustedColumn =
    //        originalColumn + 1;

    //    CopyColumnStyle(
    //        worksheet,
    //        templateOriginalColumn,
    //        originalColumn,
    //        maxTemplateRow
    //    );

    //    CopyColumnStyle(
    //        worksheet,
    //        templateRiskAdjustedColumn,
    //        riskAdjustedColumn,
    //        maxTemplateRow
    //    );

    //    var metricCode = metricCodes[i];

    //    worksheet.Cell(
    //        headerRow,
    //        originalColumn
    //    ).Value = $"Sum of {metricCode}";

    //    worksheet.Cell(
    //        headerRow,
    //        riskAdjustedColumn
    //    ).Value =
    //        $"Sum of {metricCode} (Risk Adjusted)";

    //    worksheet.Cell(
    //        headerRow,
    //        originalColumn
    //    ).Style.Alignment.WrapText = true;

    //    worksheet.Cell(
    //        headerRow,
    //        riskAdjustedColumn
    //    ).Style.Alignment.WrapText = true;

    //    worksheet.Column(originalColumn).AdjustToContents();
    //    worksheet.Column(riskAdjustedColumn).AdjustToContents();

    //    worksheet.Column(originalColumn).Width =
    //        Math.Max(15, worksheet.Column(originalColumn).Width);

    //    worksheet.Column(riskAdjustedColumn).Width =
    //        Math.Max(20, worksheet.Column(riskAdjustedColumn).Width);
    //  }
    //}
    private static void CreateMetricColumns(
    IXLWorksheet worksheet,
    int headerRow,
    int firstMetricColumn,
    List<(
        string MetricCode,
        string Header,
        MetricValueType ValueType
    )> columnLayout)
    {
      var templateOriginalColumn = firstMetricColumn;

      var templateRiskAdjustedColumn = firstMetricColumn + 1;

      var maxTemplateRow =
          worksheet.LastRowUsed()?.RowNumber() ?? headerRow;

      for (var i = 0; i < columnLayout.Count; i++)
      {
        var currentColumn = firstMetricColumn + i;

        var columnDefinition = columnLayout[i];

        // Original uses original template formatting.
        // Baseline and Risk Adjusted reuse the second template column.

        //var sourceColumn =
        //    columnDefinition.ValueType == MetricValueType.Original
        //        ? templateOriginalColumn
        //        : templateRiskAdjustedColumn;

        var sourceColumn =
    columnDefinition.ValueType == MetricValueType.Baseline
        ? templateRiskAdjustedColumn
        : templateOriginalColumn;

        CopyColumnStyle(
            worksheet,
            sourceColumn,
            currentColumn,
            maxTemplateRow
        );

        worksheet.Cell(headerRow, currentColumn).Value =
            columnDefinition.Header;



        worksheet.Cell(headerRow, currentColumn)
            .Style.Alignment.WrapText = true;

        // Apply background color to Baseline column
        //if (columnDefinition.ValueType == MetricValueType.Baseline)
        //{
        //  worksheet.Range(
        //      1,
        //      currentColumn,
        //      worksheet.LastRowUsed()?.RowNumber() ?? headerRow,
        //      currentColumn
        //  ).Style.Fill.BackgroundColor =
        //      XLColor.FromHtml("#CAEDFB");
        //}
        // Apply background color only to Baseline header
        if (columnDefinition.ValueType == MetricValueType.Baseline)
        {
          worksheet.Cell(headerRow, currentColumn)
              .Style.Fill.BackgroundColor =
                  XLColor.FromHtml("#CAEDFB");
        }
        worksheet.Column(currentColumn).AdjustToContents();

        worksheet.Column(currentColumn).Width =
            Math.Max(
                columnDefinition.ValueType == MetricValueType.Original
                    ? 15
                    : 20,
                worksheet.Column(currentColumn).Width
            );
      }
    }

    private static void CopyColumnStyle(
            IXLWorksheet worksheet,
            int sourceColumn,
            int targetColumn,
            int maxRow)
    {
      worksheet.Column(targetColumn).Width =
          worksheet.Column(sourceColumn).Width;

      for (var row = 1; row <= maxRow; row++)
      {
        var sourceCell =
            worksheet.Cell(row, sourceColumn);

        var targetCell =
            worksheet.Cell(row, targetColumn);

        targetCell.Style = sourceCell.Style;

        if (sourceCell.HasFormula)
        {
          targetCell.FormulaA1 =
              sourceCell.FormulaA1;
        }
      }
    }

    private static void CopyRowStyle(
        IXLWorksheet worksheet,
        int sourceRow,
        int targetRow,
        int firstColumn,
        int lastColumn)
    {
      if (sourceRow == targetRow)
      {
        return;
      }

      for (
          var column = firstColumn;
          column <= lastColumn;
          column++)
      {
        var sourceCell =
            worksheet.Cell(sourceRow, column);

        var targetCell =
            worksheet.Cell(targetRow, column);

        targetCell.Style = sourceCell.Style;
      }

      worksheet.Row(targetRow).Height =
          worksheet.Row(sourceRow).Height;
    }

    private static void SetDecimalValue(
        IXLCell cell,
        decimal? value)
    {
      if (value.HasValue)
      {
        // Truncate to 3 decimal places (no rounding)
        decimal truncatedValue =
            Math.Truncate(value.Value * 1000m) / 1000m;

        cell.Value = truncatedValue;

        cell.Style.NumberFormat.Format = "#,##0.000";
      }
      else
      {
        cell.Value = "-";

        cell.Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;
      }
    }


    private static void SetGenerationData(
        IXLWorksheet worksheet,
        ProjectsOnlyReportDto report,
        int lastColumn)
    {
      var generationData = report.ReportGenerationData;

      if (generationData == null)
        return;

      var range = worksheet.Range(1, 1, 1, lastColumn);

      if (!range.IsMerged())
        range.Merge();

      range.FirstCell().Value =
          $"Generated by {generationData.GeneratedByUser ?? string.Empty} " +
          $"on {generationData.GenerationDate:dd/MM/yyyy}";

      range.Style.Alignment.Horizontal =
          XLAlignmentHorizontalValues.Left;

      range.Style.Alignment.Vertical =
          XLAlignmentVerticalValues.Center;

      range.Style.Alignment.WrapText = false;
    }


 


    //private static void ApplyDataFormatting(
    //    IXLWorksheet worksheet,
    //    int startRow,
    //    int endRow,
    //    int pinColumn,
    //    int titleColumn,
    //    int reportingPeriodColumn,
    //    int firstMetricColumn,
    //    int metricCount)
    //{
    //  if (endRow < startRow)
    //  {
    //    return;
    //  }

    //  var lastMetricColumn =
    //      firstMetricColumn + (metricCount * 2) - 1;

    //  // Auto-adjust PIN column
    //  worksheet.Column(pinColumn).AdjustToContents();

    //  // Auto-adjust Project Title / Name column
    //  worksheet.Column(titleColumn).AdjustToContents();

    //  worksheet.Range(
    //      startRow,
    //      titleColumn,
    //      endRow,
    //      titleColumn
    //  ).Style.Alignment.WrapText = true;

    //  worksheet.Range(
    //      startRow,
    //      reportingPeriodColumn,
    //      endRow,
    //      reportingPeriodColumn
    //  ).Style.Alignment.WrapText = true;

    //  for (var row = startRow; row <= endRow; row++)
    //  {
    //    for (
    //        var column = firstMetricColumn;
    //        column <= lastMetricColumn;
    //        column++)
    //    {
    //      var cell = worksheet.Cell(row, column);

    //      if (cell.TryGetValue<decimal>(out decimal value))
    //      {
    //        cell.Value =
    //            Math.Truncate(value * 1000m) / 1000m;

    //        cell.Style.NumberFormat.Format = "#,##0.000";
    //      }
    //    }
    //  }

    //  // Auto-adjust metric columns based on formatted values
    //  for (
    //      var column = firstMetricColumn;
    //      column <= lastMetricColumn;
    //      column++)
    //  {
    //    worksheet.Column(column).AdjustToContents();
    //  }
    //}

    private static void ApplyDataFormatting(
    IXLWorksheet worksheet,
    int startRow,
    int endRow,
    int pinColumn,
    int titleColumn,
    int reportingPeriodColumn,
    int firstMetricColumn,
    int lastMetricColumn)
    {
      if (endRow < startRow)
      {
        return;
      }

      // Auto-adjust PIN column
      worksheet.Column(pinColumn).AdjustToContents();

      // Auto-adjust Project Title / Name column
      worksheet.Column(titleColumn).AdjustToContents();

      worksheet.Range(
          startRow,
          titleColumn,
          endRow,
          titleColumn
      ).Style.Alignment.WrapText = true;

      worksheet.Range(
          startRow,
          reportingPeriodColumn,
          endRow,
          reportingPeriodColumn
      ).Style.Alignment.WrapText = true;

      // Format all metric columns
      for (var row = startRow; row <= endRow; row++)
      {
        for (
            var column = firstMetricColumn;
            column <= lastMetricColumn;
            column++)
        {
          var cell = worksheet.Cell(row, column);

          if (cell.TryGetValue<decimal>(out decimal value))
          {
            cell.Value =
                Math.Truncate(value * 1000m) / 1000m;

            cell.Style.NumberFormat.Format = "#,##0.000";
          }
        }
      }

      // Auto-adjust metric columns
      for (
          var column = firstMetricColumn;
          column <= lastMetricColumn;
          column++)
      {
        worksheet.Column(column).AdjustToContents();
      }
    }

  }
}
