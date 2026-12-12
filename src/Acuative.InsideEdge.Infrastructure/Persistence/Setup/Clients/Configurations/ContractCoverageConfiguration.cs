using Acuative.InsideEdge.Domain.Setup.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Clients.Configurations;

internal sealed class ContractCoverageConfiguration : IEntityTypeConfiguration<ContractCoverage>
{
    public void Configure(EntityTypeBuilder<ContractCoverage> builder)
    {
        builder.ToTable("contract_coverage", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.ContractCoverCd);

        builder.Property(e => e.ContractCoverCd).HasColumnName("contract_cover_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ContractCoverageDesc).HasColumnName("contract_coverage_desc").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ResponseTimeDesc).HasColumnName("response_time_desc").HasColumnType("varchar(10)").HasMaxLength(10).IsUnicode(false);
        builder.Property(e => e.SpareDesc).HasColumnName("spare_desc").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.LaborProvided).HasColumnName("labor_provided").HasColumnType("varchar(10)").HasMaxLength(10).IsUnicode(false);
        builder.Property(e => e.MonitoringInd).HasColumnName("monitoring_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.DepotInd).HasColumnName("depot_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ProdInd).HasColumnName("prod_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ResponseTimeCd).HasColumnName("response_time_cd").HasColumnType("varchar(3)").HasMaxLength(3).IsUnicode(false);
        builder.Property(e => e.CoverageHrs).HasColumnName("coverage_hrs").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.CoverageDays).HasColumnName("coverage_days").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.TacSupport).HasColumnName("tac_support").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.SpareResponsibility).HasColumnName("spare_responsibility").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.ManagedServiceInd).HasColumnName("managed_service_ind").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.FieldServiceInd).HasColumnName("field_service_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.SoftwareInd).HasColumnName("software_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.RemoteMacInd).HasColumnName("remote_mac_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
