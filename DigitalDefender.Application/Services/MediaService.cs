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
                        response.FullPath = CombinePaths(_storageService.StorageDirectory, 
                            media.MediaType + "", 
                            media.Year + "", media.Month + "", media.Day + "", 
                            media.MediaGuid + media.Extension);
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
                if (!string.IsNullOrWhiteSpace(request.File)
                    && request.Data != null
                    && request.UserGuid != Guid.Empty)
                {
                    FileHelper fileHelper = new FileHelper();
                    var fileType = fileHelper.GetFileType(request.File);
                    switch (fileType)
                    {
                        case FileType.Image:
                        case FileType.Video:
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

                            string fullPath = Path.Combine(_storageService.StorageDirectory, fileType + "");

                            if (!Directory.Exists(fullPath))
                                Directory.CreateDirectory(fullPath);

                            fullPath = Path.Combine(fullPath, media.CreatedOn.Year + "");

                            if (!Directory.Exists(fullPath))
                                Directory.CreateDirectory(fullPath);

                            fullPath = Path.Combine(fullPath, media.CreatedOn.Month + "");

                            if (!Directory.Exists(fullPath))
                                Directory.CreateDirectory(fullPath);

                            fullPath = Path.Combine(fullPath, media.CreatedOn.Day + "");

                            if (!Directory.Exists(fullPath))
                                Directory.CreateDirectory(fullPath);

                            string filePath = System.IO.Path.Combine(fullPath, media.MediaGuid + media.Extension);
                            File.WriteAllBytes(filePath, request.Data);

                            media.RelativeUrl = fullPath.Replace(_storageService.StorageDirectory, "");

                            await _unitOfWork.GetRepository<Media>().InsertAsync(media);

                            response = new CreateUpdateMediaResponse();
                            response.Guid = media.MediaGuid;
                            break;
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
                        var updateDefinition = Builders<Post>.Update.Set(x => x.IsDeleted, true);
                        var Identityfilter = Builders<Post>.Filter.Eq(x => x.Identity, media.Identity);

                        await _unitOfWork.GetRepository<Post>().UpdateAsync(Identityfilter, updateDefinition);

                        response.Success = true;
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

        private string CombinePaths(params string[] paths)
        {
            if (paths == null)
            {
                throw new ArgumentNullException("paths");
            }
            return paths.Aggregate(Path.Combine);
        }
    }
}
