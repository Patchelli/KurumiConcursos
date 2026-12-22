using KurumiConcursos.Domain.Entities;
using KurumiConcursos.Infra.Interfaces.RepositoryContracts;
using KurumiConcursos.Infra.ORM.Context;
using Microsoft.EntityFrameworkCore;

namespace KurumiConcursos.Infra.Repositories;

public sealed class JourneyTrajectoryRepository(ApplicationContext context) : IJourneyTrajectoryRepository
{
    public Task<JourneyReferenceGoal?> FindGoalAsync(Guid u, long j, bool tracking = false) =>
        (tracking ? context.Set<JourneyReferenceGoal>() : context.Set<JourneyReferenceGoal>().AsNoTracking()).FirstOrDefaultAsync(x => x.UserId == u && x.JourneyId == j);
    public async Task<bool> SaveGoalAsync(JourneyReferenceGoal e) { await context.AddAsync(e); return await context.SaveChangesAsync() > 0; }
    public Task<bool> UpdateGoalAsync(JourneyReferenceGoal e) { context.Update(e); return SaveAsync(); }
    public async Task<bool> SaveSnapshotAsync(JourneyTrajectorySnapshot e) { await context.AddAsync(e); return await context.SaveChangesAsync() > 0; }
    public async Task<IList<JourneyTrajectorySnapshot>> FindSnapshotsAsync(Guid u, long j) => await context.Set<JourneyTrajectorySnapshot>().AsNoTracking().Where(x => x.UserId == u && x.JourneyId == j).OrderByDescending(x => x.CreationDate).ToListAsync();
    private async Task<bool> SaveAsync() => await context.SaveChangesAsync() > 0;
}
