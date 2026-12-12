using Acuative.InsideEdge.Domain.Setup.Vendors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Vendors.Configurations;

/// <summary>Legacy dbo.vendor (shared with the WinForms application; never migrated).</summary>
internal sealed class VendorConfiguration : IEntityTypeConfiguration<Vendor>
{
    public void Configure(EntityTypeBuilder<Vendor> builder)
    {
        builder.ToTable("vendor", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.VndrId);

        builder.Property(e => e.VndrId).HasColumnName("vndr_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.VndrName).HasColumnName("vndr_name").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.VndrAddr1).HasColumnName("vndr_addr_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.VndrAddr2).HasColumnName("vndr_addr_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.VndrCity).HasColumnName("vndr_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.VndrState).HasColumnName("vndr_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.VndrZip).HasColumnName("vndr_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.VndrCountry).HasColumnName("vndr_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.VndrPhoneNum).HasColumnName("vndr_phone_num").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.VndrPhoneExt).HasColumnName("vndr_phone_ext").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.TermsCd).HasColumnName("terms_cd").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.EnteredDt).HasColumnName("entered_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.VndrEmail).HasColumnName("vndr_email").HasColumnType("varchar(200)").HasMaxLength(200).IsUnicode(false);
        builder.Property(e => e.VndrOrdEmail).HasColumnName("vndr_ord_email").HasColumnType("varchar(200)").HasMaxLength(200).IsUnicode(false);
        builder.Property(e => e.AcctngVndrCd).HasColumnName("acctng_vndr_cd").HasColumnType("varchar(8)").HasMaxLength(8).IsUnicode(false);
        builder.Property(e => e.VndrTypeCd).HasColumnName("vndr_type_cd").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.VndrCustId).HasColumnName("vndr_cust_id").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.VndrWebAddr).HasColumnName("vndr_web_addr").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.FedTaxId).HasColumnName("fed_tax_id").HasColumnType("varchar(9)").HasMaxLength(9).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
