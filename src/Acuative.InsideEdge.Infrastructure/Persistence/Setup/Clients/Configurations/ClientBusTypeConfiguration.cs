using Acuative.InsideEdge.Domain.Setup.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Clients.Configurations;

internal sealed class ClientBusTypeConfiguration : IEntityTypeConfiguration<ClientBusType>
{
    public void Configure(EntityTypeBuilder<ClientBusType> builder)
    {
        builder.ToTable("client_bus_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.BusTypeCd);

        builder.Property(e => e.BusTypeCd).HasColumnName("bus_type_cd").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.BusTypeDesc).HasColumnName("bus_type_desc").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
