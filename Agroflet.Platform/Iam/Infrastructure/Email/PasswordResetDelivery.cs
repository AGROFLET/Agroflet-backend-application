using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;
using Agroflet.Platform.Iam.Application.Internal.OutboundServices;

namespace Agroflet.Platform.Iam.Infrastructure.Email;

public class PasswordResetDelivery(IConfiguration config, IHostEnvironment environment) : IPasswordResetDelivery
{
    private static readonly HttpClient EmailHttp = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    public async Task<string?> Deliver(string email, string token, CancellationToken ct)
    {
        if (environment.IsDevelopment() && config.GetValue<bool>("PasswordReset:ReturnTokenInDevelopment"))
            return token;

        var frontendUrl = config["PasswordReset:FrontendUrl"];
        if (!Uri.TryCreate(frontendUrl, UriKind.Absolute, out var resetUri) ||
            (resetUri.Scheme != Uri.UriSchemeHttps && !(environment.IsDevelopment() && resetUri.Scheme == Uri.UriSchemeHttp)))
            throw new InvalidOperationException("Password reset frontend URL is not configured.");

        var url = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(frontendUrl!, "token", token);
        var subject = "AgroFlet: recuperar contraseña / reset password";
        var body = $"Para restablecer tu contraseña / To reset your password:\n{url}\nSi no lo solicitaste, ignora este correo / If you did not request this, ignore this message.";
        var apiKey = config["Brevo:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var sender = config["Brevo:SenderEmail"];
            if (string.IsNullOrWhiteSpace(sender)) throw new InvalidOperationException("Brevo sender is not configured.");
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
        using var client = new SmtpClient(config["Smtp:Host"], config.GetValue<int>("Smtp:Port", 587)) { EnableSsl = true, Credentials = new NetworkCredential(config["Smtp:User"], config["Smtp:Password"]) };
        using var message = new MailMessage(config["Smtp:From"]!, email, "AgroFlet: recuperar contraseña", config["PasswordReset:FrontendUrl"] + "?token=" + Uri.EscapeDataString(token));
        await client.SendMailAsync(message, ct); return null;
    }
}
