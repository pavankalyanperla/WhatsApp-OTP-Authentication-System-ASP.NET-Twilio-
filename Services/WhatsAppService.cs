using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace WhatsAppOTP_Core.Services
{
    public class WhatsAppService
    {
        private readonly string _accountSid;
        private readonly string _authToken;
        private readonly string _fromNumber;
        private readonly string _appName;

        public WhatsAppService(IConfiguration config)
        {
            _accountSid = config["Twilio:AccountSid"]!;
            _authToken  = config["Twilio:AuthToken"]!;
            _fromNumber = config["Twilio:WhatsAppFrom"]!;
            _appName    = config["App:Name"] ?? "OTP Demo";
            TwilioClient.Init(_accountSid, _authToken);
        }

        public void SendOTP(string toPhone, string otp)
        {
            var to = toPhone.StartsWith("whatsapp:") ? toPhone : $"whatsapp:{toPhone}";

            MessageResource.Create(
                from: new PhoneNumber(_fromNumber),
                to:   new PhoneNumber(to),
                body: $"🔐 *{_appName} – OTP Verification*\n\n" +
                      $"Your one-time password is:\n\n*{otp}*\n\n" +
                      $"⏳ Valid for *5 minutes* only.\n" +
                      $"🚫 Do NOT share this OTP with anyone."
            );
        }
    }

    public static class PhoneHelper
    {
        public static string NormaliseToE164(string raw, string defaultCountry = "91")
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            var stripped = System.Text.RegularExpressions.Regex.Replace(raw.Trim(), @"[\s\-\(\)]", "");
            if (stripped.StartsWith("+"))  return stripped;
            if (stripped.StartsWith("00")) return "+" + stripped[2..];
            if (!stripped.StartsWith(defaultCountry)) return "+" + defaultCountry + stripped.TrimStart('0');
            return "+" + stripped;
        }

        public static string MaskPhone(string? e164)
        {
            if (string.IsNullOrEmpty(e164) || e164.Length < 6) return e164 ?? "";
            return e164[..^4].PadRight(e164.Length - 2, '*') + e164[^2..];
        }
    }
}
