using Acuative.InsideEdge.Domain.Setup.Telecom;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Telecom.Configurations;

internal sealed class CarrierConfiguration : IEntityTypeConfiguration<Carrier>
{
    public void Configure(EntityTypeBuilder<Carrier> builder)
    {
        builder.ToTable("carrier", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.CarrierId);

        builder.Property(e => e.CarrierId).HasColumnName("carrier_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.CarrierName).HasColumnName("carrier_name").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.CarrierCountry).HasColumnName("carrier_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.CarrierAddr1).HasColumnName("carrier_addr_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.CarrierAddr2).HasColumnName("carrier_addr_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.CarrierCity).HasColumnName("carrier_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.CarrierState).HasColumnName("carrier_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.CarrierZip).HasColumnName("carrier_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.CarrierPhoneNum).HasColumnName("carrier_phone_num").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.CarrierPhoneExt).HasColumnName("carrier_phone_ext").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.TextMsgAddr).HasColumnName("text_msg_addr").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
    }
}
