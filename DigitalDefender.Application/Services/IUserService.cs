using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;

namespace DigitalDefender.Application.Services
{
    public interface IUserService
    {
        Task<UserResponse> CMSLogin(LoginRequest request);
        Task<UserResponse> Login(LoginRequest request);
        Task<List<RoleResponse>> GetAllCMSRoles(BaseRequest request);
        Task<CreateUpdateUserResponse> Create(CreateUserRequest request);
        Task<bool> ResetPassword(ResetPasswordRequest request);
        Task<CreateUpdateUserResponse> Update(UpdateUserRequest request);
        Task<ActivateDeactivateUserResponse> ActivateDeactivate(ActivateDeactivateUserRequest request);
        Task<UserResponse> Get(GetUserRequest request);
        Task<GetAllUserResponse> GetAll(GetAllUserRequest request);
        Task<DeleteUserResponse> Delete(DeleteUserRequest request);
    }
}
