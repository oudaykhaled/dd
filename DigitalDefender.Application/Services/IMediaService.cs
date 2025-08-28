using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application.Services
{
    public interface IMediaService
    {
        Task<MediaResponse> Get(GetMediaRequest request);
        Task<CreateUpdateMediaResponse> Create(CreateMediaRequest request);
        Task<DeleteMediaResponse> Delete(DeleteMediaRequest request);
        Task<byte[]> DownloadFileAsync(Guid mediaGuid);
    }
}
