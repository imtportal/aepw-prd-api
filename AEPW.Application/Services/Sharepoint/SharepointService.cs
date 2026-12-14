using AEPW.Application.DTOs.Lookup;
using AEPW.Application.DTOs.Review;
using AEPW.Application.DTOs.Sharepoint;
using AEPW.Application.Interfaces.Services.SharepointService;
using AEPW.Application.Interfaces.Services.FolderTracking;
using AEPW.Application.Interfaces.Repositories.FolderTracking;
using AEPW.Domain.Models.Sharepoint;
using Azure.Core;
using Azure.Identity;
using DocumentFormat.OpenXml.Presentation;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Models.ExternalConnectors;
using Microsoft.Identity.Client;
using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Runtime;
using System.Text;

namespace AEPW.Application.Services.Sharepoint
{
    public class SharepointService : ISharepointService
    {
        private readonly GraphServiceClient _graphServiceClient;
        private readonly SharePointSettings _settings;
        private readonly IConfiguration _configuration;
        private readonly IFolderTrackingService _folderTrackingService;
        private readonly IFolderTrackingRepository _folderTrackingRepository;
        private FolderCreationTrackingDto? _latestFolderTracking;

        public SharepointService(
            IOptions<SharePointSettings> options, 
            IConfiguration configuration,
            IFolderTrackingService folderTrackingService,
            IFolderTrackingRepository folderTrackingRepository)
            : this(options, configuration, folderTrackingService, folderTrackingRepository,
                new GraphServiceClient(
                    new ClientSecretCredential(options.Value.TenantId, options.Value.ClientId, options.Value.ClientSecret),
                    new[] { "https://graph.microsoft.com/.default" }))
        {
        }

        internal SharepointService(
            IOptions<SharePointSettings> options,
            IConfiguration configuration,
            IFolderTrackingService folderTrackingService,
            IFolderTrackingRepository folderTrackingRepository,
            GraphServiceClient graphServiceClient)
        {
            _settings = options.Value;
            _configuration = configuration;
            _folderTrackingService = folderTrackingService;
            _folderTrackingRepository = folderTrackingRepository;
            _graphServiceClient = graphServiceClient;
        }

        /// <summary>
        /// Gets the latest folder creation tracking data
        /// </summary>
        public FolderCreationTrackingDto? GetLatestFolderTracking()
        {
            return _latestFolderTracking;
        }

        // private async Task<DriveItem> CreateFolderIfNotExistsAsync(
        // string driveId,
        // string parentPath,
        // string folderName)
        // {

        //       string fullPath = string.IsNullOrEmpty(parentPath)
        //         ? $"{folderName}"
        //         : $"{parentPath}/{folderName}";

        //     try
        //     {
        //         return await _graphServiceClient
        //             .Drives[driveId]
        //             .Root
        //             .ItemWithPath(fullPath)
        //             .GetAsync();
        //     }
        //     catch (Exception e)
        //     {
        //         var newFolder = new DriveItem
        //         {
        //             Name = folderName,
        //             Folder = new Folder()
        //         };

        //         // Root folder creation
        //         if (string.IsNullOrEmpty(parentPath))
        //         {
        //             var root = await _graphServiceClient
        //                 .Drives[driveId]
        //                 .Root
        //                 .GetAsync();

        //             return await _graphServiceClient
        //                 .Drives[driveId]
        //                 .Items[root.Id]
        //                 .Children
        //                 .PostAsync(newFolder);
        //         }

        //         var parentFolder = await _graphServiceClient
        //             .Drives[driveId]
        //             .Root
        //             .ItemWithPath(parentPath)
        //             .GetAsync();

        //         return await _graphServiceClient
        //             .Drives[driveId]
        //             .Items[parentFolder.Id]
        //             .Children
        //             .PostAsync(newFolder);
        //     }
        // }


