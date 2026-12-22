using KurumiConcursos.Domain.Entities;

namespace KurumiConcursos.Infra.Interfaces.RepositoryContracts;

public interface IJourneySubjectGroupRepository
{
    Task<IList<JourneySubjectGroup>> FindAllAsync(Guid userId, long journeyId, bool tracking = false);
    Task<JourneySubjectGroup?> FindAsync(long id, Guid userId, bool tracking = false);
    Task<bool> SaveAsync(JourneySubjectGroup entity);
    Task<bool> UpdateAsync(JourneySubjectGroup entity);
    Task<bool> DeleteAsync(JourneySubjectGroup entity);
}
