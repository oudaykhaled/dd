using Newtonsoft.Json;

namespace DigitalDefender.Frontend.Extensions
{
    public static class SessionExtension
    {
        public static void SetObjectAsJson(this ISession session, string key, object value)
        {
            session.SetString(key, JsonConvert.SerializeObject(value));
        }

        public static T GetObjectFromJson<T>(this ISession session, string key)
        {
            try
            {
                var value = session.GetString(key);
                return value == null ? default : JsonConvert.DeserializeObject<T>(value);
            }
            catch (Exception ex)
            {
                return default;
            }
        }

        public static void Set<T>(this ISession session, string key, T value)
        {
            if (value != null)
                session.SetString(key, JsonConvert.SerializeObject(value));
            else
                session.SetString(key, null);
        }

        public static T Get<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            return value == null ? default : JsonConvert.DeserializeObject<T>(value);
        }
    }
}
