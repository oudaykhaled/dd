using DigitalDefender.Application.Logging;
using DigitalDefender.Application.Services;
using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Frontend.Extensions;
using DigitalDefender.Frontend.Filters;
using DigitalDefender.Frontend.Helpers;
using DigitalDefender.Infrastructure.Models;
using Microsoft.AspNetCore.Mvc;

namespace DigitalDefender.Frontend.Controllers
{
    public class UserController : CMSBaseController
    {
        private readonly IUserService _userService;

        public UserController(ILogEngine logEngine,
            IDataHelper dataHelper,
            ISessionHelper sessionHelper,
            IUserService userService)
           : base(logEngine, dataHelper, sessionHelper)
        {
            _userService = userService;
        }

        [Route("User")]
        [Route("User/Index")]
        [AuthorizationRoleFilter(SystemRoles.SUPERADMIN)]
        public ActionResult Index(Guid? teamGuid)
        {
            ViewBag.TeamGuid = teamGuid;
            return View();
        }

        [AuthorizationRoleFilter(SystemRoles.SUPERADMIN)]
        public async Task<ActionResult> AddOrEdit(Guid? guid)
        {
            BaseRequest baseRequest = Request.FillBaseModel<BaseRequest>();
            ViewBag.Roles = await _userService.GetAllCMSRoles(baseRequest);

            if (!guid.HasValue)
                return View(new UserResponse());
            else
            {
                var _request = Request.FillBaseModel<GetUserRequest>();
                _request.Guid = guid.Value;

                UserResponse _obj = await _userService.Get(_request);

                return View(_obj);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> AddOrEdit(UpdateUserRequest obj)
        {
            try
            {
                UpdateUserRequest _request = Request.FillBaseModel<UpdateUserRequest>(obj);

                CreateUpdateUserResponse _response;

                if (obj.Guid == Guid.Empty)
                {
                    _response = await _userService.Create(obj);
                }
                else
                {
                    _response = await _userService.Update(obj);
                }

                if (_response != null)
                {
                    return Json(new { success = true, message = "Saved Successfully" });
                }
                else
                {
                    return Json(new { success = false, message = "Add or edit failed" });
                }
            }
            catch (Exception ex)
            {
                _logEngine.OnException(ex, "AddOrEdit");
                return Json(new { success = false, message = "Something went wrong!" });
            }
        }

        public async Task<JsonResult> GetData(string filter)
        {
            GetAllUserRequest _request = Request.FillBaseModel<GetAllUserRequest>();
            _request.PageNumber = 0;
            _request.PageSize = 1000;

            var _response = await _userService.GetAll(_request);

            if (_response != null)
            {
                return Json(new { success = true, data = _response.Users });
            }
            else
            {
                return Json(new { success = false, message = "Something went wrong!" });
            }
        }

        [HttpPost]
        [AuthorizationRoleFilter(SystemRoles.SUPERADMIN)]
        public async Task<JsonResult> Delete(Guid guid)
        {
            try
            {
                DeleteUserRequest _request = Request.FillBaseModel<DeleteUserRequest>();
                _request.Guid = guid;

                var _response = await _userService.Delete(_request);

                bool _success = _response != null;
                string _message = _success ? "Deleted Successfully" : "Something went wrong!";

                return Json(new { success = _success, message = _message });
            }
            catch (Exception ex)
            {
                _logEngine.OnException(ex, "Delete");
                return Json(new { success = false, message = "Something went wrong!" });
            }
        }


        [HttpPost]
        [AuthorizationRoleFilter(SystemRoles.SUPERADMIN)]
        public async Task<JsonResult> ActivateDeactivate(Guid id)
        {
            try
            {
                ActivateDeactivateUserRequest _request = Request.FillBaseModel<ActivateDeactivateUserRequest>();
                _request.Guid = id;

                ActivateDeactivateUserResponse _response = await _userService.ActivateDeactivate(_request);

                if (_response != null && _response.Success)
                {
                    return Json(new { success = true });
                }
                else
                {
                    return Json(new { success = false, message = "Something went wrong!" });
                }
            }
            catch (Exception ex)
            {
                _logEngine.OnException(ex, "ActivateDeactivate");
                return Json(new { success = false, message = "Something went wrong!" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> ResetPassword(ResetPasswordRequest obj)
        {
            try
            {
                ResetPasswordRequest _request = Request.FillBaseModel<ResetPasswordRequest>(obj);
                var _response = await _userService.ResetPassword(_request);

                if (_response)
                {
                    return Json(new { success = true, message = "Saved Successfully" });
                }
                else
                {
                    return Json(new { success = false, message = "Something went wrong!" });
                }
            }
            catch (Exception ex)
            {
                _logEngine.OnException(ex, "ResetPassword");
                return Json(new { success = false, message = "Something went wrong!" });
            }
        }

        [AuthorizationRoleFilter(SystemRoles.SUPERADMIN)]
        public ActionResult ResetPassword(Guid? guid)
        {
            if (guid.HasValue)

                ViewBag.Guid = guid;

            return View();
        }
    }
}