        private async Task<DriveItem> CreateFolderIfNotExistsAsync(
            string driveId,
            string parentPath,
            string folderName,
            Dictionary<string, DriveItem> folderCache)
        {
            string fullPath = string.IsNullOrWhiteSpace(parentPath)
                ? folderName
                : $"{parentPath}/{folderName}";

            try
            {
                if (string.IsNullOrWhiteSpace(folderName))
                    throw new ArgumentException("Folder name cannot be empty.");

                if (folderName.Contains('/'))
                    throw new ArgumentException("Folder name cannot contain '/'.");

                if (folderCache.TryGetValue(fullPath, out var cachedFolder))
                {
                    _folderTrackingService.RecordFolderExisted(folderName, fullPath, cachedFolder.Id, cachedFolder.WebUrl);
                    return cachedFolder;
                }

                DriveItem parentFolder;
                if (string.IsNullOrWhiteSpace(parentPath))
                {
                    parentFolder = await _graphServiceClient
                        .Drives[driveId]
                        .Root
                        .GetAsync()
                        ?? throw new InvalidOperationException(
                            "Unable to retrieve SharePoint root folder.");
                }
                else
                {
                    parentFolder = await GetFolderByPathAsync(driveId, parentPath, folderCache);
                }

                var newFolder = new DriveItem
                {
                    Name = folderName,
                    Folder = new Folder(),
                    AdditionalData = new Dictionary<string, object>
                    {
                        ["@microsoft.graph.conflictBehavior"] = "fail"
                    }
                };

                DriveItem? result;
                bool existed = false;
                try
                {
                    result = await _graphServiceClient
                        .Drives[driveId]
                        .Items[parentFolder.Id]
                        .Children
                        .PostAsync(newFolder);
                }
                catch (Microsoft.Kiota.Abstractions.ApiException ex) when (ex.ResponseStatusCode == 409)
                {
                    existed = true;
                    result = await _graphServiceClient
                        .Drives[driveId]
                        .Root
                        .ItemWithPath(fullPath)
                        .GetAsync();
                }

                if (result == null)
                    throw new InvalidOperationException($"Failed to create or retrieve folder: {fullPath}");

                if (existed)
                    _folderTrackingService.RecordFolderExisted(folderName, fullPath, result.Id, result.WebUrl);
                else
                    _folderTrackingService.RecordFolderCreated(folderName, fullPath, result.Id, result.WebUrl);

                folderCache[fullPath] = result;
                return result;
            }
            catch (Exception ex)
            {
                _folderTrackingService.RecordFolderFailed(folderName, fullPath, ex.Message);
                throw;
            }
        }

        private async Task<DriveItem> GetFolderByPathAsync(
            string driveId,
            string folderPath,
            Dictionary<string, DriveItem> folderCache)
        {
            if (folderCache.TryGetValue(folderPath, out var cachedFolder))
                return cachedFolder;

            var folder = await _graphServiceClient
                .Drives[driveId]
                .Root
                .ItemWithPath(folderPath)
                .GetAsync();

            if (folder == null)
            {
                throw new InvalidOperationException(
                    $"Parent folder not found: {folderPath}");
            }

            folderCache[folderPath] = folder;

            return folder;
        }

        internal static async Task<List<QuarterSubfolderDto>> GetQuarterSubfoldersAsync(
            GraphServiceClient graphClient, string driveId, string? quarterFolderId, string quarterPath)
        {
            if (string.IsNullOrWhiteSpace(quarterFolderId))
                throw new InvalidOperationException("Quarter folder ID was not returned.");

            var children = graphClient.Drives[driveId].Items[quarterFolderId].Children;
            var page = await children.GetAsync(config =>
                config.QueryParameters.Select = new[] { "id", "name", "folder", "webUrl" });
            var subfolders = new List<QuarterSubfolderDto>();

            while (true)
            {
                if (page?.Value == null)
                    throw new InvalidOperationException("Unable to retrieve quarter folder children.");

                foreach (var item in page.Value.Where(item => item.Folder != null))
                {
                    if (string.IsNullOrWhiteSpace(item.Name))
                        throw new InvalidOperationException("A quarter subfolder has no name.");

                    subfolders.Add(new QuarterSubfolderDto
                    {
                        FolderName = item.Name,
                        FolderPath = $"{quarterPath}/{item.Name}",
                        FolderId = item.Id,
                        FolderUrl = item.WebUrl
                    });
                }

                if (string.IsNullOrEmpty(page.OdataNextLink))
                    return subfolders;

                page = await children.WithUrl(page.OdataNextLink).GetAsync();
            }
        }


