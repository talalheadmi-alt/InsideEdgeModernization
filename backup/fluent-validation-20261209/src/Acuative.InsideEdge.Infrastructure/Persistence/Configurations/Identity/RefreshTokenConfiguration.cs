using Acuative.InsideEdge.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Identity;

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_token", AppDbContext.AuthSchema);

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("refresh_token_id").ValueGeneratedOnAdd();

        builder.Property(t => t.EmployeeId).HasColumnName("emp_id");
        builder.Property(t => t.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsUnicode(false).IsFixedLength();
        builder.Property(t => t.FamilyId).HasColumnName("family_id");
        builder.Property(t => t.AuthenticationMode).HasColumnName("auth_mode").HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        builder.Property(t => t.PasswordChangeRequired).HasColumnName("pw_change_required");
        builder.Property(t => t.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(t => t.ExpiresAtUtc).HasColumnName("expires_at_utc");
        builder.Property(t => t.CreatedByIp).HasColumnName("created_by_ip").HasMaxLength(50).IsUnicode(false);
        builder.Property(t => t.RevokedAtUtc).HasColumnName("revoked_at_utc");
        builder.Property(t => t.RevokedByIp).HasColumnName("revoked_by_ip").HasMaxLength(50).IsUnicode(false);
        builder.Property(t => t.RevokedReason).HasColumnName("revoked_reason").HasMaxLength(100).IsUnicode(false);
        builder.Property(t => t.ReplacedByTokenHash).HasColumnName("replaced_by_token_hash").HasMaxLength(64).IsUnicode(false).IsFixedLength();
        builder.Property(t => t.RowVersion).HasColumnName("row_version").IsRowVersion();

        builder.Ignore(t => t.IsRevoked);

        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => t.FamilyId);
        builder.HasIndex(t => new { t.EmployeeId, t.RevokedAtUtc });
    }
}
