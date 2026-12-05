using System.Net.Http.Json;
using System.Text.Encodings.Web;
using Domain.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

public class BrevoEmailService : IEmailService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<BrevoEmailService> _logger;

    public BrevoEmailService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<BrevoEmailService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public Task SendEmailVerificationAsync(string toEmail, string toName, string verificationUrl, CancellationToken cancellationToken = default)
    {
        var safeName = HtmlEncoder.Default.Encode(string.IsNullOrWhiteSpace(toName) ? "olá" : toName);
        var safeUrl = HtmlEncoder.Default.Encode(verificationUrl);

        var html = BuildEmailTemplate(
            title: "Confirme seu e-mail no Preciffica",
            greeting: $"Olá, {safeName}!",
            body: "Ficamos felizes em ter você por aqui. Clique no botão abaixo para confirmar seu endereço de e-mail e manter sua conta protegida.",
            buttonText: "Confirmar meu e-mail",
            actionUrl: safeUrl,
            footerNote: "Este link é válido por 24 horas. Se você não criou uma conta no Preciffica, pode ignorar este e-mail."
        );

        return SendViaBrevoAsync(toEmail, toName, "Confirme seu e-mail — Preciffica", html, verificationUrl, cancellationToken);
    }

    public Task SendPasswordResetAsync(string toEmail, string toName, string resetUrl, CancellationToken cancellationToken = default)
    {
        var safeName = HtmlEncoder.Default.Encode(string.IsNullOrWhiteSpace(toName) ? "olá" : toName);
        var safeUrl = HtmlEncoder.Default.Encode(resetUrl);

        var html = BuildEmailTemplate(
            title: "Redefinição de senha",
            greeting: $"Olá, {safeName}!",
            body: "Recebemos uma solicitação para redefinir a senha da sua conta no Preciffica. Clique no botão abaixo para escolher uma nova senha.",
            buttonText: "Redefinir minha senha",
            actionUrl: safeUrl,
            footerNote: "Este link expira em 60 minutos e só pode ser usado uma vez. Se você não solicitou a troca de senha, ignore este e-mail."
        );

        return SendViaBrevoAsync(toEmail, toName, "Redefinir senha — Preciffica", html, resetUrl, cancellationToken);
    }

    private async Task SendViaBrevoAsync(
        string toEmail,
        string toName,
        string subject,
        string htmlContent,
        string fallbackLink,
        CancellationToken cancellationToken)
    {
        var apiKey = GetSetting("BREVO_API_KEY");
        var fromEmail = GetSetting("EMAIL_FROM");
        var fromName = GetSetting("EMAIL_FROM_NAME") ?? "Preciffica";

        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(fromEmail))
        {
            _logger.LogWarning(
                "BREVO_API_KEY ou EMAIL_FROM não configurado. E-mail '{Subject}' para {Email} não foi enviado. Link gerado: {Link}",
                subject, toEmail, fallbackLink);
            return;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
        request.Headers.Add("api-key", apiKey);
        request.Content = JsonContent.Create(new
        {
            sender = new { name = fromName, email = fromEmail },
            to = new[] { new { email = toEmail, name = string.IsNullOrWhiteSpace(toName) ? toEmail : toName } },
            subject,
            htmlContent
        });

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "Falha ao enviar e-mail via Brevo ({StatusCode}) para {Email}: {Body}",
                    (int)response.StatusCode, toEmail, errorBody);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao enviar e-mail via Brevo para {Email}.", toEmail);
        }
    }

    private string? GetSetting(string key)
    {
        var val = _configuration[key];
        if (!string.IsNullOrWhiteSpace(val)) return val.Trim();
        val = Environment.GetEnvironmentVariable(key);
        return string.IsNullOrWhiteSpace(val) ? null : val.Trim();
    }

    private static string BuildEmailTemplate(
        string title,
        string greeting,
        string body,
        string buttonText,
        string actionUrl,
        string footerNote)
    {
        return $@"<!DOCTYPE html>
<html lang=""pt-BR"">
<head>
  <meta charset=""UTF-8"" />
  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
  <title>{title}</title>
</head>
<body style=""margin:0;padding:0;background-color:#f8fafc;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;color:#0f172a;"">
  <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""padding:32px 16px;"">
    <tr>
      <td align=""center"">
        <table role=""presentation"" width=""100%"" style=""max-width:520px;background:#ffffff;border-radius:16px;border:1px solid #e2e8f0;overflow:hidden;"">
          <tr>
            <td style=""background:#059669;padding:24px 28px;text-align:center;"">
              <h1 style=""margin:0;color:#ffffff;font-size:22px;font-weight:700;letter-spacing:-0.3px;"">Preciffica</h1>
            </td>
          </tr>
          <tr>
            <td style=""padding:28px;"">
              <h2 style=""margin:0 0 12px;font-size:19px;color:#0f172a;"">{greeting}</h2>
              <p style=""margin:0 0 24px;font-size:15px;line-height:1.6;color:#334155;"">{body}</p>
              <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"">
                <tr>
                  <td align=""center"" style=""padding:4px 0 24px;"">
                    <a href=""{actionUrl}"" style=""display:inline-block;background:#059669;color:#ffffff;text-decoration:none;font-weight:600;font-size:15px;padding:13px 28px;border-radius:10px;"">
                      {buttonText}
                    </a>
                  </td>
                </tr>
              </table>
              <p style=""margin:0 0 8px;font-size:12px;color:#64748b;"">Se o botão não funcionar, copie e cole este link no navegador:</p>
              <p style=""margin:0 0 20px;font-size:12px;word-break:break-all;color:#059669;"">{actionUrl}</p>
              <hr style=""border:none;border-top:1px solid #e2e8f0;margin:20px 0;"" />
              <p style=""margin:0;font-size:12px;line-height:1.5;color:#94a3b8;"">{footerNote}</p>
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>";
    }
}
