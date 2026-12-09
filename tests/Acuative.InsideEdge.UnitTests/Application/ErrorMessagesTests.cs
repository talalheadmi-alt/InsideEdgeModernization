using System.Collections;
using System.Globalization;
using System.Reflection;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

public sealed class ErrorMessagesTests
{
    [Fact]
    public void Every_resource_key_has_a_typed_property_with_text_and_the_other_way_round()
    {
        var resources = ErrorMessages.ResourceManager.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: true);
        Assert.NotNull(resources);
        var keys = resources.Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => e.Value as string, StringComparer.Ordinal);
        var properties = typeof(ErrorMessages)
            .GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(p => p.PropertyType == typeof(string))
            .ToDictionary(p => p.Name, p => (string?)p.GetValue(null), StringComparer.Ordinal);

        Assert.Equal(keys.Keys.Order(StringComparer.Ordinal), properties.Keys.Order(StringComparer.Ordinal));
        Assert.All(keys, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Value), $"{entry.Key} has no text."));
        Assert.All(properties, property => Assert.Equal(keys[property.Key], property.Value));
    }

    [Fact]
    public void Generic_errors_keep_their_codes_types_and_texts()
    {
        AssertError(GenericErrors.NotFound, "record.not_found", ErrorType.NotFound, "The record was not found.");
        AssertError(GenericErrors.KeyRequired, "record.key_required", ErrorType.Validation, "All key fields are required.");
        AssertError(GenericErrors.Duplicate, "record.duplicate", ErrorType.Conflict, "A record with the same key already exists.");
        AssertError(
            GenericErrors.ConcurrencyConflict, "record.concurrency_conflict", ErrorType.Conflict,
            "The record was changed by another user. Reload it and try again.");
        AssertError(
            GenericErrors.RowVersionRequired, "record.row_version_required", ErrorType.Validation,
            "The record version (rowVersion or If-Match) is required.");
        AssertError(
            GenericErrors.InvalidReference, "record.invalid_reference", ErrorType.Validation,
            "A value refers to a record that does not exist, or the record is still in use.");
    }

    [Fact]
    public void Validation_summary_and_country_message_keep_their_texts()
    {
        Assert.Equal("One or more fields are invalid.", ErrorMessages.ValidationFailed);
        Assert.Equal("The country does not exist.", ErrorMessages.CountryNotFound);
    }

    private static void AssertError(Error error, string code, ErrorType type, string message)
    {
        Assert.Equal(code, error.Code);
        Assert.Equal(type, error.Type);
        Assert.Equal(message, error.Message);
        Assert.Null(error.ValidationErrors);
    }
}
