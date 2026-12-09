using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Catalog;
using FluentValidation;
using FluentValidation.Internal;
using FluentValidation.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>
/// The generated validators must apply exactly the rules of the attributes on the setup requests, which also drive the
/// </summary>
public sealed class SetupValidatorParityTests
{
    private const string YesNoPattern = "^[YN]$";

    [Fact]
    public void Every_setup_request_has_exactly_one_validator()
    {
        using var provider = new ServiceCollection().AddApplication().BuildServiceProvider();
        using var scope = provider.CreateScope();

        var requestTypes = RequestTypes().ToList();
        var problems = requestTypes
            .Select(type => (Type: type, Count: scope.ServiceProvider.GetServices(typeof(IValidator<>).MakeGenericType(type)).Count()))
            .Where(entry => entry.Count != 1)
            .Select(entry => $"{entry.Type.Name}: {entry.Count} validators.")
            .ToList();

        Assert.Equal(138, requestTypes.Distinct().Count());
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void Every_validator_applies_exactly_the_rules_of_the_request_attributes()
    {
        using var provider = new ServiceCollection().AddApplication().BuildServiceProvider();
        using var scope = provider.CreateScope();

        var problems = new List<string>();
        foreach (var requestType in RequestTypes())
        {
            var validator = (IValidator)scope.ServiceProvider.GetRequiredService(typeof(IValidator<>).MakeGenericType(requestType));
            var descriptor = validator.CreateDescriptor();
            var properties = requestType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var property in properties)
            {
                var expected = FromAttributes(property).Order(StringComparer.Ordinal).ToList();
                var actual = descriptor.GetValidatorsForMember(property.Name)
                    .Select(rule => FromValidator(rule.Validator, rule.Options))
                    .Order(StringComparer.Ordinal)
                    .ToList();

                if (!expected.SequenceEqual(actual, StringComparer.Ordinal))
                {
                    problems.Add($"{requestType.Name}.{property.Name}: attributes [{string.Join(", ", expected)}], validator [{string.Join(", ", actual)}].");
                }
            }

            var propertyNames = properties.Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
            problems.AddRange(descriptor.GetMembersWithValidators()
                .Where(member => !propertyNames.Contains(member.Key))
                .Select(member => $"{requestType.Name}: the validator has rules for '{member.Key}', which is not a property of the request."));
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static IEnumerable<Type> RequestTypes() =>
        SetupCatalog.Tables.SelectMany(table => new[] { table.CreateRequestType, table.UpdateRequestType });

    private static IEnumerable<string> FromAttributes(PropertyInfo property) =>
        property.GetCustomAttributes<ValidationAttribute>(inherit: true).Select(attribute => attribute switch
        {
            RequiredAttribute { AllowEmptyStrings: false } => property.PropertyType == typeof(string) ? "NotEmpty" : "NotNull",
            StringLengthAttribute { MinimumLength: 0 } length => $"MaximumLength:{length.MaximumLength}",
            DecimalPrecisionAttribute precision => $"DecimalPrecision:{precision.Precision},{precision.Scale}",
            RegularExpressionAttribute { Pattern: YesNoPattern } => "YesNoFlag",
            RegularExpressionAttribute pattern => $"Matches:{pattern.Pattern}",
            _ => $"unsupported attribute {attribute.GetType().Name}",
        });

    private static string FromValidator(IPropertyValidator validator, IRuleComponent component)
    {
        if (component.HasCondition || component.HasAsyncCondition)
        {
            return $"conditional {validator.Name}";
        }

        var type = validator.GetType();
        var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
        return validator switch
        {
            INotEmptyValidator => "NotEmpty",
            INotNullValidator => "NotNull",
            IMaximumLengthValidator length => $"MaximumLength:{length.Max}",
            IRegularExpressionValidator regex => $"Matches:{regex.Expression}",
            _ when definition == typeof(DecimalPrecisionValidator<>) => $"DecimalPrecision:{Read(validator, "Precision")},{Read(validator, "Scale")}",
            _ when definition == typeof(YesNoFlagValidator<>) => "YesNoFlag",
            _ => $"unsupported validator {validator.Name}",
        };
    }

    private static int Read(IPropertyValidator validator, string property) =>
        (int)validator.GetType().GetProperty(property)!.GetValue(validator)!;
}
