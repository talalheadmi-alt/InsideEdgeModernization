using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ContactPhoneConfiguration : IEntityTypeConfiguration<ContactPhone>
{
    public void Configure(EntityTypeBuilder<ContactPhone> builder)
    {
        builder.ToTable("contact_phone_num", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.ContactPhoneNumberId);

        builder.Property(e => e.ContactPhoneNumberId).HasColumnName("contact_phone_num_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.ContactId).HasColumnName("contact_id").HasColumnType("int");
        builder.Property(e => e.ContactPhoneNumber).HasColumnName("contact_phone_num").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.ContactPhoneTypeIndicator).HasColumnName("contact_phone_type_ind").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.ContactPhoneExtension).HasColumnName("contact_phone_ext").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
