using Acuative.InsideEdge.Domain.Setup.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Clients.Configurations;

internal sealed class ServiceTypeConfiguration : IEntityTypeConfiguration<ServiceType>
{
    public void Configure(EntityTypeBuilder<ServiceType> builder)
    {
        builder.ToTable("service_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
            table.HasTrigger("tr_u_service_type");
        });

        builder.HasKey(e => e.ServiceTypeCd);

        builder.Property(e => e.ServiceTypeCd).HasColumnName("service_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ServiceTypeDesc).HasColumnName("service_type_desc").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.CommonInd).HasColumnName("common_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ReportableInd).HasColumnName("reportable_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.MaintInd).HasColumnName("maint_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.GlServiceCd).HasColumnName("gl_service_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.TktTypeInd).HasColumnName("tkt_type_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.AutoRmaInd).HasColumnName("auto_rma_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.StagingInd).HasColumnName("staging_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.MaintResponseInd).HasColumnName("maint_response_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.EmpOrderInd).HasColumnName("emp_order_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.VndrOrderInd).HasColumnName("vndr_order_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ClientOrderInd).HasColumnName("client_order_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.EngineeringInd).HasColumnName("engineering_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillableInd).HasColumnName("billable_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.St360ValidInd).HasColumnName("st_360_valid_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.St360BaseValue).HasColumnName("st_360_base_value").HasColumnType("int");
        builder.Property(e => e.St360MaxValue).HasColumnName("st_360_max_value").HasColumnType("int");
        builder.Property(e => e.St360AgingFactor).HasColumnName("st_360_aging_factor").HasColumnType("smallint");
        builder.Property(e => e.InternalTktInd).HasColumnName("internal_tkt_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.CoordInd).HasColumnName("coord_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.TaxCdType).HasColumnName("tax_cd_type").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.ClientPortalUpdateTkt).HasColumnName("client_portal_update_tkt").HasColumnType("bit");
        builder.Property(e => e.CommentTypePrefix).HasColumnName("comment_type_prefix").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ImplInd).HasColumnName("impl_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ServiceTypeName).HasColumnName("service_type_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false).HasComputedColumnSql(@"(case when charindex('-',[service_type_desc])>(0) then ltrim(substring([service_type_desc],charindex('-',[service_type_desc])+(1),len([service_type_desc]))) else [service_type_desc] end)");
        builder.Property(e => e.RemoteImplInd).HasColumnName("remote_impl_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.AllowDispatchInd).HasColumnName("allow_dispatch_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.AllowRemoteInd).HasColumnName("allow_remote_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.DefOrderLaborTypeCd).HasColumnName("def_order_labor_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
    }
}
