using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;
using Acuative.InsideEdge.Application.Setup.Catalog;

namespace Acuative.InsideEdge.Application.Setup.Metadata;

/// <summary>Turns legacy property names into labels: "vndrPoAcctngCd" -> "Vendor PO Accounting Code".</summary>
public static partial class SetupLabels
{
    /// <summary>The setup table of each Create/Update request type, for <see cref="ForRequestMember"/>.</summary>
    private static readonly Lazy<IReadOnlyDictionary<Type, SetupTableDefinition>> TablesByRequestType = new(() =>
        SetupCatalog.Tables
            .SelectMany(table => new[] { (Type: table.CreateRequestType, Table: table), (Type: table.UpdateRequestType, Table: table) })
            .ToDictionary(entry => entry.Type, entry => entry.Table));

    /// <summary>Abbreviations used in the legacy column names and their expansion.</summary>
    public static IReadOnlyDictionary<string, string> Abbreviations { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Cd"] = "Code",
        ["Desc"] = "Description",
        ["Dt"] = "Date",
        ["Id"] = "ID",
        ["Num"] = "Number",
        ["Emp"] = "Employee",
        ["Prod"] = "Product",
        ["Inv"] = "Inventory",
        ["Whse"] = "Warehouse",
        ["Vndr"] = "Vendor",
        ["Acct"] = "Account",
        ["Acctng"] = "Accounting",
        ["Po"] = "PO",
        ["Bus"] = "Business",
        ["Freq"] = "Frequency",
        ["Apptmt"] = "Appointment",
        ["Mo"] = "Month",
        ["Yr"] = "Year",
        ["Rpt"] = "Report",
        ["Comp"] = "Compensation",
        ["Amt"] = "Amount",
        ["Adj"] = "Adjustment",
        ["Reg"] = "Registration",
        ["Pic"] = "PIC",
        ["Pct"] = "Percent",
        ["Addr"] = "Address",
        ["Msg"] = "Message",
        ["Ext"] = "Extension",
        ["Zip"] = "ZIP",
        ["Gl"] = "GL",
        ["Dept"] = "Department",
        ["Tkt"] = "Ticket",
        ["Rma"] = "RMA",
        ["Maint"] = "Maintenance",
        ["Impl"] = "Implementation",
        ["Coord"] = "Coordination",
        ["Def"] = "Default",
        ["Mfg"] = "Manufacturer",
        ["Hrs"] = "Hours",
        ["Tac"] = "TAC",
        ["Mac"] = "MAC",
        ["Ci"] = "CI",
        ["Uid"] = "User ID",
        ["Cc"] = "CC",
        ["Bcc"] = "BCC",
        ["Xml"] = "XML",
        ["Gt"] = "Greater Than",
        ["Le"] = "Less or Equal",
        ["Lat"] = "Latitude",
        ["Long"] = "Longitude",
        ["Us"] = "US",
        ["Attn"] = "Attention",
        ["Remit"] = "Remittance",
        ["Equip"] = "Equipment",
        ["Cover"] = "Coverage",
        ["Dev"] = "Developer",
        ["Mime"] = "MIME",
        ["Ind"] = "Indicator"
    };

    /// <summary>
    /// The label the setup form shows for a field: the override in <see cref="SetupFieldOverrides"/> when there is one,
    /// otherwise the humanized name (Y/N flags and booleans drop the trailing "Ind").
    /// </summary>
    public static string For(string route, string propertyName, Type propertyType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        ArgumentNullException.ThrowIfNull(propertyType);

        var clr = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
        var isFlag = clr == typeof(string) && SetupFieldOverrides.IsFlag(route, propertyName);
        return SetupFieldOverrides.LabelFor(route, propertyName) ?? Humanize(propertyName, isFlag || clr == typeof(bool));
    }

    /// <summary>
    /// The label of a property of a setup request (the Create/Update request of a <see cref="SetupCatalog"/> table), used as
    /// {PropertyName} in validation messages. Null for other types and members, so FluentValidation uses its own name.
    /// </summary>
    public static string? ForRequestMember(Type type, MemberInfo? member, LambdaExpression? expression)
    {
        ArgumentNullException.ThrowIfNull(type);

        return member is PropertyInfo property && TablesByRequestType.Value.TryGetValue(type, out var table)
            ? For(table.Route, property.Name, property.PropertyType)
            : null;
    }

    /// <summary>The label for a property name. Flags drop the trailing "Ind" and read "Req" as "Required".</summary>
    public static string Humanize(string propertyName, bool isFlag = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);

        var tokens = Tokenize(propertyName);
        if (isFlag && tokens.Count > 1 && tokens[^1].Equals("Ind", StringComparison.OrdinalIgnoreCase))
        {
            tokens.RemoveAt(tokens.Count - 1);
        }

        var words = new List<string>(tokens.Count);
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            var next = i + 1 < tokens.Count ? tokens[i + 1] : null;

            if (token.Equals("St", StringComparison.OrdinalIgnoreCase) && next == "360")
            {
                words.Add("ST360");
                i++;
                continue;
            }

            if (token.Equals("W", StringComparison.OrdinalIgnoreCase) && next == "2")
            {
                words.Add("W-2");
                i++;
                continue;
            }

            if (token.Equals("Req", StringComparison.OrdinalIgnoreCase))
            {
                words.Add(isFlag ? "Required" : "Requirement");
                continue;
            }

            words.Add(Abbreviations.TryGetValue(token, out var expanded) ? expanded : Capitalize(token));
        }

        return string.Join(' ', words);
    }

    private static List<string> Tokenize(string name) =>
        TokenBoundary().Split(name).Where(t => t.Length > 0).ToList();

    private static string Capitalize(string token) =>
        token.Length == 0 ? token : char.ToUpperInvariant(token[0]) + token[1..];

    // Splits camelCase/PascalCase words, and letters from digits ("carrierAddr1" -> carrier, Addr, 1).
    [GeneratedRegex("(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])|(?<=[A-Za-z])(?=[0-9])|(?<=[0-9])(?=[A-Za-z])")]
    private static partial Regex TokenBoundary();
}
