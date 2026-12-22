using KurumiConcursos.Domain.Entities;

namespace KurumiConcursos.Infra.Interfaces.RepositoryContracts;

public interface IJourneyTrajectoryRepository
{
    Task<JourneyReferenceGoal?> FindGoalAsync(Guid userId, long journeyId, bool tracking = false);
    Task<bool> SaveGoalAsync(JourneyReferenceGoal entity);
    Task<bool> UpdateGoalAsync(JourneyReferenceGoal entity);
    Task<bool> SaveSnapshotAsync(JourneyTrajectorySnapshot entity);
    Task<IList<JourneyTrajectorySnapshot>> FindSnapshotsAsync(Guid userId, long journeyId);
}
