namespace Acuative.InsideEdge.Domain.Identity;

public enum PasswordState
{
    Ok = 0,

    ExpiringSoon = 1,

    ChangeRequired = 2,

    Expired = 3,

    ResetRequired = 4
}