        private async Task<DriveItem> CreateFolderAsync(
        string driveId,
        string parentPath,
        string folderName)
        {
            var newFolder = new DriveItem
            {
                Name = folderName,
                Folder = new Folder()
            };

            // Create under root
            if (string.IsNullOrEmpty(parentPath))
            {
                var root = await _graphServiceClient
                    .Drives[driveId]
                    .Root
                    .GetAsync();

                return await _graphServiceClient
                    .Drives[driveId]
                    .Items[root.Id]
                    .Children
                    .PostAsync(newFolder);
            }

            // Create under an existing parent folder
            var parentFolder = await _graphServiceClient
                .Drives[driveId]
                .Root
                .ItemWithPath(parentPath)
                .GetAsync();

            DriveItem? result = await _graphServiceClient
                .Drives[driveId]
                .Items[parentFolder.Id]
                .Children
                .PostAsync(newFolder);

            return result;
        }

        // public async Task<string> CreateDataCollectionFolderInSharepoint(SharepointHierarchyFolderCreationDto project)
        // {
        //     var documentLibrary = await GetDocumentLibraryAsync();
        //     string quarterFolderUrl;

        //     // 1. Ensure Project folder exists
        //     await CreateFolderIfNotExistsAsync(
        //         documentLibrary.Id,
        //         string.Empty,
        //         project.ProjectPin);

        //     // 2. Ensure Quarter folder exists
        //     string quarterPath = project.ProjectPin;

        //     DriveItem quarterFolder = await CreateFolderIfNotExistsAsync(
        //         documentLibrary.Id,
        //         quarterPath,
        //         project.Quarter);

        //     quarterFolderUrl = quarterFolder.WebUrl;

        //     return quarterFolderUrl;

        // }

        public async Task<string> CreateRootFolderForCorpInSharepoint(SharepointHierarchyFolderCreationDto project)
        {
            ArgumentNullException.ThrowIfNull(project);

            if (string.IsNullOrWhiteSpace(project.Quarter))
                throw new ArgumentException("Quarter is required.");

            string projectFolderName = project.ImpactMasterId.ToString();
            _folderTrackingService.StartTracking(projectFolderName, project.Quarter, "CORPORATE");
            _latestFolderTracking = null;

            try
            {
                var documentLibrary = await GetDocumentLibraryAsync();
                var folderCache = new Dictionary<string, DriveItem>(
                    StringComparer.OrdinalIgnoreCase);

                DriveItem projectFolder = await CreateFolderIfNotExistsAsync(
                    documentLibrary.Id,
                    string.Empty,
                    projectFolderName,
                    folderCache);

                DriveItem quarterFolder = await CreateFolderIfNotExistsAsync(
                    documentLibrary.Id,
                    projectFolderName,
                    project.Quarter,
                    folderCache);

                try
                {
                    _folderTrackingService.GetCurrentTracking().Summary.QuarterSubfolders =
                        await GetQuarterSubfoldersAsync(
                            _graphServiceClient, documentLibrary.Id, quarterFolder.Id,
                            $"{projectFolderName}/{project.Quarter}");
                }
                catch (Exception ex)
                {
                    _folderTrackingService.GetCurrentTracking().Summary.ErrorMessage = 
                        $"Failed to retrieve quarter subfolders: {ex.Message}";
                }

                _latestFolderTracking = _folderTrackingService.CompleteTracking();
                
                return quarterFolder.WebUrl
                    ?? throw new InvalidOperationException(
                        "Quarter folder URL was not returned.");
            }
            finally
            {
                if (_latestFolderTracking == null)
                {
                    _latestFolderTracking = _folderTrackingService.CompleteTracking();
                }
            }
        }

