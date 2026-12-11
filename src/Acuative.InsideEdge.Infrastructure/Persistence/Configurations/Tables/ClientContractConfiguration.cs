using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ClientContractConfiguration : IEntityTypeConfiguration<ClientContract>
{
    public void Configure(EntityTypeBuilder<ClientContract> builder)
    {
        builder.ToTable("client_contract", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
            table.HasTrigger("tr_i_client_contract");
        });
        builder.HasKey(e => new { e.ClientId, e.ContractCode });

        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.SubclientId).HasColumnName("subclient_id").HasColumnType("int");
        builder.Property(e => e.TermsCode).HasColumnName("terms_cd").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ContractAmount).HasColumnName("contract_amt").HasColumnType("decimal(13,2)").HasPrecision(13, 2);
        builder.Property(e => e.EffectiveDate).HasColumnName("effective_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.EndDate).HasColumnName("end_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.BillingIncrement).HasColumnName("billing_increment").HasColumnType("smallint");
        builder.Property(e => e.ProductSupplier).HasColumnName("product_supplier").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.FinalizedIndicator).HasColumnName("finalized_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.TechRepresents).HasColumnName("tech_represents").HasColumnType("char(15)").HasMaxLength(15).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.AutoRenewableIndicator).HasColumnName("auto_renewable_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ContractName).HasColumnName("contract_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ServiceDescription).HasColumnName("service_desc").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.BillToName1).HasColumnName("bill_to_name_1").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.BillToPhoneNumber1).HasColumnName("bill_to_phone_num_1").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToFaxNumber1).HasColumnName("bill_to_fax_num_1").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToEmail1).HasColumnName("bill_to_email_1").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.BillToAddress11).HasColumnName("bill_to_addr_1_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.BillToAddress21).HasColumnName("bill_to_addr_2_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.BillToCity1).HasColumnName("bill_to_city_1").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.BillToName2).HasColumnName("bill_to_name_2").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.BillToState1).HasColumnName("bill_to_state_1").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToZip1).HasColumnName("bill_to_zip_1").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToPhoneNumber2).HasColumnName("bill_to_phone_num_2").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToFaxNumber2).HasColumnName("bill_to_fax_num_2").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToAttentionTo1).HasColumnName("bill_to_attn_to_1").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.BillToEmail2).HasColumnName("bill_to_email_2").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.BillToAddress12).HasColumnName("bill_to_addr_1_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.BillToAddress22).HasColumnName("bill_to_addr_2_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.BillToCity2).HasColumnName("bill_to_city_2").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.BillToState2).HasColumnName("bill_to_state_2").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToZip2).HasColumnName("bill_to_zip_2").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToAttentionTo2).HasColumnName("bill_to_attn_to_2").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.MaintenanceIndicator).HasColumnName("maint_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToPhoneExtension1).HasColumnName("bill_to_phone_ext_1").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToPhoneExtension2).HasColumnName("bill_to_phone_ext_2").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToCountry1).HasColumnName("bill_to_country_1").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillToCountry2).HasColumnName("bill_to_country_2").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.AccountingCustomerCode).HasColumnName("acctng_cust_cd").HasColumnType("int");
        builder.Property(e => e.ShowSerialIndicator).HasColumnName("show_serial_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.ShowProblemResolutionIndicator).HasColumnName("show_prob_res_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('B')");
        builder.Property(e => e.ExportFileIndicator).HasColumnName("export_file_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
        builder.Property(e => e.InvoiceSummaryIndicator).HasColumnName("invoice_summary_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('B')");
        builder.Property(e => e.DispatchServiceIndicator).HasColumnName("dispatch_service_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
        builder.Property(e => e.RemedyIndicator).HasColumnName("remedy_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.EnteredBy).HasColumnName("entered_by").HasColumnType("int");
        builder.Property(e => e.IdentityContractId).HasColumnName("idty_contract_id").HasColumnType("int").UseIdentityColumn();
        builder.Property(e => e.ServiceDeliveryLevelCode).HasColumnName("service_dlvr_level_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.Cc360ValidIndicator).HasColumnName("cc_360_valid_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.UsaTaxExemptIndicator).HasColumnName("usa_tax_exempt_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().HasDefaultValueSql("('N')");
        builder.Property(e => e.CaTaxExemptIndicator).HasColumnName("ca_tax_exempt_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().HasDefaultValueSql("('N')");
        builder.Property(e => e.UsaTaxExemptCode).HasColumnName("usa_tax_exempt_cd").HasColumnType("varchar(26)").HasMaxLength(26).IsUnicode(false);
        builder.Property(e => e.CaTaxExemptCode).HasColumnName("ca_tax_exempt_cd").HasColumnType("varchar(26)").HasMaxLength(26).IsUnicode(false);
        builder.Property(e => e.BillToCcEmail1).HasColumnName("bill_to_cc_email_1").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.BillToCcEmail2).HasColumnName("bill_to_cc_email_2").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ResellerIndicator).HasColumnName("reseller_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ClientUserId).HasColumnName("client_uid").HasColumnType("varchar(28)").HasMaxLength(28).IsUnicode(false);
    }
}
