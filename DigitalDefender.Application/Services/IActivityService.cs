using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application.Services
{
    public interface IActivityService
    {
        Task<long> Count(BaseRequest request);
        Task<ActivityResponse> Get(GetActivityRequest request);
        Task<GetAllActivityResponse> GetAll(GetAllActivityRequest request);
        Task<CreateUpdateActivityResponse> Create(CreateActivityRequest request);
        Task<DeleteActivityResponse> Delete(DeleteActivityRequest request);
        Task<SearchActivityResponse> Search(SearchActivityRequest request);
        Task<ActivityResponse> GetByPostAndUser(Guid postGuid, Guid userGuid);
    }
}
