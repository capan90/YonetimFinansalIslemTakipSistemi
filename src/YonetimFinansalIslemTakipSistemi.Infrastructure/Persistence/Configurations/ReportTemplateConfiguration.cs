using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YonetimFinansalIslemTakipSistemi.Domain.Entities;

namespace YonetimFinansalIslemTakipSistemi.Infrastructure.Persistence.Configurations;

public class ReportTemplateConfiguration : IEntityTypeConfiguration<ReportTemplate>
{
    public void Configure(EntityTypeBuilder<ReportTemplate> builder)
    {
        builder.ToTable("report_templates");

        builder.Property(x => x.Name)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.ReportType)
            .HasMaxLength(60)
            .IsRequired();

        // Filtre seti JSON olarak saklanır; uzunluk sınırı koymuyoruz çünkü rapor
        // filtreleri zamanla artabilir ve kırpma sessiz veri kaybı olurdu.
        builder.Property(x => x.FiltersJson)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        // Aynı rapor türünde aynı ada iki şablon olmamalı — kullanıcı hangisini
        // seçtiğini ayırt edemezdi. Farklı rapor türlerinde aynı ad serbesttir.
        builder.HasIndex(x => new { x.ReportType, x.Name }).IsUnique();

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
