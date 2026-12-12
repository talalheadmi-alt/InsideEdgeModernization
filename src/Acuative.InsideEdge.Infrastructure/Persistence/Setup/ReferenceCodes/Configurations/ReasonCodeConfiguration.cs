using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.ReferenceCodes.Configurations;

internal sealed class ReasonCodeConfiguration : IEntityTypeConfiguration<ReasonCode>
{
    public void Configure(EntityTypeBuilder<ReasonCode> builder)
    {
        builder.ToTable("reason_cd", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => new { e.ReasonCd, e.ReasonCdType });

        builder.Property(e => e.ReasonCd).HasColumnName("reason_cd").HasColumnType("char(8)").HasMaxLength(8).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ReasonCdType).HasColumnName("reason_cd_type").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ReasonDesc).HasColumnName("reason_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.CommentsReqInd).HasColumnName("comments_req_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ReasonCdCategory).HasColumnName("reason_cd_category").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ReasonCdSubcategory).HasColumnName("reason_cd_subcategory").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int");
        builder.Property(e => e.ContractCd).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false);
        builder.Property(e => e.ClientUid).HasColumnName("client_uid").HasColumnType("varchar(28)").HasMaxLength(28).IsUnicode(false);
        builder.Property(e => e.SortOrder).HasColumnName("sort_order").HasColumnType("int");
    }
}
