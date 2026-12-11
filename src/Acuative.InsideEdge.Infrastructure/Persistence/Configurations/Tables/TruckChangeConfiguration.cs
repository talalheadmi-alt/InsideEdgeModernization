using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class TruckChangeConfiguration : IEntityTypeConfiguration<TruckChange>
{
    public void Configure(EntityTypeBuilder<TruckChange> builder)
    {
        builder.ToTable("truck_chg", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.TruckId, e.AssignDateTime });

        builder.Property(e => e.TruckId).HasColumnName("truck_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.AssignDateTime).HasColumnName("assign_dt").HasColumnType("datetime").ValueGeneratedNever();
        builder.Property(e => e.ToEmployeeId).HasColumnName("to_emp_id").HasColumnType("int");
        builder.Property(e => e.FromEmployeeId).HasColumnName("from_emp_id").HasColumnType("int");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
