using Acuative.InsideEdge.Infrastructure.Persistence.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Logging;

internal sealed class AppLogEntryConfiguration : IEntityTypeConfiguration<AppLogEntry>
{
    public void Configure(EntityTypeBuilder<AppLogEntry> builder)
    {
        builder.ToTable("app_log", AppDbContext.LogSchema);
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id).HasColumnName("Id").ValueGeneratedOnAdd();
        builder.Property(e => e.Message).HasColumnName("Message").HasColumnType("nvarchar(max)");
        builder.Property(e => e.MessageTemplate).HasColumnName("MessageTemplate").HasColumnType("nvarchar(max)");
        builder.Property(e => e.Level).HasColumnName("Level").HasColumnType("nvarchar(128)").HasMaxLength(128);
        builder.Property(e => e.TimeStamp).HasColumnName("TimeStamp").HasColumnType("datetime");
        builder.Property(e => e.Exception).HasColumnName("Exception").HasColumnType("nvarchar(max)");
        builder.Property(e => e.LogEvent).HasColumnName("LogEvent").HasColumnType("nvarchar(max)");

        builder.HasIndex(e => e.TimeStamp);
    }
}
