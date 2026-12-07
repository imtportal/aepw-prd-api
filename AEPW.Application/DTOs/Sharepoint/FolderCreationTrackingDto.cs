using System;
using System.Collections.Generic;

namespace AEPW.Application.DTOs.Sharepoint
{
    /// <summary>
    /// Tracks folder creation/failure details for a project
    /// </summary>
    public sealed class FolderCreationTrackingDto
    {
        public string ProjectPin { get; set; } = default!;
        public string Quarter { get; set; } = default!;
        public string RecordType { get; set; } = default!;
        public DateTime TrackingStartTime { get; set; }
        public DateTime? TrackingEndTime { get; set; }
        public FolderCreationSummaryDto Summary { get; set; } = new();
        public List<FolderOperationResultDto> Operations { get; set; } = new();
    }

    /// <summary>
    /// Summary of folder creation operations
    /// </summary>
    public sealed class FolderCreationSummaryDto
    {
        public int TotalFoldersAttempted { get; set; }
        public int SuccessfullyCreated { get; set; }
        public int AlreadyExisted { get; set; }
        public int Failed { get; set; }
        public TimeSpan TotalDuration { get; set; }
        public string Status { get; set; } = "pending"; // pending, in_progress, completed, failed
        public string? ErrorMessage { get; set; }
        /// <summary>
        /// Immediate quarter subfolders present in SharePoint when the summary is published.
        /// Excludes files and deeper descendants; Operations tracks folder creation attempts.
        /// </summary>
        public List<QuarterSubfolderDto> QuarterSubfolders { get; set; } = new();
    }

    /// <summary>
    /// An immediate subfolder of the quarter folder
    /// </summary>
    public sealed class QuarterSubfolderDto
    {
        public string FolderName { get; set; } = default!;
        public string FolderPath { get; set; } = default!;
        public string? FolderId { get; set; }
        public string? FolderUrl { get; set; }
    }

    /// <summary>
    /// Individual folder operation result
    /// </summary>
    public sealed class FolderOperationResultDto
    {
        public string FolderName { get; set; } = default!;
        public string FolderPath { get; set; } = default!;
        public string Status { get; set; } = default!; // created, existed, failed
        public string? FolderId { get; set; }
        public string? FolderUrl { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime OperationTime { get; set; }
        public long DurationMs { get; set; }
    }
}
