using KurumiConcursos.Domain.Entities;
using KurumiConcursos.Infra.Interfaces.RepositoryContracts;
using KurumiConcursos.Infra.ORM.Context;
using Microsoft.EntityFrameworkCore;

namespace KurumiConcursos.Infra.Repositories;

public sealed class JourneySubjectGroupRepository(ApplicationContext context) : IJourneySubjectGroupRepository
{
    public async Task<IList<JourneySubjectGroup>> FindAllAsync(Guid userId, long journeyId, bool tracking = false)
    {
        IQueryable<JourneySubjectGroup> query = context.Set<JourneySubjectGroup>().Include(x => x.Areas);
        if (!tracking) query = query.AsNoTracking();
        return await query.Where(x => x.UserId == userId && x.JourneyId == journeyId)
            .OrderBy(x => x.Order).ThenBy(x => x.Id).ToListAsync();
    }

    public Task<JourneySubjectGroup?> FindAsync(long id, Guid userId, bool tracking = false)
    {
        IQueryable<JourneySubjectGroup> query = context.Set<JourneySubjectGroup>().Include(x => x.Areas);
        if (!tracking) query = query.AsNoTracking();
        return query.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
    }

    public async Task<bool> SaveAsync(JourneySubjectGroup entity)
    {
        await context.Set<JourneySubjectGroup>().AddAsync(entity);
        return await context.SaveChangesAsync() > 0;
    }

    public Task<bool> UpdateAsync(JourneySubjectGroup entity)
    {
        context.Set<JourneySubjectGroup>().Update(entity);
        return SaveChangesAsync();
    }

    public Task<bool> DeleteAsync(JourneySubjectGroup entity)
    {
        context.Set<JourneySubjectGroup>().Remove(entity);
        return SaveChangesAsync();
    }

    private async Task<bool> SaveChangesAsync() => await context.SaveChangesAsync() > 0;
}
