namespace Acuative.InsideEdge.Application.Interfaces.Notifications;

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}
