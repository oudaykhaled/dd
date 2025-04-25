using DigitalDefender.Frontend.Models;
using Newtonsoft.Json;

namespace DigitalDefender.Frontend.Helpers
{
    public class SocialEmbedHelper : ISocialEmbedHelper
    {
        private readonly IConfiguration _configuration;

        public SocialEmbedHelper(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string TwitterOmbedUrl
        {
            get
            {
                string twitterOmbedUrl = null;

                if (_configuration["OEmbed:Twitter"] != null)
                    twitterOmbedUrl = _configuration["OEmbed:Twitter"];

                return twitterOmbedUrl;
            }
        }

        private string TiktokOmbedUrl
        {
            get
            {
                string tiktokOmbedUrl = null;

                if (_configuration["OEmbed:Tiktok"] != null)
                    tiktokOmbedUrl = _configuration["OEmbed:Tiktok"];

                return tiktokOmbedUrl;
            }
        }

        public async Task<string> GetTwitter(string link)
        {
            string result = null;
            string oembedUrl = TwitterOmbedUrl;

            if (!string.IsNullOrWhiteSpace(oembedUrl))
            {
                string fullUrl = oembedUrl + Uri.EscapeUriString(link);
                using HttpClient client = new HttpClient();
                var response = await client.GetAsync(fullUrl);
                if (response.IsSuccessStatusCode)
                {
                    string responseBody = await response.Content.ReadAsStringAsync();
                    if (!string.IsNullOrWhiteSpace(responseBody))
                    {
                        TwitterOEmbedModel oEmbedModel = JsonConvert.DeserializeObject<TwitterOEmbedModel>(responseBody);
                        if (oEmbedModel != null)
                            result = oEmbedModel.html;
                    }
                }
            }

            return result;
        }

        public async Task<string> GetTiktok(string link)
        {
            string result = null;
            string oembedUrl = TiktokOmbedUrl;

            if (!string.IsNullOrWhiteSpace(oembedUrl))
            {
                string fullUrl = oembedUrl + Uri.EscapeUriString(link);
                using HttpClient client = new HttpClient();
                var response = await client.GetAsync(fullUrl);
                if (response.IsSuccessStatusCode)
                {
                    string responseBody = await response.Content.ReadAsStringAsync();
                    if (!string.IsNullOrWhiteSpace(responseBody))
                    {
                        TiktokOEmbedModel oEmbedModel = JsonConvert.DeserializeObject<TiktokOEmbedModel>(responseBody);
                        if (oEmbedModel != null)
                            result = oEmbedModel.html;
                    }
                }
            }

            return result;
        }
    }
}
