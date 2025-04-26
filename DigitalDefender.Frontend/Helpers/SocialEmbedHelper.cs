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
        
        public async Task<string> GetFacebook(string link)
        {
            // Facebook doesn't have a simple OEmbed endpoint like Twitter or TikTok
            // Instead, we'll generate the embed code directly
            
            string result = null;
            
            if (!string.IsNullOrWhiteSpace(link))
            {
                // Check if the link is a video
                if (link.Contains("/videos/") || link.Contains("/watch/") || link.Contains("/reel/"))
                {
                    // Create a Facebook video embed
                    result = $"<iframe src=\"https://www.facebook.com/plugins/video.php?height=476&href={Uri.EscapeDataString(link)}&show_text=false&width=380&t=0\" width=\"380\" height=\"476\" style=\"border:none;overflow:hidden\" scrolling=\"no\" frameborder=\"0\" allowfullscreen=\"true\" allow=\"autoplay; clipboard-write; encrypted-media; picture-in-picture; web-share\" allowFullScreen=\"true\"></iframe>";
                }
                else
                {
                    // Create a Facebook post embed
                    result = $"<iframe src=\"https://www.facebook.com/plugins/post.php?href={Uri.EscapeDataString(link)}&show_text=true&width=500\" width=\"500\" height=\"687\" style=\"border:none;overflow:hidden\" scrolling=\"no\" frameborder=\"0\" allowfullscreen=\"true\" allow=\"autoplay; clipboard-write; encrypted-media; picture-in-picture; web-share\"></iframe>";
                }
            }
            
            return result;
        }
    }
}
