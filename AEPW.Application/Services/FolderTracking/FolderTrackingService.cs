using AEPW.Application.DTOs.Sharepoint;
using AEPW.Application.Interfaces.Services.FolderTracking;
using System;
using System.Diagnostics;

namespace AEPW.Application.Services.FolderTracking
{
    /// <summary>
    /// Service for tracking folder creation operations in SharePoint
    /// </summary>
    public sealed class FolderTrackingService : IFolderTrackingService
    {
        private FolderCreationTrackingDto? _currentTracking;
        private Stopwatch? _operationStopwatch;

        public void StartTracking(string? projectPin, string quarter, string recordType)
        {
            _currentTracking = new FolderCreationTrackingDto
            {
                ProjectPin = projectPin,
                Quarter = quarter,
                RecordType = recordType,
                TrackingStartTime = DateTime.UtcNow,
                Summary = new FolderCreationSummaryDto
                {
                    Status = "in_progress"
                }
            };

            _operationStopwatch = Stopwatch.StartNew();
        }

        public void RecordFolderCreated(string folderName, string folderPath, string? folderId, string? folderUrl)
        {
            if (_currentTracking == null)
                throw new InvalidOperationException("Tracking not started. Call StartTracking first.");

            var stopwatch = Stopwatch.StartNew();
            
            var operation = new FolderOperationResultDto
            {
                FolderName = folderName,
                FolderPath = folderPath,
                Status = "created",
                FolderId = folderId,
                FolderUrl = folderUrl,
                OperationTime = DateTime.UtcNow,
                DurationMs = stopwatch.ElapsedMilliseconds
            };

            _currentTracking.Operations.Add(operation);
            _currentTracking.Summary.TotalFoldersAttempted++;
            _currentTracking.Summary.SuccessfullyCreated++;
        }

        public void RecordFolderExisted(string folderName, string folderPath, string? folderId, string? folderUrl)
        {
            if (_currentTracking == null)
                throw new InvalidOperationException("Tracking not started. Call StartTracking first.");

            var stopwatch = Stopwatch.StartNew();

            var operation = new FolderOperationResultDto
            {
                FolderName = folderName,
                FolderPath = folderPath,
                Status = "existed",
                FolderId = folderId,
                FolderUrl = folderUrl,
                OperationTime = DateTime.UtcNow,
                DurationMs = stopwatch.ElapsedMilliseconds
            };

            _currentTracking.Operations.Add(operation);
            _currentTracking.Summary.TotalFoldersAttempted++;
            _currentTracking.Summary.AlreadyExisted++;
        }

        public void RecordFolderFailed(string folderName, string folderPath, string? errorMessage)
        {
            if (_currentTracking == null)
                throw new InvalidOperationException("Tracking not started. Call StartTracking first.");

            var stopwatch = Stopwatch.StartNew();

            var operation = new FolderOperationResultDto
            {
                FolderName = folderName,
                FolderPath = folderPath,
                Status = "failed",
                ErrorMessage = errorMessage,
                OperationTime = DateTime.UtcNow,
                DurationMs = stopwatch.ElapsedMilliseconds
            };

            _currentTracking.Operations.Add(operation);
            _currentTracking.Summary.TotalFoldersAttempted++;
            _currentTracking.Summary.Failed++;
        }

        public FolderCreationTrackingDto CompleteTracking(string? errorMessage = null)
        {
            if (_currentTracking == null)
                throw new InvalidOperationException("No tracking in progress.");

            _currentTracking.TrackingEndTime = DateTime.UtcNow;
            
            if (_operationStopwatch != null)
            {
                _operationStopwatch.Stop();
                _currentTracking.Summary.TotalDuration = _operationStopwatch.Elapsed;
            }

            // Determine overall status
            if (errorMessage != null)
            {
                _currentTracking.Summary.Status = "failed";
                _currentTracking.Summary.ErrorMessage = errorMessage;
            }
            else if (_currentTracking.Summary.Failed > 0)
            {
                _currentTracking.Summary.Status = "completed_with_errors";
                _currentTracking.Summary.ErrorMessage = 
                    $"{_currentTracking.Summary.Failed} folder(s) failed to create";
            }
            else
            {
                _currentTracking.Summary.Status = "completed";
            }

            var result = _currentTracking;
            _currentTracking = null;
            _operationStopwatch = null;

            return result;
        }

        public FolderCreationTrackingDto GetCurrentTracking()
        {
            if (_currentTracking == null)
                throw new InvalidOperationException("No tracking in progress.");

            return _currentTracking;
        }
    }
}
