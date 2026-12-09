using Acuative.InsideEdge.Application.Setup.Metadata;

namespace Acuative.InsideEdge.UnitTests.Application;

public sealed class SetupLabelsTests
{
    [Theory]
    [InlineData("VndrPoAcctngCd", false, "Vendor PO Accounting Code")]
    [InlineData("vndrPoAcctngCd", false, "Vendor PO Accounting Code")]
    [InlineData("PicCdDesc", false, "PIC Code Description")]
    [InlineData("ActiveInd", true, "Active")]
    [InlineData("St360ValidInd", true, "ST360 Valid")]
    [InlineData("W2Year", false, "W-2 Year")]
    [InlineData("CarrierAddr1", false, "Carrier Address 1")]
    [InlineData("RemitAddress1", false, "Remittance Address 1")]
    [InlineData("UsTerritoryInd", true, "US Territory")]
    [InlineData("StateReqInd", true, "State Required")]
    [InlineData("ShippingReqId", false, "Shipping Requirement ID")]
    [InlineData("StatusTypeInd", false, "Status Type Indicator")]
    [InlineData("ZoneGtLatLongLineNum", false, "Zone Greater Than Latitude Longitude Line Number")]
    [InlineData("DefOrderLaborTypeCd", false, "Default Order Labor Type Code")]
    [InlineData("PeriodMo", false, "Period Month")]
    [InlineData("ClientUid", false, "Client User ID")]
    public void Expands_legacy_abbreviations(string property, bool isFlag, string expected) =>
        Assert.Equal(expected, SetupLabels.Humanize(property, isFlag));
}
