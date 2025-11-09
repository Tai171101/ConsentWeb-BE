using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UIP_EConsent_API.Utilities
{
    public static class SystemConstant
    {
        public const int NumberLimitRequestForSubmitted = 5;
        public const int NumberLimitMinuteForSubmissionToken = 30;
        public const int NumberLimitMinuteForOtpExpiration = 5;
        public const int NumberLimitMaxResendOtpCount = 5;
        public const int NumberLimitMinOtpInterval = 60;
    }
}
