using Acuative.InsideEdge.Domain.Setup.Telecom;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Telecom.Configurations;

internal sealed class LineTypeConfiguration : IEntityTypeConfiguration<LineType>
{
    public void Configure(EntityTypeBuilder<LineType> builder)
    {
        builder.ToTable("line_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.LineTypeCd);

        builder.Property(e => e.LineTypeCd).HasColumnName("line_type_cd").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.LineTypeDesc).HasColumnName("line_type_desc").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
