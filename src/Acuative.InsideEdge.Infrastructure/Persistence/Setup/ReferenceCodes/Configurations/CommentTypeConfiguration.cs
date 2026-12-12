using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.ReferenceCodes.Configurations;

internal sealed class CommentTypeConfiguration : IEntityTypeConfiguration<CommentType>
{
    public void Configure(EntityTypeBuilder<CommentType> builder)
    {
        builder.ToTable("comment_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.CommentTypeCd);

        builder.Property(e => e.CommentTypeCd).HasColumnName("comment_type_cd").HasColumnType("char(16)").HasMaxLength(16).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.CommentTypeDesc).HasColumnName("comment_type_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ProgramInd).HasColumnName("program_ind").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