        public async Task<string> CreateDataCollectionFolderInSharepoint(
            SharepointHierarchyFolderCreationDto project)
        {
            ArgumentNullException.ThrowIfNull(project);

            //if (string.IsNullOrWhiteSpace(project.ProjectPin))
            //    throw new ArgumentException("ProjectPin is required.");

            if (string.IsNullOrWhiteSpace(project.Quarter))
                throw new ArgumentException("Quarter is required.");

            string projectFolderName = project.ImpactMasterId + (!String.IsNullOrEmpty(project.ProjectPin) ? ("_" + project.ProjectPin) : "");
            //string projectFolderName = project.ImpactMasterId + (!String.IsNullOrEmpty(project.ProjectPin) ? ("_" + project.ProjectPin) : "");

            _folderTrackingService.StartTracking(projectFolderName, project.Quarter, "DataCollection");
            _latestFolderTracking = null;

            try
            {
                var documentLibrary = await GetDocumentLibraryAsync();

                var folderCache = new Dictionary<string, DriveItem>(
                    StringComparer.OrdinalIgnoreCase);


                DriveItem projectFolder = await CreateFolderIfNotExistsAsync(
                    documentLibrary.Id,
                    string.Empty,
                    projectFolderName,
                    folderCache);

                DriveItem quarterFolder = await CreateFolderIfNotExistsAsync(
                    documentLibrary.Id,
                    projectFolderName,
                    project.Quarter,
                    folderCache);

                _folderTrackingService.GetCurrentTracking().Summary.QuarterSubfolders =
                    await GetQuarterSubfoldersAsync(
                        _graphServiceClient, documentLibrary.Id, quarterFolder.Id,
                        $"{projectFolderName}/{project.Quarter}");

                _latestFolderTracking = _folderTrackingService.CompleteTracking();
                
                return quarterFolder.WebUrl
                    ?? throw new InvalidOperationException(
                        "Quarter folder URL was not returned.");
            }
            finally
            {
                if (_latestFolderTracking == null)
                {
                    _latestFolderTracking = _folderTrackingService.CompleteTracking();
                }
            }
        }

        // public async Task<string> CreateLaunchFoldersInSharepoint(SharepointHierarchyFolderCreationDto project, string recordType)
        // {
        //     var documentLibrary = await GetDocumentLibraryAsync();
        //     string quarterFolderUrl;

        //     // 1. Ensure Project folder exists
        //     await CreateFolderIfNotExistsAsync(
        //         documentLibrary.Id,
        //         string.Empty,
        //         project.ProjectPin);

        //     // 2. Ensure Quarter folder exists
        //     string quarterPath = project.ProjectPin;

        //     DriveItem quarterFolder = await CreateFolderIfNotExistsAsync(
        //         documentLibrary.Id,
        //         quarterPath,
        //         project.Quarter);

        //     quarterFolderUrl = quarterFolder.WebUrl;

        //     //string topicParentPath = $"{_configuration["SharepointReviewRootDirectoryUrl"] ?? "https://amicustechnologydev.sharepoint.com/sites/JayDevSite/aepwimtevidencelib"}/{project.ProjectPin}/{project.Quarter}";
        //     string topicParentPath = recordType.ToLower() == "corporate" ? $"{project.Title}/{project.Quarter}" : $"{project.ProjectPin}/{project.Quarter}";

        //     // 3. Process Topics
        //     foreach (var topic in project.Topics)
        //     {
        //         // Ensure Topic folder exists
        //         await CreateFolderIfNotExistsAsync(
        //             documentLibrary.Id,
        //             topicParentPath,
        //             topic.TopicName);

        //         string metricParentPath =
        //             $"{topicParentPath}/{topic.TopicName}";


