using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class TruckMaintenanceConfiguration : IEntityTypeConfiguration<TruckMaintenance>
{
    public void Configure(EntityTypeBuilder<TruckMaintenance> builder)
    {
        builder.ToTable("truck_maint", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.MaintenanceDateTime, e.TruckId });

        builder.Property(e => e.MaintenanceDateTime).HasColumnName("maint_dt").HasColumnType("datetime").ValueGeneratedNever();
        builder.Property(e => e.TruckId).HasColumnName("truck_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.MaintenanceAmount).HasColumnName("maint_amt").HasColumnType("decimal(8,2)").HasPrecision(8, 2);
        builder.Property(e => e.Mileage).HasColumnName("mileage").HasColumnType("int");
        builder.Property(e => e.ServicedBy).HasColumnName("serviced_by").HasColumnType("varchar(15)").HasMaxLength(15).IsUnicode(false);
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(500)").HasMaxLength(500).IsUnicode(false);
        builder.Property(e => e.ApprovedBy).HasColumnName("approved_by").HasColumnType("int");
        builder.Property(e => e.TruckPo).HasColumnName("truck_po").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
