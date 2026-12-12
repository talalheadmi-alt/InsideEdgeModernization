using Acuative.InsideEdge.Domain.Setup.Administration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Administration.Configurations;

internal sealed class EmailConfiguration : IEntityTypeConfiguration<Email>
{
    public void Configure(EntityTypeBuilder<Email> builder)
    {
        builder.ToTable("email", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.EmailId);

        builder.Property(e => e.EmailId).HasColumnName("email_id").HasColumnType("smallint").ValueGeneratedOnAdd();
        builder.Property(e => e.EmailResourceName).HasColumnName("email_resource_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.EmailFrom).HasColumnName("email_from").HasColumnType("varchar(500)").HasMaxLength(500).IsUnicode(false);
        builder.Property(e => e.EmailTo).HasColumnName("email_to").HasColumnType("varchar(500)").HasMaxLength(500).IsUnicode(false);
        builder.Property(e => e.EmailCc).HasColumnName("email_cc").HasColumnType("varchar(500)").HasMaxLength(500).IsUnicode(false);
        builder.Property(e => e.EmailSubject).HasColumnName("email_subject").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.EmailBody).HasColumnName("email_body").HasColumnType("varchar(max)").IsUnicode(false);
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(1000)").HasMaxLength(1000).IsUnicode(false);
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.EmailBcc).HasColumnName("email_bcc").HasColumnType("varchar(500)").HasMaxLength(500).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.MimeType).HasColumnName("mime_type").HasColumnType("varchar(64)").HasMaxLength(64).IsUnicode(false);
    }
}
