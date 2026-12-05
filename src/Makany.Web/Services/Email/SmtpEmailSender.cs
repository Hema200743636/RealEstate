using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Localization;
using Makany.Web.Resources;

namespace Makany.Web.Services.Email;

/// <summary>
/// Sends transactional mail through SMTP. Everything comes from configuration
/// (Smtp:Host, Smtp:Port, Smtp:User, Smtp:Password, Smtp:From, Smtp:EnableSsl), so no
/// credentials live in the repository. <see cref="IsConfigured"/> is false until a host
/// and a sender address are supplied, and the password reset flow falls back to the
/// on-screen link in that case.
/// </summary>
public interface IEmailSender
{
    bool IsConfigured { get; }

    Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);
}

public class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_configuration["Smtp:Host"]) &&
        !string.IsNullOrWhiteSpace(_configuration["Smtp:From"]);

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            throw new InvalidOperationException("SMTP is not configured (set Smtp:Host and Smtp:From).");

        var host = _configuration["Smtp:Host"]!;
        var port = _configuration.GetValue("Smtp:Port", 587);
        var user = _configuration["Smtp:User"];
        var password = _configuration["Smtp:Password"];
        var from = _configuration["Smtp:From"]!;
        var enableSsl = _configuration.GetValue("Smtp:EnableSsl", true);

        using var message = new MailMessage(from, to)
        {
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };

        using var client = new SmtpClient(host, port) { EnableSsl = enableSsl, DeliveryMethod = SmtpDeliveryMethod.Network };
        if (!string.IsNullOrWhiteSpace(user))
            client.Credentials = new NetworkCredential(user, password);

        await client.SendMailAsync(message, cancellationToken);
        _logger.LogInformation("Sent '{Subject}' to {Recipient} through {Host}.", subject, to, host);
    }
}
