using KurumiConcursos.ApplicationService.DataTransferObjects;
using KurumiConcursos.Domain.ValueObjects;

namespace KurumiConcursos.ApplicationService.Interfaces.ServiceContracts;
public interface IJourneyTrajectoryService
{
    Task<bool> SaveGoalAsync(JourneyReferenceGoalRequest request, UserCredential credential);
    Task<JourneyTrajectoryResponse?> GetAsync(long journeyId, UserCredential credential);
    Task RefreshSnapshotAsync(Guid userId, long journeyId);
}
