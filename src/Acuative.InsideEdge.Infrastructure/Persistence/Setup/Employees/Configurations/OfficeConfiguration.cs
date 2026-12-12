using Acuative.InsideEdge.Domain.Setup.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Configurations;

internal sealed class OfficeConfiguration : IEntityTypeConfiguration<Office>
{
    public void Configure(EntityTypeBuilder<Office> builder)
    {
        builder.ToTable("office", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.OfficeCd);

        builder.Property(e => e.OfficeCd).HasColumnName("office_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.OfficeLocation).HasColumnName("office_location").HasColumnType("smallint");
        builder.Property(e => e.OfficeDesc).HasColumnName("office_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.GlDeptCd).HasColumnName("gl_dept_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ParentWhseId).HasColumnName("parent_whse_id").HasColumnType("int");
        builder.Property(e => e.OfficeAddr1).HasColumnName("office_addr_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.OfficeAddr2).HasColumnName("office_addr_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.OfficeCity).HasColumnName("office_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.OfficeState).HasColumnName("office_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OfficeZip).HasColumnName("office_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OfficeCountry).HasColumnName("office_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OfficePhone).HasColumnName("office_phone").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OfficeFax).HasColumnName("office_fax").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OfficeTaxReg).HasColumnName("office_tax_reg").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.RemitName).HasColumnName("remit_name").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.RemitAddress1).HasColumnName("remit_address1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.RemitAddress2).HasColumnName("remit_address2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.RemitCity).HasColumnName("remit_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.RemitState).HasColumnName("remit_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.RemitZip).HasColumnName("remit_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.RemitCountry).HasColumnName("remit_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.RemitPhone).HasColumnName("remit_phone").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.RemitFax).HasColumnName("remit_fax").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.RemitAttn).HasColumnName("remit_attn").HasColumnType("char(30)").HasMaxLength(30).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.RemitEmail).HasColumnName("remit_email").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ServiceRepPhone).HasColumnName("service_rep_phone").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.VendorInstructions).HasColumnName("vendor_instructions").HasColumnType("varchar(max)").IsUnicode(false);
        builder.Property(e => e.VndrPoAcctngCd).HasColumnName("vndr_po_acctng_cd").HasColumnType("varchar(3)").HasMaxLength(3).IsUnicode(false);
        builder.Property(e => e.DefaultCurrency).HasColumnName("default_currency").HasColumnType("varchar(3)").HasMaxLength(3).IsUnicode(false);
        builder.Property(e => e.OfficeName).HasColumnName("office_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
    }
}
