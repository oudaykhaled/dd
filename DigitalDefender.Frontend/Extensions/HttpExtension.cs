using Microsoft.AspNetCore.Mvc;
using DigitalDefender.Domain.Models.Request;

namespace DigitalDefender.Frontend.Extensions
{
    public static class HttpExtension
    {
        public static T FillBaseModel<T>(this HttpRequest requestMessage) where T : BaseRequest
        {
            T model = (T)Activator.CreateInstance(typeof(T));

            if (model != null)
            {
                model.IPAddress = requestMessage.HttpContext.Connection.RemoteIpAddress.ToString();
                model.UserAgent = requestMessage.Headers["User-Agent"].ToString();
            }

            return model;
        }

        public static T FillBaseModel<T>(this HttpRequest requestMessage, T model) where T : BaseRequest
        {
            if (model != null)
            {
                model.IPAddress = requestMessage.HttpContext.Connection.RemoteIpAddress.ToString();
                model.UserAgent = requestMessage.Headers["User-Agent"].ToString();
            }

            return model;
        }
    }
}
