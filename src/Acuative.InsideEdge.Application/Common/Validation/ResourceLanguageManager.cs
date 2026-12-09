using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
using FluentValidation.Resources;

namespace Acuative.InsideEdge.Application.Common.Validation;

/// <summary>
/// FluentValidation messages from ErrorMessages.resx, where the key is the validator name (for example
/// "NotEmptyValidator"). Keys that are not in the resx keep FluentValidation's own translations.
/// </summary>
public sealed class ResourceLanguageManager : LanguageManager
{
    public override string GetString(string key, CultureInfo? culture = null)
    {
        if (!string.IsNullOrEmpty(key)
            && ErrorMessages.ResourceManager.GetString(key, culture ?? Culture ?? CultureInfo.CurrentUICulture) is { Length: > 0 } message)
        {
            return message;
        }

        return base.GetString(key, culture);
    }
}
