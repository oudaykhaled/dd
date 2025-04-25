using Microsoft.AspNetCore.Http.HttpResults;
using DigitalDefender.Frontend.Extensions;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Infrastructure.Models;

namespace DigitalDefender.Frontend.Helpers
{
    public class SessionHelper : DataHelper, ISessionHelper
    {
        public SessionHelper(IConfiguration configuration, IHttpContextAccessor httpContextAccessor, IWebHostEnvironment webHostEnvironment) 
            : base(configuration, httpContextAccessor, webHostEnvironment)
        {
            if (_session.GetString("Global_User") != null)
                User = _session.GetObjectFromJson<UserResponse>("Global_User");

            if (_session.GetString("Global_IsLoggedIn") != null)
                IsLoggedIn = bool.Parse(_session.GetString("Global_IsLoggedIn"));

            if (_session.GetString("Global_IsSuperAdmin") != null)
                IsSuperAdmin = bool.Parse(_session.GetString("Global_IsSuperAdmin"));

            if (_session.GetString("Global_Role") != null)
                Role = _session.GetObjectFromJson<Role>("Global_Role");
        }

        #region User Properties

        public UserResponse User
        {
            get
            {
                if (_session.GetString("Global_User") != null)
                    return _session.GetObjectFromJson<UserResponse>("Global_User");
                return null;
            }
            set { _session.SetObjectAsJson("Global_User", value); }
        }

        public string Path
        {
            get
            {
                if (_session.GetString("Global_Path") != null)
                    return _session.Get<string>("Global_Path");
                return null;
            }
            set { _session.Set<string>("Global_Path", value); }
        }

        public bool IsLoggedIn
        {
            get
            {
                if (_session.GetString("Global_IsLoggedIn") != null)
                    return bool.Parse(_session.GetString("Global_IsLoggedIn"));
                return false;
            }
            set { _session.SetObjectAsJson("Global_IsLoggedIn", value); }
        }

        public bool IsSuperAdmin
        {
            get
            {
                if (_session.GetString("Global_IsSuperAdmin") != null)
                    return bool.Parse(_session.GetString("Global_IsSuperAdmin"));
                return false;
            }
            set { _session.SetObjectAsJson("Global_IsSuperAdmin", value); }
        }

        public Role Role
        {
            get
            {
                if (_session.GetString("Global_Role") != null)
                    return _session.GetObjectFromJson<Role>("Global_Role");
                return null;
            }
            set { _session.SetObjectAsJson("Global_Role", value); }
        }

        #endregion
    }
}
