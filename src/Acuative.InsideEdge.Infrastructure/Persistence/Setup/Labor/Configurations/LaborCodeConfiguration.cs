using Acuative.InsideEdge.Domain.Setup.Labor;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Configurations;

/// <summary>
/// Legacy dbo.labor (shared with the WinForms application; never migrated). taxable_amt is left out on purpose: the
/// legacy usp_labor_Insert never writes it, so inserts keep its default and updates leave it as stored.
/// </summary>
internal sealed class LaborCodeConfiguration : IEntityTypeConfiguration<LaborCode>
{
    public void Configure(EntityTypeBuilder<LaborCode> builder)
    {
        builder.ToTable("labor", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.LaborCd);

        builder.Property(e => e.LaborCd).HasColumnName("labor_cd").HasColumnType("varchar(24)").HasMaxLength(24).IsUnicode(false).ValueGeneratedNever();
        builder.Property(e => e.LaborTypeCd).HasColumnName("labor_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LaborDesc).HasColumnName("labor_desc").HasColumnType("varchar(80)").HasMaxLength(80).IsUnicode(false);
        builder.Property(e => e.ListPrice).HasColumnName("list_price").HasColumnType("decimal(9,2)").HasPrecision(9, 2);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NumOfTrips).HasColumnName("num_of_trips").HasColumnType("smallint");
        builder.Property(e => e.Etc).HasColumnName("etc").HasColumnType("decimal(5,2)").HasPrecision(5, 2);
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.CommonInd).HasColumnName("common_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LaborClassCd).HasColumnName("labor_class_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.RestrictedInd).HasColumnName("restricted_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.TaxCdType).HasColumnName("tax_cd_type").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
    }
}
