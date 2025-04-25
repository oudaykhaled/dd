using DigitalDefender.Infrastructure.Models;

namespace DigitalDefender.Frontend.Helpers
{
    public interface ISocialUrlValidator
    {
        string RegexPattern(SocialType socialType);
    }
}
