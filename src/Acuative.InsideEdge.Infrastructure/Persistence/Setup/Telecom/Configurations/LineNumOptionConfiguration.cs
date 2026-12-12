using Acuative.InsideEdge.Domain.Setup.Telecom;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Telecom.Configurations;

internal sealed class LineNumOptionConfiguration : IEntityTypeConfiguration<LineNumOption>
{
    public void Configure(EntityTypeBuilder<LineNumOption> builder)
    {
        builder.ToTable("line_num_option", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.LineNumOptionCd);

        builder.Property(e => e.LineNumOptionCd).HasColumnName("line_num_option_cd").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.LineNumOptionDesc).HasColumnName("line_num_option_desc").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