        //         foreach (var k in project.L1MetricCodes)
        //         {
        //             string parentMetricCode = k.Key;

        //             SharepointHierarchyFolderCreationL1TopTopic parentMetric = k.Value;

        //             if (parentMetric.CategoryCode != topic.TopicName)
        //             {
        //                 continue;
        //             }

        //             await CreateFolderIfNotExistsAsync(
        //                         documentLibrary.Id,
        //                         metricParentPath,
        //                         (parentMetricCode)
        //                     );


        //             // L1 folder creation
        //             foreach (L1MetricCodeEvidenceTypeCodeDto l1MetricCodeObj in parentMetric.L1MetricCodes)
        //             {
        //                 await CreateFolderIfNotExistsAsync(
        //                             documentLibrary.Id,
        //                             metricParentPath + "/" + parentMetricCode,
        //                             (l1MetricCodeObj.MetricCode));

        //                 //if (!String.IsNullOrEmpty(evCode))
        //                 //{
        //                 //     await CreateFolderIfNotExistsAsync(
        //                 //            documentLibrary.Id,
        //                 //            metricParentPath + "/" + parentMetricCode + "/" + l1MetricCodeObj.MetricCode,
        //                 //            (evCode));
        //                 // }
        //                 //else
        //                 // {
        //                 //}



        //             }
        //         }


        //     }

        //     // Evidence Type Folder creation
        //     foreach (var topic in project.Topics)
        //     {
        //         foreach (var k in project.L1MetricCodes)
        //         {
        //             string parentMetricCode = k.Key;
        //             SharepointHierarchyFolderCreationL1TopTopic parentMetric = k.Value;

        //             if (parentMetric.CategoryCode != topic.TopicName)
        //             {
        //                 continue;
        //             }


        //             foreach (L1MetricCodeEvidenceTypeCodeDto l1MetricCodeObj in parentMetric.L1MetricCodes)
        //             {
        //                 string metricParentPath =
        //                  $"{topicParentPath}/{topic.TopicName}";

        //                 foreach (string evCode in l1MetricCodeObj.EvidenceTypeCodes)
        //                 {
        //                     if (!String.IsNullOrEmpty(evCode))
        //                     {
        //                         await CreateFolderIfNotExistsAsync(
        //                                documentLibrary.Id,
        //                                metricParentPath + "/" + parentMetricCode + "/" + l1MetricCodeObj.MetricCode,
        //                                (evCode));
        //                     }
        //                 }
        //             }

        //         }

        //     }

        //     // 4. Process Metric Code folders
        //     //foreach (string metricCode in topic.TopLevelMetricCodes)
        //     //{
        //     //    await CreateFolderIfNotExistsAsync(
        //     //        documentLibrary.Id,
        //     //        metricParentPath,
        //     //        metricCode);
        //     //}


        //     return quarterFolderUrl;
        // }


