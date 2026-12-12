using Acuative.InsideEdge.Domain.Setup.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Products.Configurations;

internal sealed class ProdTypeConfiguration : IEntityTypeConfiguration<ProdType>
{
    public void Configure(EntityTypeBuilder<ProdType> builder)
    {
        builder.ToTable("prod_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => new { e.ProdTypeCd, e.ClientOwnedInd });

        builder.Property(e => e.ProdTypeCd).HasColumnName("prod_type_cd").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ClientOwnedInd).HasColumnName("client_owned_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ProdTypeDesc).HasColumnName("prod_type_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.EmpOrderInd).HasColumnName("emp_order_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.VndrOrderInd).HasColumnName("vndr_order_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ClientOrderInd).HasColumnName("client_order_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.MaintResponseInd).HasColumnName("maint_response_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
