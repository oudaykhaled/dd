using DigitalDefender.Application.Logging;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using DigitalDefender.Infrastructure.Core;
using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Infrastructure.Models;
using static System.Net.Mime.MediaTypeNames;
using Amazon.Runtime.Internal;
using System.Collections.Generic;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace DigitalDefender.Application.Services
{
    public class UserService : BaseService, IUserService
    {
        private readonly IPasswordService _passwordService;

        public UserService(IUnitOfWork unitOfWork, ILogEngine logEngine, IConfiguration configuration, IPasswordService passwordService)
            : base(unitOfWork, logEngine, configuration)
        {
            _passwordService = passwordService;
        }

        public async Task<UserResponse> CMSLogin(LoginRequest request)
        {
            UserResponse response = null;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (!string.IsNullOrWhiteSpace(request.Email))
                {
                    var user = _unitOfWork.GetRepository<User>().Find(x => x.Email == request.Email
                    && x.IsActive && !x.IsDeleted).FirstOrDefault();
                    if (user != null)
                    {
                        if (!string.IsNullOrWhiteSpace(user.Role)
                            && (user.Role == SystemRoles.ADMIN || user.Role == SystemRoles.SUPERADMIN))
                        {
                            if (!string.IsNullOrWhiteSpace(request.Password)
                            && _passwordService.ValidatePassword(request.Password, user.Password))
                            {
                                response = new UserResponse();
                                response.FirstName = user.FirstName;
                                response.LastName = user.LastName;
                                response.Email = user.Email;
                                response.Media = user.Media;
                                response.Role = user.Role;
                                response.Guid = user.UserGuid;
                            }
                        }
                    }
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(request.Device))
                    {
                        var user = _unitOfWork.GetRepository<User>().Find(x => x.Device == request.Device
                                    && x.IsActive).FirstOrDefault();
                        if (user == null)
                        {
                            user = new User();
                            user.Device = request.Device;
                            user.IsActive = true;
                            user.UserGuid = Guid.NewGuid();
                            user.CreatedOn = DateTime.UtcNow;
                            user.Role = SystemRoles.ANONYMOUS;
                            await _unitOfWork.GetRepository<User>().InsertAsync(user);
                        }

                        response = new UserResponse();
                        response.FirstName = user.FirstName;
                        response.LastName = user.LastName;
                        response.Email = user.Email;
                        response.Media = user.Media;
                        response.Role = user.Role;
                        response.Guid = user.UserGuid;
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

        public async Task<UserResponse> Login(LoginRequest request)
        {
            UserResponse response = null;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (!string.IsNullOrWhiteSpace(request.Email) && IsValidEmail(request.Email))
                {
                    var user = _unitOfWork.GetRepository<User>().Find(x => x.Email == request.Email
                    && x.IsActive).FirstOrDefault();
                    if (user != null)
                    {
                        response = new UserResponse();
                        response.FirstName = user.FirstName;
                        response.LastName = user.LastName;
                        response.Email = user.Email;
                        response.Media = user.Media;
                        response.Role = user.Role;
                        response.Guid = user.UserGuid;
                    }
                    else
                    {
                        user = new User();
                        user.Email = request.Email;
                        user.IsActive = true;
                        user.UserGuid = Guid.NewGuid();
                        user.CreatedOn = DateTime.UtcNow;
                        user.Role = SystemRoles.MEMBER;

                        await _unitOfWork.GetRepository<User>().InsertAsync(user);

                        response = new UserResponse();
                        response.FirstName = user.FirstName;
                        response.LastName = user.LastName;
                        response.Email = user.Email;
                        response.Media = user.Media;
                        response.Role = user.Role;
                        response.Guid = user.UserGuid;
                    }
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(request.Device))
                    {
                        var user = _unitOfWork.GetRepository<User>().Find(x => x.Device == request.Device
                                    && x.IsActive).FirstOrDefault();
                        if (user == null)
                        {
                            user = new User();
                            user.Device = request.Device;
                            user.IsActive = true;
                            user.UserGuid = Guid.NewGuid();
                            user.CreatedOn = DateTime.UtcNow;
                            user.Role = SystemRoles.ANONYMOUS;
                            await _unitOfWork.GetRepository<User>().InsertAsync(user);
                        }

                        response = new UserResponse();
                        response.FirstName = user.FirstName;
                        response.LastName = user.LastName;
                        response.Email = user.Email;
                        response.Media = user.Media;
                        response.Role = user.Role;
                        response.Guid = user.UserGuid;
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

        public async Task<List<RoleResponse>> GetAllCMSRoles(BaseRequest request)
        {
            List<RoleResponse> response = new List<RoleResponse>();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                var Systemfilter = Builders<Role>.Filter.Eq(x => x.Type, (int)RoleType.System);
                var SUPERADMIN = Builders<Role>.Filter.Eq(x => x.Tag, SystemRoles.SUPERADMIN);
                var query = Systemfilter & !SUPERADMIN;

                var roles = _unitOfWork.GetRepository<Role>().Find(query);
                if (roles != null)
                {
                    response = roles.Select(x => new RoleResponse()
                    {
                        Type = x.Type,
                        Level = x.Level,
                        Name = x.Name,
                        Tag = x.Tag,
                    }).ToList();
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

        public async Task<CreateUpdateUserResponse> Create(CreateUserRequest request)
        {
            CreateUpdateUserResponse response = new CreateUpdateUserResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (!string.IsNullOrWhiteSpace(request.Email)
                    && !string.IsNullOrWhiteSpace(request.Password))
                {
                    List<Role> roles = _unitOfWork.GetRepository<Role>().FindAll().ToList();

                    User user = _unitOfWork.GetRepository<User>().Find(x => x.Email == request.Email && x.IsActive && !x.IsDeleted).FirstOrDefault();
                    if (user == null)
                    {
                        user = new User();
                        user.FirstName = request.FirstName;
                        user.LastName = request.LastName;
                        user.Email = request.Email;
                        user.Password = _passwordService.CreateHash(request.Password);
                        user.IsActive = true;
                        user.Role = SystemRoles.ADMIN;
                        user.UserGuid = Guid.NewGuid();
                        user.CreatedOn = DateTime.UtcNow;

                        await _unitOfWork.GetRepository<User>().InsertAsync(user);

                        response.Guid = user.UserGuid;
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

        public async Task<bool> ResetPassword(ResetPasswordRequest request)
        {
            bool response = false;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty
                    && !string.IsNullOrWhiteSpace(request.Password))
                {
                    var user = _unitOfWork.GetRepository<User>().Find(x => x.UserGuid == request.Guid
                    && x.IsActive).FirstOrDefault();
                    if (user != null)
                    {
                        var updateDefinition = Builders<User>.Update
                            .Set(x => x.ModifiedOn, DateTime.UtcNow)
                            .Set(x => x.Password, _passwordService.CreateHash(request.Password));
                        var Identityfilter = Builders<User>.Filter.Eq(x => x.Identity, user.Identity);

                        await _unitOfWork.GetRepository<User>().UpdateAsync(Identityfilter, updateDefinition);
                        response = true;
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

        public async Task<CreateUpdateUserResponse> Update(UpdateUserRequest request)
        {
            CreateUpdateUserResponse response = new CreateUpdateUserResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty
                    && !string.IsNullOrWhiteSpace(request.Email))
                {
                    var user = _unitOfWork.GetRepository<User>().Find(x => x.UserGuid == request.Guid
                    && x.IsActive).FirstOrDefault();
                    if (user != null)
                    {
                        var updateDefinition = Builders<User>.Update
                            .Set(x => x.ModifiedOn, DateTime.UtcNow)
                            .Set(x => x.FirstName, request.FirstName)
                            .Set(x => x.LastName, request.LastName);
                        var Identityfilter = Builders<User>.Filter.Eq(x => x.Identity, user.Identity);

                        await _unitOfWork.GetRepository<User>().UpdateAsync(Identityfilter, updateDefinition);
                        response.Guid = user.UserGuid;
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

        public async Task<ActivateDeactivateUserResponse> ActivateDeactivate(ActivateDeactivateUserRequest request)
        {
            ActivateDeactivateUserResponse response = new ActivateDeactivateUserResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty)
                {
                    var user = _unitOfWork.GetRepository<User>().Find(x => x.UserGuid == request.Guid && !x.IsDeleted).FirstOrDefault();
                    if (user != null)
                    {
                        var updateDefinition = Builders<User>.Update.Set(p => p.IsActive, !user.IsActive).Set(x => x.ModifiedOn, DateTime.UtcNow);
                        var Identityfilter = Builders<User>.Filter.Eq(x => x.Identity, user.Identity);

                        await _unitOfWork.GetRepository<User>().UpdateAsync(Identityfilter, updateDefinition);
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

        public async Task<UserResponse> Get(GetUserRequest request)
        {
            UserResponse response = null;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty)
                {
                    var user = _unitOfWork.GetRepository<User>().Find(x => x.UserGuid == request.Guid
                    && x.IsActive).FirstOrDefault();
                    if (user != null)
                    {
                        response = new UserResponse();
                        response.FirstName = user.FirstName;
                        response.LastName = user.LastName;
                        response.Email = user.Email;
                        response.Media = user.Media;
                        response.Role = user.Role;
                        response.Guid = user.UserGuid;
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

        public async Task<GetAllUserResponse> GetAll(GetAllUserRequest request)
        {
            GetAllUserResponse response = new GetAllUserResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.PageSize <= 0)
                    request.PageSize = 10;

                if (request.PageNumber <= 0)
                    request.PageNumber = 1;

                var IsDeletedfilter = Builders<User>.Filter.Eq(x => x.IsDeleted, false);
                var Adminfilter = Builders<User>.Filter.Eq(x => x.Role, SystemRoles.ADMIN);
                var query = IsDeletedfilter & Adminfilter;

                var users = _unitOfWork.GetRepository<User>().Find(query, pageIndex: request.PageNumber, size: request.PageSize);
                if (users != null)
                {
                    response.TotalCount = await _unitOfWork.GetRepository<User>().FindAsQueryAble(query).CountDocumentsAsync();

                    response.Users = users.Select(x => new UserResponse()
                    {
                        Guid = x.UserGuid,
                        FirstName = x.FirstName,
                        LastName = x.LastName,
                        Email = x.Email,
                        Media = x.Media,
                        Role = x.Role,
                        IsActive = x.IsActive
                    }).ToList();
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

        public async Task<DeleteUserResponse> Delete(DeleteUserRequest request)
        {
            DeleteUserResponse response = new DeleteUserResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty)
                {
                    var user = _unitOfWork.GetRepository<User>().Find(x => x.UserGuid == request.Guid
                    && x.IsActive).FirstOrDefault();
                    if (user != null)
                    {
                        var updateDefinition = Builders<User>.Update.Set(x => x.IsActive, false).Set(x => x.IsDeleted, true);
                        var Identityfilter = Builders<User>.Filter.Eq(x => x.Identity, user.Identity);

                        await _unitOfWork.GetRepository<User>().UpdateAsync(Identityfilter, updateDefinition);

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

        private bool IsValidEmail(string emailaddress)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(emailaddress))
                {
                    Regex regex = new Regex(@"^([\w\.\-]+)@([\w\-]+)((\.(\w){2,3})+)$");
                    Match match = regex.Match(emailaddress);
                    return match.Success;
                    
                    /*MailAddress m = new MailAddress(emailaddress);
                    return true;*/
                }
            }
            catch (FormatException)
            {
            }
            return false;
        }
    }
}
