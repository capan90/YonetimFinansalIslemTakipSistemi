using Microsoft.EntityFrameworkCore;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Repositories;
using YonetimFinansalIslemTakipSistemi.Domain.Entities;
using YonetimFinansalIslemTakipSistemi.Infrastructure.Persistence;

namespace YonetimFinansalIslemTakipSistemi.Infrastructure.Repositories;

// Sprint 21 sözleşmesi: işlem başına taze DbContext (IDbContextFactory).
public class ReportTemplateRepository : IReportTemplateRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;

    public ReportTemplateRepository(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public async Task<ReportTemplate?> GetByIdAsync(Guid id)
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        return await ctx.ReportTemplates.FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<ReportTemplate?> GetByNameAsync(string reportType, string name, bool includeDeleted)
    {
        await using var ctx = await _factory.CreateDbContextAsync();

        var query = includeDeleted
            ? ctx.ReportTemplates.IgnoreQueryFilters()
            : ctx.ReportTemplates;

        return await query.FirstOrDefaultAsync(x => x.ReportType == reportType && x.Name == name);
    }

    public async Task<IReadOnlyList<ReportTemplate>> GetListAsync(string reportType)
    {
        await using var ctx = await _factory.CreateDbContextAsync();

        // Sık kullanılan şablon üstte: en son çalıştırılan başa gelir, hiç
        // çalıştırılmamışlar (LastRunAt null) ada göre sona sıralanır.
        return await ctx.ReportTemplates
            .Where(x => x.ReportType == reportType)
            .OrderByDescending(x => x.LastRunAt.HasValue)
            .ThenByDescending(x => x.LastRunAt)
            .ThenBy(x => x.Name)
            .ToListAsync();
    }

    public async Task AddAsync(ReportTemplate entity)
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        await ctx.ReportTemplates.AddAsync(entity);
        await ctx.SaveChangesAsync();
    }

    public async Task UpdateAsync(ReportTemplate entity)
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        ctx.ReportTemplates.Update(entity);
        await ctx.SaveChangesAsync();
    }

    public async Task TouchLastRunAsync(Guid id, DateTime runAtUtc)
    {
        await using var ctx = await _factory.CreateDbContextAsync();

        var entity = await ctx.ReportTemplates.FirstOrDefaultAsync(x => x.Id == id);
        if (entity is null) return;   // şablon silinmiş olabilir — çalıştırmayı engellemez

        entity.LastRunAt = runAtUtc;
        await ctx.SaveChangesAsync();
    }
}
