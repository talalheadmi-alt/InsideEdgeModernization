using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class TruckConfiguration : IEntityTypeConfiguration<Truck>
{
    public void Configure(EntityTypeBuilder<Truck> builder)
    {
        builder.ToTable("trucks", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.TruckId);

        builder.Property(e => e.TruckId).HasColumnName("truck_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.Vin).HasColumnName("vin").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.KeyNumber).HasColumnName("key_num").HasColumnType("varchar(10)").HasMaxLength(10).IsUnicode(false);
        builder.Property(e => e.Year).HasColumnName("year").HasColumnType("smallint");
        builder.Property(e => e.Make).HasColumnName("make").HasColumnType("varchar(25)").HasMaxLength(25).IsUnicode(false);
        builder.Property(e => e.Model).HasColumnName("model").HasColumnType("varchar(25)").HasMaxLength(25).IsUnicode(false);
        builder.Property(e => e.CapNumber).HasColumnName("cap_num").HasColumnType("smallint");
        builder.Property(e => e.LicensePlateNumber).HasColumnName("lic_plate_num").HasColumnType("varchar(8)").HasMaxLength(8).IsUnicode(false);
        builder.Property(e => e.RegistrationNumber).HasColumnName("registration_num").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.RegistrationExpireDate).HasColumnName("registration_expire_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.Mileage).HasColumnName("mileage").HasColumnType("int");
        builder.Property(e => e.Condition).HasColumnName("condition").HasColumnType("varchar(10)").HasMaxLength(10).IsUnicode(false);
        builder.Property(e => e.AirConditioningIndicator).HasColumnName("ac_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.AssignedTruckNumber).HasColumnName("assigned_truck_num").HasColumnType("smallint");
        builder.Property(e => e.WexcardNumber).HasColumnName("wexcard_num").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.GpsEnabled).HasColumnName("gps_enabled").HasColumnType("bit").HasDefaultValueSql("((1))").HasSentinel(true);
        builder.Property(e => e.GpsVendor).HasColumnName("gps_vendor").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
    }
}
