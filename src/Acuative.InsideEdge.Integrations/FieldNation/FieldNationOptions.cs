namespace Acuative.InsideEdge.Integrations.FieldNation;

public sealed class FieldNationOptions
{
    public const string SectionName = "Integrations:FieldNation";

    public bool Enabled { get; set; }
    public string AuthBaseUrl { get; set; } = string.Empty;
    public string ApiBaseUrl { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty; // keep in user-secrets / vault
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;     // keep in user-secrets / vault
    public string GrantType { get; set; } = "password";
}
