namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public record B2BResult(int ResultCode, string? Message)
{
    public bool IsSuccess => ResultCode >= 0;
}
