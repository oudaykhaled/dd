using Microsoft.AspNetCore.Http.HttpResults;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Infrastructure.Models;

namespace DigitalDefender.Frontend.Helpers
{
    public interface ISessionHelper : IDataHelper
    {
        #region Properties
        UserResponse User { get; set; }
        bool IsLoggedIn { get; set; }
        bool IsSuperAdmin { get; set; }
        Role Role { get; set; }
        string Path { get; set; }

        #endregion
    }
}
