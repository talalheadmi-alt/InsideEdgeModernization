using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class TaxCodeConfiguration : IEntityTypeConfiguration<TaxCode>
{
    public void Configure(EntityTypeBuilder<TaxCode> builder)
    {
        builder.ToTable("tax_code", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.TaxCodeId);

        builder.Property(e => e.TaxCodeId).HasColumnName("tax_cd_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.Code).HasColumnName("tax_cd").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false).IsRequired();
        builder.Property(e => e.TaxCodeType).HasColumnName("tax_cd_type").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false).IsRequired();
        builder.Property(e => e.TaxCodeDescription).HasColumnName("tax_cd_desc").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.TransactionType).HasColumnName("trans_type").HasColumnType("int");
        builder.Property(e => e.ServiceType).HasColumnName("svc_type").HasColumnType("int");
        builder.Property(e => e.CommunicationIndicator).HasColumnName("communication_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.EnteredDateTime).HasColumnName("entered_dt").HasColumnType("datetime").HasDefaultValueSql("(getdate())");
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime").HasDefaultValueSql("(getdate())");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
