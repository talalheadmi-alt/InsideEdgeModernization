using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class OrderProductConfiguration : IEntityTypeConfiguration<OrderProduct>
{
    public void Configure(EntityTypeBuilder<OrderProduct> builder)
    {
        builder.ToTable("order_product", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
            table.HasTrigger("tr_u_order_product");
        });
        builder.HasKey(e => e.OpsTicketNumber);

        builder.Property(e => e.OpsTicketNumber).HasColumnName("ops_tkt_num").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.OlsTicketNumber).HasColumnName("ols_tkt_num").HasColumnType("int");
        builder.Property(e => e.WarehouseId).HasColumnName("whse_id").HasColumnType("int");
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int");
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false);
        builder.Property(e => e.InvoiceOption).HasColumnName("invoice_option").HasColumnType("smallint");
        builder.Property(e => e.ServiceTypeCode).HasColumnName("service_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.CustomerPoNumber).HasColumnName("cust_po_num").HasColumnType("char(18)").HasMaxLength(18).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OrderNumber).HasColumnName("order_num").HasColumnType("int");
        builder.Property(e => e.InvoiceNumber).HasColumnName("invoice_num").HasColumnType("int");
        builder.Property(e => e.EnteredDate).HasColumnName("entered_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.DueDate).HasColumnName("due_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.ShipCode).HasColumnName("ship_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ShipDate).HasColumnName("ship_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.FreightCost).HasColumnName("freight_cost").HasColumnType("decimal(9,2)").HasPrecision(9, 2);
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(2000)").HasMaxLength(2000).IsUnicode(false);
        builder.Property(e => e.NumberOfBoxes).HasColumnName("num_of_boxes").HasColumnType("smallint");
        builder.Property(e => e.TotalWeight).HasColumnName("total_weight").HasColumnType("decimal(8,2)").HasPrecision(8, 2);
        builder.Property(e => e.StagingStatusCode).HasColumnName("staging_status_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.StagingStatusTypeIndicator).HasColumnName("staging_status_type_ind").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.StagingComments).HasColumnName("staging_comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.StagingDate).HasColumnName("staging_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.BillingApprovalIndicator).HasColumnName("billing_appr_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ShipToName).HasColumnName("ship_to_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ShipToAddress1).HasColumnName("ship_to_addr_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.ShipToAddress2).HasColumnName("ship_to_addr_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.ShipToCity).HasColumnName("ship_to_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ShipToState).HasColumnName("ship_to_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ShipToZip).HasColumnName("ship_to_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ShipToPhoneNumber).HasColumnName("ship_to_phone_num").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ShipToContact).HasColumnName("ship_to_contact").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.StagingIndicator).HasColumnName("staging_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.StatusCode).HasColumnName("status_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.StatusTypeIndicator).HasColumnName("status_type_ind").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.EscalationIndicator).HasColumnName("escalation_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.AirbillNumber).HasColumnName("airbill_num").HasColumnType("char(24)").HasMaxLength(24).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ShipToCountry).HasColumnName("ship_to_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.SalesTax).HasColumnName("sales_tax").HasColumnType("decimal(11,2)").HasPrecision(11, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.FreightCharge).HasColumnName("freight_charge").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.PreviousOpsTicketNumber).HasColumnName("prev_ops_tkt_num").HasColumnType("int");
        builder.Property(e => e.HoldIndicator).HasColumnName("hold_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.FreightTaxAmount).HasColumnName("freight_tax_amt").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.MasterOpsTicketNumber).HasColumnName("master_ops_tkt_num").HasColumnType("int");
        builder.Property(e => e.EnteredBy).HasColumnName("entered_by").HasColumnType("int");
        builder.Property(e => e.ShippedBy).HasColumnName("shipped_by").HasColumnType("int");
        builder.Property(e => e.ShipToLocationCode).HasColumnName("ship_to_location_cd").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.GlAccountNumberFreightRevenue).HasColumnName("gl_account_num_freight_rev").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ShipToContactEmail1).HasColumnName("ship_to_contact_email_1").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ShipToContactEmail2).HasColumnName("ship_to_contact_email_2").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.TaxableAmount).HasColumnName("taxable_amt").HasColumnType("decimal(13,2)").HasPrecision(13, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.CreatedDateTime).HasColumnName("created_dt").HasColumnType("datetime2").HasDefaultValueSql("(getdate())");
        builder.Property(e => e.ServiceRequestId).HasColumnName("service_request_id").HasColumnType("int");
        builder.Property(e => e.CcWorkflowId).HasColumnName("cc_wf_id").HasColumnType("int");
        builder.Property(e => e.CcWorkflowStepId).HasColumnName("cc_wf_step_id").HasColumnType("int");
        builder.Property(e => e.WorkflowReadyIndicator).HasColumnName("wf_ready_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.CcProjectId).HasColumnName("cc_project_id").HasColumnType("int");
        builder.Property(e => e.TicketCustomerReferenceNumber).HasColumnName("tkt_cust_ref_num").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
    }
}
