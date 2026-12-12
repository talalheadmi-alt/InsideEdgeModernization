using System.Globalization;
using System.Xml.Linq;
using Acuative.InsideEdge.Application.Utilities.Contracts;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Utilities;

/// <summary>
/// The usp_i_u_site_siteclient input: ArrayOfSite/Site with one element per legacy Site property the procedure reads,
/// as the legacy XmlSerializer wrote it (null values left out, booleans true/false, dates ISO 8601).
/// </summary>
internal static class SiteUtilityXml
{
    public static string Write(IEnumerable<SiteUtilityRowDto> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var root = new XElement("ArrayOfSite");
        foreach (var row in rows)
        {
            var site = new XElement("Site");
            void Add(string name, object? value)
            {
                var text = value switch
                {
                    null => null,
                    bool flag => flag ? "true" : "false",
                    DateTime date => date.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture),
                    IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
                    _ => value.ToString(),
                };
                if (text is not null)
                {
                    site.Add(new XElement(name, text));
                }
            }

            Add("site_id", row.SiteId);
            Add("site_name", row.SiteName);
            Add("site_addr_1", row.Address1);
            Add("site_addr_2", row.Address2);
            Add("site_city", row.City);
            Add("site_state", row.State);
            Add("site_zip", row.Zip);
            Add("site_phone_num", row.Phone);
            Add("site_phone_ext", row.PhoneExtension);
            Add("site_country", row.Country);
            Add("store_num", row.StoreNumber);
            Add("zone", row.Zone);
            Add("status_cd", row.StatusCode);
            Add("status_type_ind", row.StatusTypeIndicator);
            Add("active_ind", row.ActiveIndicator);
            Add("dispatch_zone", row.DispatchZone);
            Add("site_type_cd", row.SiteTypeCode);
            Add("site_business_id", row.SiteBusinessId);
            Add("site_locked_ind", row.SiteLockedIndicator);
            Add("nickname", row.Nickname);
            Add("cust_site_cd", row.CustomerSiteCode);
            Add("notes", row.Notes);
            Add("latitude", row.Latitude);
            Add("longitude", row.Longitude);
            Add("geocode_source", row.GeocodeSource);
            Add("geocode_comments", row.GeocodeComments);
            Add("ca_condition", row.CaCondition);
            Add("condition_update_dt", row.ConditionUpdateDate);
            Add("client_uid", row.ClientUserId);
            Add("ca_location_cd", row.CaLocationCode);
            Add("incident_emails", row.IncidentEmails);
            Add("chw_sync", row.ChwSync);
            Add("site_local_dt", row.SiteLocalDate);
            Add("use_incident_emails_for_noi", row.UseIncidentEmailsForNoi);
            Add("noi_enabled", row.NoiEnabled);
            Add("siteUpdated", row.SiteUpdated);
            Add("siteClientUpdated", row.SiteClientUpdated);
            Add("newSiteClient", row.NewSiteClient);
            root.Add(site);
        }

        return root.ToString(SaveOptions.DisableFormatting);
    }
}
