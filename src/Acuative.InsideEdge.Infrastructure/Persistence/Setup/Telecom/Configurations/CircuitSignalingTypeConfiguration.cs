using Acuative.InsideEdge.Domain.Setup.Telecom;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Telecom.Configurations;

internal sealed class CircuitSignalingTypeConfiguration : IEntityTypeConfiguration<CircuitSignalingType>
{
    public void Configure(EntityTypeBuilder<CircuitSignalingType> builder)
    {
        builder.ToTable("circuit_signaling_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.SignalingTypeCd);

        builder.Property(e => e.SignalingTypeCd).HasColumnName("signaling_type_cd").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.SignalingTypeDesc).HasColumnName("signaling_type_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
