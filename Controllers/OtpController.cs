using WhatsAppOTP_Core.Models;
using WhatsAppOTP_Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace WhatsAppOTP_Core.Controllers
{
    public class OtpController : Controller
    {
        private readonly WhatsAppService _wa;

        public OtpController(WhatsAppService wa) => _wa = wa;

        [HttpGet]
        public IActionResult Send() => View(new OtpViewModel());

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Send(OtpViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.PhoneNumber))
            { model.Message = "Please enter a phone number."; return View(model); }

            var e164 = PhoneHelper.NormaliseToE164(model.PhoneNumber);
            if (string.IsNullOrEmpty(e164))
            { model.Message = "Invalid phone number format."; return View(model); }

            try
            {
                var otp = OtpHelper.GenerateOTP();
                HttpContext.Session.SetString("OTP",        otp);
                HttpContext.Session.SetString("OTPExpiry",  DateTime.Now.AddMinutes(5).ToString("o"));
                HttpContext.Session.SetString("OTPPhone",   e164);
                HttpContext.Session.SetInt32 ("OTPAttempts", 0);

                _wa.SendOTP(e164, otp);

                TempData["Masked"]  = PhoneHelper.MaskPhone(e164);
                TempData["Success"] = $"OTP sent to {PhoneHelper.MaskPhone(e164)}";
                return RedirectToAction("Verify");
            }
            catch (Exception ex)
            { model.Message = $"Failed to send OTP: {ex.Message}"; return View(model); }
        }

        [HttpGet]
        public IActionResult Verify() => View(new OtpViewModel
        {
            FormattedPhone = TempData["Masked"]?.ToString(),
            Message        = TempData["Success"]?.ToString(),
            IsSuccess      = TempData["Success"] != null
        });

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Verify(OtpViewModel model)
        {
            var storedOtp  = HttpContext.Session.GetString("OTP");
            var storedPhone= HttpContext.Session.GetString("OTPPhone");
            var expiryStr  = HttpContext.Session.GetString("OTPExpiry");
            var attempts   = HttpContext.Session.GetInt32("OTPAttempts") ?? 0;

            model.FormattedPhone = PhoneHelper.MaskPhone(storedPhone);

            if (attempts >= 3)
            { HttpContext.Session.Remove("OTP"); model.Message = "Too many attempts. Request a new OTP."; return View(model); }

            if (expiryStr == null || DateTime.Parse(expiryStr) < DateTime.Now)
            { model.Message = "OTP expired. Please request a new one."; return View(model); }

            if (model.EnteredOtp?.Trim() == storedOtp)
            {
                HttpContext.Session.Clear();
                model.IsSuccess   = true;
                model.PhoneNumber = storedPhone;
                model.Message     = "Phone verified via WhatsApp!";
                return View("Success", model);
            }

            HttpContext.Session.SetInt32("OTPAttempts", attempts + 1);
            model.Message = $"Invalid OTP. {2 - attempts} attempt(s) remaining.";
            return View(model);
        }

        [HttpPost]
        public IActionResult Resend()
        {
            var phone = HttpContext.Session.GetString("OTPPhone");
            if (string.IsNullOrEmpty(phone)) return RedirectToAction("Send");
            try
            {
                var otp = OtpHelper.GenerateOTP();
                HttpContext.Session.SetString("OTP",        otp);
                HttpContext.Session.SetString("OTPExpiry",  DateTime.Now.AddMinutes(5).ToString("o"));
                HttpContext.Session.SetInt32 ("OTPAttempts", 0);
                _wa.SendOTP(phone, otp);
                TempData["Success"] = $"New OTP sent to {PhoneHelper.MaskPhone(phone)}";
                TempData["Masked"]  = PhoneHelper.MaskPhone(phone);
            }
            catch (Exception ex) { TempData["Error"] = $"Resend failed: {ex.Message}"; }
            return RedirectToAction("Verify");
        }
    }
}
