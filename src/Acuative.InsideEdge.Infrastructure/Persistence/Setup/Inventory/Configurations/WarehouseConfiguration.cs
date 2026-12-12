using Acuative.InsideEdge.Domain.Setup.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Configurations;

/// <summary>Legacy dbo.warehouse (shared with the WinForms application; never migrated).</summary>
internal sealed class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.ToTable("warehouse", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.WhseId);

        builder.Property(e => e.WhseId).HasColumnName("whse_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.WhseLocation).HasColumnName("whse_location").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.WhseDesc).HasColumnName("whse_desc").HasColumnType("varchar(65)").HasMaxLength(65).IsUnicode(false);
        builder.Property(e => e.WhseAddr1).HasColumnName("whse_addr_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.WhseAddr2).HasColumnName("whse_addr_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.WhseCity).HasColumnName("whse_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.WhseState).HasColumnName("whse_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.WhseZip).HasColumnName("whse_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.WhsePhoneNum).HasColumnName("whse_phone_num").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.WhseCountry).HasColumnName("whse_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ParentWhseId).HasColumnName("parent_whse_id").HasColumnType("int");
        builder.Property(e => e.TestroomInd).HasColumnName("testroom_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.EmpId).HasColumnName("emp_id").HasColumnType("int");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.DepotInd).HasColumnName("depot_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(500)").HasMaxLength(500).IsUnicode(false);
    }
}
