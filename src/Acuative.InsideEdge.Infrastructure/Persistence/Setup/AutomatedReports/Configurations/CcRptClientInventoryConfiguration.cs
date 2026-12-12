using Acuative.InsideEdge.Domain.Setup.AutomatedReports;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.AutomatedReports.Configurations;

/// <summary>Legacy dbo.cc_rpt_client_inventory (shared with the WinForms application; never migrated).</summary>
internal sealed class CcRptClientInventoryConfiguration : IEntityTypeConfiguration<CcRptClientInventory>
{
    public void Configure(EntityTypeBuilder<CcRptClientInventory> builder)
    {
        builder.ToTable("cc_rpt_client_inventory", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.RecordId);

        builder.Property(e => e.RecordId).HasColumnName("record_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int");
        builder.Property(e => e.ContractCd).HasColumnName("contract_cd").HasColumnType("varchar(2800)").HasMaxLength(2800).IsUnicode(false);
        builder.Property(e => e.ToEmail).HasColumnName("to_email").HasColumnType("varchar(1500)").HasMaxLength(1500).IsUnicode(false);
        builder.Property(e => e.BccEmail).HasColumnName("bcc_email").HasColumnType("varchar(250)").HasMaxLength(250).IsUnicode(false);
        builder.Property(e => e.RptFreq).HasColumnName("rpt_freq").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.RptFormat).HasColumnName("rpt_format").HasColumnType("char(15)").HasMaxLength(15).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.IncludeSubWhse).HasColumnName("include_sub_whse").HasColumnType("int");
        builder.Property(e => e.ReportType).HasColumnName("report_type").HasColumnType("int");
        builder.Property(e => e.IncludeField).HasColumnName("include_field").HasColumnType("int");
        builder.Property(e => e.IncludeVendor).HasColumnName("include_vendor").HasColumnType("int");
        builder.Property(e => e.IncludeClientPo).HasColumnName("include_client_po").HasColumnType("int");
        builder.Property(e => e.OnlyShortages).HasColumnName("only_shortages").HasColumnType("int");
        builder.Property(e => e.AppAttributes).HasColumnName("app_attributes").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.ExcelFriendly).HasColumnName("excel_friendly").HasColumnType("int");
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(300)").HasMaxLength(300).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
