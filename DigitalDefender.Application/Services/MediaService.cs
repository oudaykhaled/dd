using DigitalDefender.Application.Logging;
using DigitalDefender.Domain;
using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Infrastructure.Core;
using DigitalDefender.Infrastructure.Models;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application.Services
{
    public class MediaService : BaseService, IMediaService
    {
        private readonly IStorageService _storageService;

        public MediaService(IUnitOfWork unitOfWork, ILogEngine logEngine, IConfiguration configuration, IStorageService storageService)
            : base(unitOfWork, logEngine, configuration)
        {
            _storageService = storageService;
        }

        public async Task<MediaResponse> Get(GetMediaRequest request)
        {
            MediaResponse response = null;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty)
                {
                    var media = _unitOfWork.GetRepository<Media>().Find(x => x.MediaGuid == request.Guid
                    && !x.IsDeleted).FirstOrDefault();
                    if (media != null)
                    {
                        response = new MediaResponse();
                        response.Guid = media.MediaGuid;
                        response.RelativeUrl = media.RelativeUrl;
                        response.Name = media.Name;
                        response.Extension = media.Extension;
                        response.Type = (int)media.MediaType;
                        response.Size = media.Size;
                        response.IsS3Storage = true;
                        response.S3Key = media.S3Key;
                        response.FullPath = media.S3Key; // For S3, the S3Key is the "path"
                    }
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<CreateUpdateMediaResponse> Create(CreateMediaRequest request)
        {
            CreateUpdateMediaResponse response = null;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                Console.WriteLine($"[MEDIA DEBUG] Create called - File: {request.File}, DataSize: {request.Data?.Length ?? 0}, User: {request.UserGuid}");
                
                if (!string.IsNullOrWhiteSpace(request.File)
                    && request.Data != null
                    && request.UserGuid != Guid.Empty)
                {
                    FileHelper fileHelper = new FileHelper();
                    var fileType = fileHelper.GetFileType(request.File);
                    Console.WriteLine($"[MEDIA DEBUG] File type detected: {fileType} for file: {request.File}");
                    
                    // Handle all file types, including Other
                    Media media = new Media();
                    media.MediaGuid = Guid.NewGuid();
                    media.Name = media.MediaGuid + Path.GetExtension(request.File);
                    media.Extension = Path.GetExtension(request.File);
                    media.MediaType = (MediaType)(int)fileType;

                    media.CreatedOn = DateTime.UtcNow;
                    media.Year = media.CreatedOn.Year;
                    media.Month = media.CreatedOn.Month;
                    media.Day = media.CreatedOn.Day;
                    media.CreatedBy = request.UserGuid;
                    media.Size = request.Data.Length;
                    media.IsS3Storage = true;

                    // Determine folder name based on file type
                    string folderName = fileType.ToString().ToLower();
                    
                    // Create S3 key with organized structure
                    string s3Key = $"{folderName}/{media.Year}/{media.Month:D2}/{media.Day:D2}/{media.MediaGuid}{media.Extension}";
                    media.S3Key = s3Key;

                    Console.WriteLine($"[S3 DEBUG] Uploading to S3 - Key: {s3Key}, Size: {request.Data.Length} bytes, MediaGuid: {media.MediaGuid}");

                    // Upload to S3
                    var uploadedKey = await _storageService.UploadFileAsync(request.Data, s3Key);
                    
                    if (!string.IsNullOrEmpty(uploadedKey))
                    {
                        Console.WriteLine($"[S3 SUCCESS] Upload successful - Key: {uploadedKey}, MediaGuid: {media.MediaGuid}");
                        
                        // Set relative URL for compatibility (though not used in S3)
                        media.RelativeUrl = $"/{folderName}/{media.Year}/{media.Month:D2}/{media.Day:D2}";

                        Console.WriteLine($"[DATABASE DEBUG] Inserting media record - GUID: {media.MediaGuid}, S3Key: {media.S3Key}");
                        await _unitOfWork.GetRepository<Media>().InsertAsync(media);

                        response = new CreateUpdateMediaResponse();
                        response.Guid = media.MediaGuid;
                        
                        Console.WriteLine($"[MEDIA SUCCESS] Media created successfully - GUID: {response.Guid}");
                        logModel.ExceptionLog(new Exception($"S3 UPLOAD SUCCESS: Key={uploadedKey}, Size={request.Data.Length} bytes, Type={fileType}"));
                    }
                    else
                    {
                        var errorMsg = $"S3 UPLOAD FAILED: uploadedKey is null or empty for s3Key={s3Key}";
                        Console.WriteLine($"[S3 ERROR] {errorMsg}");
                        logModel.ExceptionLog(new Exception(errorMsg));
                        throw new InvalidOperationException(errorMsg);
                    }
                }
                else
                {
                    var errorMsg = $"MEDIA CREATE FAILED: Invalid parameters - File: {request.File ?? "NULL"}, DataSize: {request.Data?.Length ?? 0}, UserGuid: {request.UserGuid}";
                    Console.WriteLine($"[MEDIA ERROR] {errorMsg}");
                    throw new InvalidOperationException(errorMsg);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MEDIA ERROR] Exception in Create: {ex.Message}");
                Console.WriteLine($"[MEDIA ERROR] Stack trace: {ex.StackTrace}");
                logModel.ExceptionLog(ex);
                throw; // Re-throw to ensure caller sees the error
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<DeleteMediaResponse> Delete(DeleteMediaRequest request)
        {
            DeleteMediaResponse response = new DeleteMediaResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty)
                {
                    var media = _unitOfWork.GetRepository<Media>().Find(x => x.MediaGuid == request.Guid
                    && !x.IsDeleted).FirstOrDefault();
                    if (media != null)
                    {
                        // Delete from S3 if it has an S3 key
                        if (!string.IsNullOrEmpty(media.S3Key))
                        {
                            try
                            {
                                await _storageService.DeleteFileAsync(media.S3Key);
                            }
                            catch (Exception s3Ex)
                            {
                                // Log S3 deletion error but continue with database deletion
                                logModel.ExceptionLog(new Exception($"Failed to delete file from S3: {s3Ex.Message}", s3Ex));
                            }
                        }

                        // Mark as deleted in database
                        var updateDefinition = Builders<Media>.Update.Set(x => x.IsDeleted, true);
                        var identityFilter = Builders<Media>.Filter.Eq(x => x.Identity, media.Identity);

                        await _unitOfWork.GetRepository<Media>().UpdateAsync(identityFilter, updateDefinition);

                        response.Success = true;
                        response.Guid = media.MediaGuid;
                    }
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<byte[]> DownloadFileAsync(Guid mediaGuid)
        {
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = mediaGuid;
            logModel.BeginLog();

            try
            {
                var media = _unitOfWork.GetRepository<Media>().Find(x => x.MediaGuid == mediaGuid
                && !x.IsDeleted).FirstOrDefault();
                
                if (media != null && !string.IsNullOrEmpty(media.S3Key))
                {
                    return await _storageService.DownloadFileAsync(media.S3Key);
                }
                
                throw new FileNotFoundException($"Media file not found for GUID: {mediaGuid}");
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
                throw;
            }
            finally
            {
                logModel.EndLog();
            }
        }
    }
}