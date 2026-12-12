using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.ReferenceCodes.Configurations;

internal sealed class ContactTypeConfiguration : IEntityTypeConfiguration<ContactType>
{
    public void Configure(EntityTypeBuilder<ContactType> builder)
    {
        builder.ToTable("contact_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.ContactTypeCd);

        builder.Property(e => e.ContactTypeCd).HasColumnName("contact_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ContactTypeDesc).HasColumnName("contact_type_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
