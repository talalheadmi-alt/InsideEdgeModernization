using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("client", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.ClientId);

        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.ClientName).HasColumnName("client_name").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false).IsRequired();
        builder.Property(e => e.ClientAddress1).HasColumnName("client_addr_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.ClientAddress2).HasColumnName("client_addr_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.ClientCity).HasColumnName("client_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ClientState).HasColumnName("client_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ClientZip).HasColumnName("client_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ClientCountry).HasColumnName("client_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.ClientPhoneNumber).HasColumnName("client_phone_num").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.ClientPhoneExtension).HasColumnName("client_phone_ext").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.InitialDate).HasColumnName("initial_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.AccountTypeCode).HasColumnName("acct_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ClientWebAddress).HasColumnName("client_web_addr").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.GeographicScope).HasColumnName("geographic_scope").HasColumnType("char(30)").HasMaxLength(30).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BusinessTypeCode).HasColumnName("bus_type_cd").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NumberOfSites).HasColumnName("num_of_sites").HasColumnType("int");
        builder.Property(e => e.EstimatedAnnualRevenueAmount).HasColumnName("est_annual_revenue_amt").HasColumnType("decimal(13,2)").HasPrecision(13, 2);
        builder.Property(e => e.TaxExemptFormIndicator).HasColumnName("tax_exempt_form_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.CreditLimitAmount).HasColumnName("credit_limit_amt").HasColumnType("decimal(13,2)").HasPrecision(13, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.FederalTaxId).HasColumnName("fed_tax_id").HasColumnType("varchar(9)").HasMaxLength(9).IsUnicode(false);
        builder.Property(e => e.CreditApplicationIndicator).HasColumnName("credit_application_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.BillToName1).HasColumnName("bill_to_name_1").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.BillToAddress11).HasColumnName("bill_to_addr_1_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.BillToAddress21).HasColumnName("bill_to_addr_2_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.BillToCity1).HasColumnName("bill_to_city_1").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.BillToState1).HasColumnName("bill_to_state_1").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToZip1).HasColumnName("bill_to_zip_1").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToCountry1).HasColumnName("bill_to_country_1").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToPhoneNumber1).HasColumnName("bill_to_phone_num_1").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToPhoneExtension1).HasColumnName("bill_to_phone_ext_1").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToFaxNumber1).HasColumnName("bill_to_fax_num_1").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToAttentionTo1).HasColumnName("bill_to_attn_to_1").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.BillToEmail1).HasColumnName("bill_to_email_1").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.BillToCcEmail1).HasColumnName("bill_to_cc_email_1").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.BillToName2).HasColumnName("bill_to_name_2").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.BillToAddress12).HasColumnName("bill_to_addr_1_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.BillToAddress22).HasColumnName("bill_to_addr_2_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.BillToCity2).HasColumnName("bill_to_city_2").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.BillToState2).HasColumnName("bill_to_state_2").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToZip2).HasColumnName("bill_to_zip_2").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToCountry2).HasColumnName("bill_to_country_2").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToPhoneNumber2).HasColumnName("bill_to_phone_num_2").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToPhoneExtension2).HasColumnName("bill_to_phone_ext_2").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToFaxNumber2).HasColumnName("bill_to_fax_num_2").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToAttentionTo2).HasColumnName("bill_to_attn_to_2").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.BillToEmail2).HasColumnName("bill_to_email_2").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.BillToCcEmail2).HasColumnName("bill_to_cc_email_2").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ResellerIndicator).HasColumnName("reseller_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
        builder.Property(e => e.FnClientId).HasColumnName("fn_client_id").HasColumnType("int");
    }
}
