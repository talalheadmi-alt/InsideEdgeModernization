using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class VendorEmployeeConfiguration : IEntityTypeConfiguration<VendorEmployee>
{
    public void Configure(EntityTypeBuilder<VendorEmployee> builder)
    {
        builder.ToTable("vndr_emp", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.VendorId, e.EmployeeId });

        builder.Property(e => e.VendorId).HasColumnName("vndr_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
