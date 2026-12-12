using Acuative.InsideEdge.Domain.Setup.Shipping;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Configurations;

/// <summary>
/// Legacy dbo.cc_ship_method (shared with the WinForms application; never migrated). The table has no primary key in the
/// database; EF uses the logical key of the legacy generic form: (client_id, contract_cd, ship_cd). contract_cd is NULL
/// in the column when the markup is for every contract; the key holds it as "" and CcShipMethodQueries reads and writes
/// the rows with ISNULL(contract_cd, '') like the legacy UPDATE did. See <see cref="CcShipMethod"/>.
/// </summary>
internal sealed class CcShipMethodConfiguration : IEntityTypeConfiguration<CcShipMethod>
{
    public void Configure(EntityTypeBuilder<CcShipMethod> builder)
    {
        builder.ToTable("cc_ship_method", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => new { e.ClientId, e.ContractCd, e.ShipCd });

        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ContractCd).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false).ValueGeneratedNever();
        builder.Property(e => e.ShipCd).HasColumnName("ship_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.MarkupPct).HasColumnName("markup_pct").HasColumnType("decimal(5,2)").HasPrecision(5, 2);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
