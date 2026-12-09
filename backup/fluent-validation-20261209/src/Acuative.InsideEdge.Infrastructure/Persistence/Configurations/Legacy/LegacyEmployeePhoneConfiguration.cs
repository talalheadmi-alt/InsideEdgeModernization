using Acuative.InsideEdge.Infrastructure.Persistence.Legacy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Legacy;

internal sealed class LegacyEmployeePhoneConfiguration : IEntityTypeConfiguration<LegacyEmployeePhone>
{
    public void Configure(EntityTypeBuilder<LegacyEmployeePhone> builder)
    {
        builder.ToTable("emp_phone_num", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.PhoneId);

        builder.Property(e => e.PhoneId).HasColumnName("emp_phone_num_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int");
        builder.Property(e => e.Number).HasColumnName("emp_phone_num").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.TypeCode).HasColumnName("emp_phone_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.Extension).HasColumnName("emp_phone_ext").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.CarrierId).HasColumnName("carrier_id").HasColumnType("int");
        builder.Property(e => e.Priority).HasColumnName("priority").HasColumnType("tinyint");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
