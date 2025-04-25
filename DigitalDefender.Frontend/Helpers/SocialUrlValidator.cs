using DigitalDefender.Frontend.Models;
using DigitalDefender.Infrastructure.Models;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;

namespace DigitalDefender.Frontend.Helpers
{
    public class SocialUrlValidator : ISocialUrlValidator
    {
        private readonly RegexSetting _regexSetting;

        public SocialUrlValidator(IOptionsSnapshot<RegexSetting> regexSetting)
        {
            _regexSetting = regexSetting.Value;
        }

        public string RegexPattern(SocialType socialType)
        {
            string regexPattern = string.Empty;

            switch (socialType)
            {
                case SocialType.Instagram:
                    regexPattern = _regexSetting.Instagram;
                    break;
                case SocialType.Facebook:
                    regexPattern = _regexSetting.Facebook;
                    break;
                case SocialType.TikTok:
                    regexPattern = _regexSetting.TikTok;
                    break;
                case SocialType.Twitter:
                    regexPattern = _regexSetting.Twitter;
                    break;
            }

            return regexPattern;
        }
    }
}