        public async Task<string> CreateLaunchFoldersInSharepoint(
            SharepointHierarchyFolderCreationDto project,
            string recordType)
        {
            ArgumentNullException.ThrowIfNull(project);

            if (string.IsNullOrWhiteSpace(project.Quarter))
                throw new ArgumentException("Quarter is required.");

            if (string.IsNullOrWhiteSpace(recordType))
                throw new ArgumentException("RecordType is required.");

            if (project.ImpactMasterId <= 0)
                throw new ArgumentException("ImpactMasterId is required.");

            //string projectPin = string.Equals(recordType, "corporate", StringComparison.OrdinalIgnoreCase) 
            //    ? project.Title 
            //    : project.ProjectPin;

            string projectFolderName = project.ImpactMasterId + (!String.IsNullOrEmpty(project.ProjectPin) ? ("_" + project.ProjectPin) : "");

            if (String.IsNullOrEmpty(project.ProjectPin))
            {
                Console.WriteLine("Corporate found:" + project.ImpactMasterId);
            }

            _folderTrackingService.StartTracking(
                string.IsNullOrWhiteSpace(project.ProjectPin) ? null : project.ProjectPin,
                project.Quarter, recordType);
            _latestFolderTracking = null;

            try
            {
                var documentLibrary = await GetDocumentLibraryAsync();

                var folderCache = new Dictionary<string, DriveItem>(
                    StringComparer.OrdinalIgnoreCase);

                // Determine project folder name.
                //string projectFolderName = string.Equals(
                //    recordType,
                //    "corporate",
                //    StringComparison.OrdinalIgnoreCase)
                //        ? project.Title
                //        : project.ProjectPin;
                 

                if (string.IsNullOrWhiteSpace(projectFolderName))
                    throw new ArgumentException("Project folder name is required.");

                // 1. Create Project and Quarter folders.
                DriveItem quarterFolder = await CreateFolderIfNotExistsAsync(
                    documentLibrary.Id,
                    string.Empty,
                    projectFolderName,
                    folderCache);

                quarterFolder = await CreateFolderIfNotExistsAsync(
                    documentLibrary.Id,
                    projectFolderName,
                    project.Quarter,
                    folderCache);

                string topicParentPath =
                    $"{projectFolderName}/{project.Quarter}";

                // 2. Process Topics and associated metrics.
                foreach (var topic in project.Topics ?? Enumerable.Empty<dynamic>())
                {
                    if (string.IsNullOrWhiteSpace(topic.TopicName))
                        continue;

                    string topicPath =
                        $"{topicParentPath}/{topic.TopicName}";

                    // Create Topic folder.
                    await CreateFolderIfNotExistsAsync(
                        documentLibrary.Id,
                        topicParentPath,
                        topic.TopicName,
                        folderCache);

                    // 3. Process matching Parent Metric folders.
                    foreach (var metric in project.L1MetricCodes)
                    {
                        string parentMetricCode = metric.Key;

                        var parentMetric = metric.Value;

                        if (!string.Equals(
                            parentMetric.CategoryCode,
                            topic.TopicName,
                            StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        string metricPath =
                            $"{topicPath}/{parentMetricCode}";

                        // Create Parent Metric folder.
                        await CreateFolderIfNotExistsAsync(
                            documentLibrary.Id,
                            topicPath,
                            parentMetricCode,
                            folderCache);

                        // 4. Process L1 Metric folders.
                        foreach (var l1Metric in parentMetric.L1MetricCodes)
                        {
                            string l1MetricPath =
                                $"{metricPath}/{l1Metric.MetricCode}";

                            await CreateFolderIfNotExistsAsync(
                                documentLibrary.Id,
                                metricPath,
                                l1Metric.MetricCode,
                                folderCache);

                            // 5. Process Evidence Type folders.
                            foreach (string evidenceCode in
                                l1Metric.EvidenceTypeCodes
                                    .Where(x => !string.IsNullOrWhiteSpace(x))
                                    .Distinct(StringComparer.OrdinalIgnoreCase))
                            {
                                await CreateFolderIfNotExistsAsync(
                                    documentLibrary.Id,
                                    l1MetricPath,
                                    evidenceCode,
                                    folderCache);
                            }
                        }
                    }
                }

                string quarterUrl = quarterFolder.WebUrl
                    ?? throw new InvalidOperationException(
                        "Quarter folder URL was not returned.");

                _latestFolderTracking = _folderTrackingService.CompleteTracking();
                await _folderTrackingRepository.SaveSummaryAsync(project.ImpactMasterId, _latestFolderTracking);
                return quarterUrl;
            }
            catch (Exception ex) when (_latestFolderTracking == null)
            {
                _latestFolderTracking = _folderTrackingService.CompleteTracking(ex.Message);
                try
                {
                    await _folderTrackingRepository.SaveSummaryAsync(project.ImpactMasterId, _latestFolderTracking);
                }
                catch (Exception saveException)
                {
                    throw new AggregateException("Folder creation failed and its summary could not be saved.", ex, saveException);
                }
                throw;
            }
        }


        public async Task<DriveItem?> UploadFileAsync(Stream stream, string fileName, string folderPath)
        {

            var documentLibrary = await GetDocumentLibraryAsync();

            // //Open a readable stream 
            // using var stream = file.OpenReadStream();
            //It targets the specific document library(Drives[documentLibrary.Id]), navigates from its root folder(Root),
            //targets your specific target file path(ItemWithPath),
            //and uses an HTTP PUT request(.Content.PutAsync) to stream the file contents directly up to SharePoint.
            var uploadPath = $"{folderPath}/{fileName}";


            DriveItem? response = await _graphServiceClient
                .Drives[documentLibrary.Id]
                .Root
                .ItemWithPath(uploadPath)
                .Content
                .PutAsync(stream);

            //delay here
            //await Task.Delay(5000);

            return response;
        }

        public async Task<bool> UpdateTemplateExcelForReview(string folderPath, IFormFile file)
        {
            var documentLibrary = await GetDocumentLibraryAsync();
            var site = await GetSiteAsync();

            string fileName = String.Empty;
            string quarterFolderUrl;
            string driveId = documentLibrary.Id;

            DriveItemCollectionResponse? children = await _graphServiceClient
                .Drives[driveId]
                .Root
                .ItemWithPath(folderPath)
                .Children
                .GetAsync();

            try
            {
                if (children != null)
                {
                    foreach (var child in children.Value)
                    {
                        if (String.IsNullOrEmpty(fileName))
                        {
                            fileName = child.Name;
                            break;
                        }

                        // await DeleteFileAsync(child.Id);
                    }
                }

                Stream stream = file.OpenReadStream();
                await UploadFileAsync(stream, fileName, folderPath);

            }
            catch
            {
                return false;
            }

            return true;

        }

        public async Task<bool> DeleteFileAsync(string itemId)
        {

            var documentLibrary = await GetDocumentLibraryAsync();

            // //Open a readable stream 
            // using var stream = file.OpenReadStream();
            //It targets the specific document library(Drives[documentLibrary.Id]), navigates from its root folder(Root),
            //targets your specific target file path(ItemWithPath),
            //and uses an HTTP PUT request(.Content.PutAsync) to stream the file contents directly up to SharePoint.
            //var uploadPath = $"{folderPath}/{fileName}.xlsx";


            try
            {
                await _graphServiceClient
                .Drives[documentLibrary.Id]
                .Items[itemId]
                .DeleteAsync();

                return true;
            }
            catch (Exception e)
            {
                return false;
            }

        }

        public async Task<bool> DeleteFoldersAsync(List<string> folderNames)
        {

            var documentLibrary = await GetDocumentLibraryAsync();

            // //Open a readable stream 
            // using var stream = file.OpenReadStream();
            //It targets the specific document library(Drives[documentLibrary.Id]), navigates from its root folder(Root),
            //targets your specific target file path(ItemWithPath),
            //and uses an HTTP PUT request(.Content.PutAsync) to stream the file contents directly up to SharePoint.
            //var uploadPath = $"{folderPath}/{fileName}.xlsx";

            try
            {
                foreach (string folderName in folderNames)
                {
                    await _graphServiceClient
                    .Drives[documentLibrary.Id]
                    .Root
                    .ItemWithPath(folderName)
                    .DeleteAsync()
                    ;

                }

                return true;
            }
            catch (Exception e)
            {
                return false;
            }

        }

        public async Task<string> DownloadFileAsync(string fileName, string accessToken)
        {
            var documentLibrary = await GetDocumentLibraryAsync();
            //var downloadPath = $"{folderPath}/{fileName}";
            var httpClient = new HttpClient();

            var app = ConfidentialClientApplicationBuilder
                .Create("") // client id
                .WithClientSecret("") // client secret
                .WithAuthority($"") // tenantid
                .Build();


            var result = await app.AcquireTokenForClient(
            new[] { "https://amicustechnologydev.sharepoint.com/.default" })
            .ExecuteAsync();

            accessToken = result.AccessToken;

            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            string sharePointUrl = fileName;

            var encodedUrl = Convert.ToBase64String(

            System.Text.Encoding.UTF8.GetBytes(sharePointUrl))

            .TrimEnd('=')

            .Replace('/', '_')

            .Replace('+', '-');

            // Get the file stream from Graph
            Stream stream = await _graphServiceClient
            .Shares[sharePointUrl]
            .DriveItem
            //.Root
            //.WithUrl(fileName)
            .Content
            //.Request()
            .GetAsync();

            // Convert to Base64 string (easy to send back to UI)
            using (var ms = new MemoryStream())
            {
                await stream.CopyToAsync(ms);
                byte[] fileBytes
                    = ms.ToArray();
                //= await httpClient.GetByteArrayAsync(sharePointUrl);
                return Convert.ToBase64String(fileBytes);
            }
        }

        private async Task<Site?> GetSiteAsync()
        {
            //var hostname = "amicustechnologydev.sharepoint.com";
            var hostname = _configuration["SharePointSettings:HostName"];

            var relativePath = "/sites/" + _configuration["SharePointSettings:RelativePath"];
            //var relativePath = "/sites" + / JayDevSite";
            //var relativePath = "/sites/fcd5145-8e02-4979-aeef-796304a431f0";
            string finalSitePath = $"{hostname}:{relativePath}";
            //string finalSitePath = $"{hostname}{relativePath}";


            var site = await _graphServiceClient
                .Sites[$"{finalSitePath}"]
                .GetAsync();

            if (site == null)
            {
                throw new Exception("SharePoint site not found.");
            }

            return site;
        }

        private async Task<Drive> GetDocumentLibraryAsync()
        {
            var site = await GetSiteAsync();

            //var site = await _graphServiceClient
            //    .Sites["fcd5145-8e02-4979-aeef-796304a431f0"]
            //    .GetAsync();

            var drives = await _graphServiceClient
                .Sites[site.Id]
                .Drives
                .GetAsync();

            var documentLibrary = drives?.Value?
                .FirstOrDefault(d =>
                    d.Name != null &&
                    d.Name.Equals(
                        _settings.DocumentLibrary,
                        StringComparison.OrdinalIgnoreCase));

            if (documentLibrary == null)
            {
                throw new Exception("Document library not found.");
            }

            return documentLibrary;
        }



        public async Task<string> RenameAllSharepointFolders(
         
        List<ImpactMasterLookupDto> param)
        {
            var documentLibrary = await GetDocumentLibraryAsync();
            var site = await GetSiteAsync();

            string fileName = String.Empty;
            string quarterFolderUrl;
            string driveId = documentLibrary.Id;

            int renamedCount = 0;
            int failedToRenameCount = 0;
            //for (i = 0; i <= 10; i++)
            foreach (ImpactMasterLookupDto item in param)
            {
                try
                {
                    
                    //var folder = await _graphServiceClient
                    //    .Drives[driveId]
                    //    .Root
                    //    .ItemWithPath(item.Pin)
                    //    .GetAsync();
                    
                    var folder = await _graphServiceClient
                        .Drives[driveId]
                        .Root
                        .ItemWithPath(item.ImpactMasterId)
                        .GetAsync();

                    if (folder == null)
                        continue;

                    var update = new DriveItem
                    {
                        Name = item.ImpactMasterId.ToString() + (String.IsNullOrEmpty(item.Pin) ? ("") : ("_" + item.Pin))
                    };

                    await _graphServiceClient
                        .Drives[driveId]
                        .Items[folder.Id]
                        .PatchAsync(update);

                    renamedCount = renamedCount + 1;
                }
                catch (Exception ex)
                {
                    //throw (ex);
                    failedToRenameCount = failedToRenameCount + 1;
                    // log and continue
                }
            }

            string response = "failed to rename:" + failedToRenameCount + ", Successfully renamed: " + renamedCount;

            Console.WriteLine(response);

            return response;
        }
    }
}