using System.Net;
using System.Net.Mail;

namespace KeyFinder.Web.Services;

public class EmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_config["Smtp:Username"]) &&
        !string.IsNullOrWhiteSpace(_config["Smtp:Password"]);

    /// <summary>Trimite un email de bun venit după crearea contului.</summary>
    public async Task<bool> SendWelcomeEmailAsync(string toEmail, string displayName)
    {
        if (!IsConfigured)
        {
            _logger.LogWarning("[Email] SMTP neconfigurat — email omis pentru {Email}", toEmail);
            return false;
        }

        try
        {
            var host     = _config["Smtp:Host"]      ?? "smtp.gmail.com";
            var port     = int.Parse(_config["Smtp:Port"] ?? "587");
            var username = _config["Smtp:Username"]!;
            var password = _config["Smtp:Password"]!;
            var from     = _config["Smtp:FromEmail"] ?? "noreply@keyfinder.ro";
            var fromName = _config["Smtp:FromName"]  ?? "KeyFinder";

            using var client = new SmtpClient(host, port)
            {
                EnableSsl             = true,
                Credentials           = new NetworkCredential(username, password),
                DeliveryMethod        = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
            };

            var body = $"""
                <!DOCTYPE html>
                <html>
                <head><meta charset="utf-8"/></head>
                <body style="background:#0F0F1A;color:#E2E8F0;font-family:Inter,Arial,sans-serif;margin:0;padding:40px 20px;">
                  <div style="max-width:500px;margin:0 auto;background:#1E1E35;border:1px solid #2D2D4E;border-radius:20px;padding:40px;">

                    <div style="text-align:center;margin-bottom:32px;">
                      <div style="font-size:2.2rem;font-weight:900;letter-spacing:-1px;">
                        <span style="color:#A78BFA">Key</span><span style="color:#10B981">Finder</span>
                      </div>
                      <p style="color:#64748B;margin:6px 0 0;font-size:13px;text-transform:uppercase;letter-spacing:1px;">Comparator de prețuri jocuri</p>
                    </div>

                    <div style="text-align:center;margin-bottom:28px;">
                      <div style="width:72px;height:72px;background:rgba(16,185,129,.12);border:2px solid rgba(16,185,129,.4);border-radius:50%;display:inline-flex;align-items:center;justify-content:center;font-size:2rem;">🎮</div>
                    </div>

                    <h2 style="color:#E2E8F0;font-size:1.4rem;text-align:center;margin:0 0 16px;">Bun venit, {displayName}!</h2>

                    <p style="color:#94A3B8;font-size:15px;line-height:1.7;margin:0 0 20px;">
                      Contul tău pe <strong style="color:#A78BFA">KeyFinder</strong> a fost creat cu succes.
                      Acum poți compara prețurile jocurilor tale favorite din toate magazinele, în timp real.
                    </p>

                    <div style="background:#12121E;border-radius:14px;padding:20px 24px;margin:24px 0;">
                      <p style="color:#64748B;font-size:13px;text-transform:uppercase;letter-spacing:.8px;font-weight:600;margin:0 0 14px;">Ce poți face pe KeyFinder:</p>
                      <div style="display:flex;flex-direction:column;gap:10px;">
                        <div style="display:flex;align-items:center;gap:10px;color:#CBD5E1;font-size:14px;">
                          <span style="color:#10B981;font-size:16px;">✓</span> Compară prețuri din Steam, GOG, CDKeys, Kinguin și altele
                        </div>
                        <div style="display:flex;align-items:center;gap:10px;color:#CBD5E1;font-size:14px;">
                          <span style="color:#10B981;font-size:16px;">✓</span> Adaugă jocuri la lista de dorințe
                        </div>
                        <div style="display:flex;align-items:center;gap:10px;color:#CBD5E1;font-size:14px;">
                          <span style="color:#10B981;font-size:16px;">✓</span> Descoperă cele mai bune oferte prin indicele GVI
                        </div>
                      </div>
                    </div>

                    <div style="text-align:center;margin-top:28px;">
                      <a href="https://keyfinder.ro" style="display:inline-block;background:linear-gradient(135deg,#10B981,#059669);color:#fff;text-decoration:none;border-radius:10px;padding:14px 32px;font-size:15px;font-weight:700;letter-spacing:.3px;">
                        Explorează jocuri →
                      </a>
                    </div>

                    <p style="color:#374151;font-size:12px;text-align:center;margin:28px 0 0;border-top:1px solid #1F2937;padding-top:20px;">
                      Ai primit acest email deoarece ți-ai creat un cont pe KeyFinder.<br/>
                      Dacă nu ai făcut asta, ignoră acest mesaj.
                    </p>
                  </div>
                </body>
                </html>
                """;

            var msg = new MailMessage
            {
                From       = new MailAddress(from, fromName),
                Subject    = $"Bun venit pe KeyFinder, {displayName}! 🎮",
                Body       = body,
                IsBodyHtml = true,
            };
            msg.To.Add(new MailAddress(toEmail, displayName));

            await client.SendMailAsync(msg);
            _logger.LogInformation("[Email] Email de bun venit trimis la {Email}", toEmail);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Email] Eroare la trimitere email pentru {Email}", toEmail);
            return false;
        }
    }
}
