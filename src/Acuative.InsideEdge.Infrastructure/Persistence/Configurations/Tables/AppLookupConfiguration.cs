using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class AppLookupConfiguration : IEntityTypeConfiguration<AppLookup>
{
    public void Configure(EntityTypeBuilder<AppLookup> builder)
    {
        builder.ToTable("app_lookup", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.LookupId);

        builder.Property(e => e.LookupId).HasColumnName("lookup_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.GroupName).HasColumnName("group_name").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false).IsRequired();
        builder.Property(e => e.LookupValue).HasColumnName("lookup_val").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.LookupDescription).HasColumnName("lookup_desc").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.SequenceNumber).HasColumnName("seq_num").HasColumnType("int");
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(250)").HasMaxLength(250).IsUnicode(false);
        builder.Property(e => e.ColumnRef).HasColumnName("column_ref").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
