namespace DigitalDefender.Frontend.Helpers
{
    public interface ISocialEmbedHelper
    {
        Task<string> GetTwitter(string link);
        Task<string> GetTiktok(string link);
    }
}
