using Acuative.InsideEdge.Domain.Setup.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Clients.Configurations;

internal sealed class ClientAcctTypeConfiguration : IEntityTypeConfiguration<ClientAcctType>
{
    public void Configure(EntityTypeBuilder<ClientAcctType> builder)
    {
        builder.ToTable("client_acct_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.AcctTypeCd);

        builder.Property(e => e.AcctTypeCd).HasColumnName("acct_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.AcctTypeDesc).HasColumnName("acct_type_desc").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.GlAcctTypeCd).HasColumnName("gl_acct_type_cd").HasColumnType("char(4)").HasMaxLength(4).IsUnicode(false).IsFixedLength();
    }
}
