using KurumiConcursos.ApplicationService.DataTransferObjects;
using KurumiConcursos.Domain.ValueObjects;

namespace KurumiConcursos.ApplicationService.Interfaces.ServiceContracts;

public interface IJourneySubjectGroupService
{
    Task<IList<JourneySubjectGroupResponse>?> GetAsync(long journeyId, UserCredential credential);
    Task<JourneySubjectGroupResponse?> CreateAsync(JourneySubjectGroupSaveRequest request, UserCredential credential);
    Task<JourneySubjectGroupResponse?> UpdateAsync(long id, JourneySubjectGroupSaveRequest request, UserCredential credential);
    Task<bool> DeleteAsync(long id, UserCredential credential);
    Task<IList<JourneySubjectGroupAssessmentResponse>?> GetAssessmentResultsAsync(long journeyId, long assessmentId, UserCredential credential);
    Task<IList<JourneySubjectGroupHistoryResponse>?> GetHistoryAsync(long journeyId, UserCredential credential);
}
