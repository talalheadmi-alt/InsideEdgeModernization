using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class LoginActivityConfiguration : IEntityTypeConfiguration<LoginActivity>
{
    public void Configure(EntityTypeBuilder<LoginActivity> builder)
    {
        builder.ToTable("emp_login_activity", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.ActivityId);

        builder.Property(e => e.ActivityId).HasColumnName("activity_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int");
        builder.Property(e => e.LastLoginDt).HasColumnName("last_login_dt").HasColumnType("datetime");
        builder.Property(e => e.IpAddress).HasColumnName("ip_address").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ChangedPw).HasColumnName("changed_pw").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ForgotPw).HasColumnName("forgot_pw").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.SuccessfulLogin).HasColumnName("successful_login").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ActivityError).HasColumnName("activity_error").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(500)").HasMaxLength(500).IsUnicode(false);
        builder.Property(e => e.ResetPasswordByAdmin).HasColumnName("reset_pw_by_admin").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
