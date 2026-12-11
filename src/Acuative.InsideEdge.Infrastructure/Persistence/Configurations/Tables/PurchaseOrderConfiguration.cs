using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.ToTable("purchase_order", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.PoNumber);

        builder.Property(e => e.PoNumber).HasColumnName("po_num").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.TermsCode).HasColumnName("terms_cd").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ContactId).HasColumnName("contact_id").HasColumnType("int");
        builder.Property(e => e.VendorId).HasColumnName("vndr_id").HasColumnType("int");
        builder.Property(e => e.PoType).HasColumnName("po_type").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int");
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false);
        builder.Property(e => e.EnteredDate).HasColumnName("entered_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.ShipToName).HasColumnName("ship_to_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ShipToAddress1).HasColumnName("ship_to_addr_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.ShipToAddress2).HasColumnName("ship_to_addr_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.ShipToCity).HasColumnName("ship_to_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ShipToState).HasColumnName("ship_to_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ShipToZip).HasColumnName("ship_to_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ShipToCountry).HasColumnName("ship_to_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ShipToContact).HasColumnName("ship_to_contact").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ReconciledDate).HasColumnName("reconciled_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.PoReference).HasColumnName("po_reference").HasColumnType("char(30)").HasMaxLength(30).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.FobTerms).HasColumnName("fob_terms").HasColumnType("char(25)").HasMaxLength(25).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OpsTicketNumber).HasColumnName("ops_tkt_num").HasColumnType("int");
        builder.Property(e => e.WarehouseId).HasColumnName("whse_id").HasColumnType("int");
        builder.Property(e => e.EnteredBy).HasColumnName("entered_by").HasColumnType("int");
        builder.Property(e => e.VendorComments).HasColumnName("vndr_comments").HasColumnType("varchar(1000)").HasMaxLength(1000).IsUnicode(false);
        builder.Property(e => e.StatusCode).HasColumnName("status_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.StatusTypeIndicator).HasColumnName("status_type_ind").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.BillToContact).HasColumnName("bill_to_contact").HasColumnType("int");
        builder.Property(e => e.CurrencyCode).HasColumnName("currency_code").HasColumnType("varchar(3)").HasMaxLength(3).IsUnicode(false);
    }
}
