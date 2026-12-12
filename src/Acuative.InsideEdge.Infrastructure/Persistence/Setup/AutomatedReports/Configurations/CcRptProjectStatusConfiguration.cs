using Acuative.InsideEdge.Domain.Setup.AutomatedReports;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.AutomatedReports.Configurations;

internal sealed class CcRptProjectStatusConfiguration : IEntityTypeConfiguration<CcRptProjectStatus>
{
    public void Configure(EntityTypeBuilder<CcRptProjectStatus> builder)
    {
        builder.ToTable("cc_rpt_project_status", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.RecordId);

        builder.Property(e => e.RecordId).HasColumnName("record_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.ContractCd).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false);
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int");
        builder.Property(e => e.ToEmail).HasColumnName("to_email").HasColumnType("varchar(1500)").HasMaxLength(1500).IsUnicode(false);
        builder.Property(e => e.BccEmail).HasColumnName("bcc_email").HasColumnType("varchar(250)").HasMaxLength(250).IsUnicode(false);
        builder.Property(e => e.RptFreq).HasColumnName("rpt_freq").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.RptFormat).HasColumnName("rpt_format").HasColumnType("char(15)").HasMaxLength(15).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.EmpTypeCd).HasColumnName("emp_type_cd").HasColumnType("char(4)").HasMaxLength(4).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.EmpId).HasColumnName("emp_id").HasColumnType("int");
        builder.Property(e => e.ByZone).HasColumnName("by_zone").HasColumnType("smallint");
        builder.Property(e => e.ByState).HasColumnName("by_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OutputDetail).HasColumnName("output_detail").HasColumnType("tinyint");
        builder.Property(e => e.DailyRpt).HasColumnName("daily_rpt").HasColumnType("smallint");
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(300)").HasMaxLength(300).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
