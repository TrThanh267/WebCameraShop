using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace AssigmentC4_TrinhHuuThanh.Services
{
    public interface IEmailService
    {
        Task SendOtpAsync(string toEmail, string otp, string purpose);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendOtpAsync(string toEmail, string otp, string purpose)
        {
            var purposeText = purpose == "doi-mat-khau"
                ? "đổi mật khẩu"
                : "cập nhật thông tin cá nhân";

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("CameraShop", _config["Email:From"]));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = $"[CameraShop] Mã OTP {purposeText}";

            message.Body = new TextPart("html")
            {
                Text = $@"
                <!DOCTYPE html>
                <html>
                <head><meta charset='utf-8'></head>
                <body style='font-family:DM Sans,sans-serif;background:#06080f;color:#f0f4ff;margin:0;padding:0;'>
                  <div style='max-width:480px;margin:40px auto;background:rgba(14,20,38,0.95);border:1px solid rgba(255,255,255,0.07);border-radius:18px;padding:2.5rem;'>
                    <div style='text-align:center;margin-bottom:1.5rem;'>
                      <span style='font-size:2rem;'>📷</span>
                      <h2 style='font-family:sans-serif;letter-spacing:2px;color:#4f8ef7;margin:.5rem 0 0;'>CAMERA SHOP</h2>
                    </div>
                    <p style='color:#9ab0d0;font-size:.95rem;margin-bottom:1.5rem;'>
                      Bạn vừa yêu cầu <strong style='color:#f0f4ff;'>{purposeText}</strong>.<br/>
                      Vui lòng dùng mã OTP bên dưới để xác nhận:
                    </p>
                    <div style='text-align:center;margin:1.5rem 0;'>
                      <span style='display:inline-block;font-size:2.8rem;font-weight:900;letter-spacing:12px;
                                   color:#fff;background:linear-gradient(135deg,#4f8ef7,#764ba2);
                                   padding:.8rem 2rem;border-radius:14px;'>
                        {otp}
                      </span>
                    </div>
                    <p style='color:#7a8aaa;font-size:.82rem;text-align:center;'>
                      Mã có hiệu lực trong <strong style='color:#fbbf24;'>5 phút</strong>.<br/>
                      Nếu không phải bạn yêu cầu, hãy bỏ qua email này.
                    </p>
                    <hr style='border-color:rgba(255,255,255,0.07);margin:1.5rem 0;'/>
                    <p style='color:#7a8aaa;font-size:.75rem;text-align:center;margin:0;'>
                      © 2024 CameraShop · Không trả lời email này
                    </p>
                  </div>
                </body>
                </html>"
            };

            using var client = new SmtpClient();
            await client.ConnectAsync(
                _config["Email:SmtpHost"],
                int.Parse(_config["Email:SmtpPort"]!),
                SecureSocketOptions.StartTls
            );
            await client.AuthenticateAsync(_config["Email:Username"], _config["Email:Password"]);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}
