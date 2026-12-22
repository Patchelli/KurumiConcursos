using KurumiConcursos.ApplicationService.DataTransferObjects;
using KurumiConcursos.ApplicationService.Interfaces.ServiceContracts;
using KurumiConcursos.Domain.Entities;
using KurumiConcursos.Domain.Interface;
using KurumiConcursos.Domain.ValueObjects;
using KurumiConcursos.Infra.Interfaces.RepositoryContracts;

namespace KurumiConcursos.ApplicationService.Services.JourneySubjectGroupServices;

public sealed class JourneySubjectGroupService(
    IJourneySubjectGroupRepository groups,
    IJourneyRepository journeys,
    IMockAssessmentRepository assessments,
    INotificationHandler notifications) : IJourneySubjectGroupService
{
    public async Task<IList<JourneySubjectGroupResponse>?> GetAsync(long journeyId, UserCredential credential)
    {
        var journey = await journeys.FindByIdAsync(journeyId, credential.UserId, CancellationToken.None, true);
        if (journey is null) return null;
        var all = await groups.FindAllAsync(credential.UserId, journeyId);
        return all.Select(x => ToResponse(x, journey.KnowledgeAreas)).ToList();
    }

    public async Task<JourneySubjectGroupResponse?> CreateAsync(JourneySubjectGroupSaveRequest request, UserCredential credential)
    {
        var journey = await GetValidJourneyAsync(request, credential);
        if (journey is null) return null;
        var entity = new JourneySubjectGroup { UserId = credential.UserId };
        Map(request, entity);
        if (!await groups.SaveAsync(entity)) return null;
        return ToResponse(entity, journey.KnowledgeAreas);
    }

    public async Task<JourneySubjectGroupResponse?> UpdateAsync(long id, JourneySubjectGroupSaveRequest request, UserCredential credential)
    {
        var entity = await groups.FindAsync(id, credential.UserId, true);
        if (entity is null || entity.JourneyId != request.JourneyId) return null;
        var journey = await GetValidJourneyAsync(request, credential);
        if (journey is null) return null;
        Map(request, entity);
        entity.LastUpdateDate = DateTimeOffset.UtcNow;
        if (!await groups.UpdateAsync(entity)) return null;
        return ToResponse(entity, journey.KnowledgeAreas);
    }

    public async Task<bool> DeleteAsync(long id, UserCredential credential)
    {
        var entity = await groups.FindAsync(id, credential.UserId, true);
        return entity is not null && await groups.DeleteAsync(entity);
    }

    public async Task<IList<JourneySubjectGroupAssessmentResponse>?> GetAssessmentResultsAsync(long journeyId, long assessmentId, UserCredential credential)
    {
        var journey = await journeys.FindByIdAsync(journeyId, credential.UserId, CancellationToken.None, true);
        if (journey is null) return null;
        var assessment = await assessments.FindAsync(x => x.Id == assessmentId && x.JourneyId == journeyId && x.UserId == credential.UserId);
        if (assessment is null) return null;
        var areas = journey.KnowledgeAreas.ToDictionary(x => x.Id);
        return (await groups.FindAllAsync(credential.UserId, journeyId)).Select(x => JourneySubjectGroupEvaluator.Evaluate(x, areas, assessment)).ToList();
    }

    public async Task<IList<JourneySubjectGroupHistoryResponse>?> GetHistoryAsync(long journeyId, UserCredential credential)
    {
        var journey = await journeys.FindByIdAsync(journeyId, credential.UserId, CancellationToken.None, true);
        if (journey is null) return null;
        var areas = journey.KnowledgeAreas.ToDictionary(x => x.Id);
        var allGroups = await groups.FindAllAsync(credential.UserId, journeyId);
        var allAssessments = await assessments.FindAllAsync(x => x.JourneyId == journeyId && x.UserId == credential.UserId);
        return allGroups.Select(group => new JourneySubjectGroupHistoryResponse(group.Id, group.Name,
            allAssessments.OrderBy(x => x.AssessmentDate).ThenBy(x => x.Id).Select(assessment =>
            {
                var result = JourneySubjectGroupEvaluator.Evaluate(group, areas, assessment);
                return new JourneySubjectGroupHistoryPointResponse(assessment.Id, assessment.AssessmentDate,
                    result.SimpleAccuracy, result.ValidQuestions, result.Scope, result.Status);
            }).ToList())).ToList();
    }

    private async Task<ExamJourney?> GetValidJourneyAsync(JourneySubjectGroupSaveRequest request, UserCredential credential)
    {
        if (request.JourneyId <= 0 || string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 120 || request.Order < 0 ||
            request.MinimumPercentage is < 0 or > 100)
        {
            notifications.CreateNotification("Grupos de disciplinas", "Confira o nome, a ordem e o percentual mínimo do grupo.");
            return null;
        }
        var journey = await journeys.FindByIdAsync(request.JourneyId, credential.UserId, CancellationToken.None, true);
        if (journey is null) return null;
        var requested = request.KnowledgeAreaIds.Distinct().ToList();
        if (requested.Count != request.KnowledgeAreaIds.Count || requested.Any(id => !journey.KnowledgeAreas.Any(x => x.Id == id)))
        {
            notifications.CreateNotification("Grupos de disciplinas", "As disciplinas selecionadas devem pertencer à jornada.");
            return null;
        }
        return journey;
    }

    private static void Map(JourneySubjectGroupSaveRequest request, JourneySubjectGroup entity)
    {
        entity.JourneyId = request.JourneyId;
        entity.Name = request.Name.Trim();
        entity.Order = request.Order;
        entity.MinimumPercentage = request.MinimumPercentage;
        entity.MinimumMetric = request.MinimumMetric;
        entity.Areas = request.KnowledgeAreaIds.Distinct().Select(id => new JourneySubjectGroupArea { KnowledgeAreaId = id }).ToList();
    }

    private static JourneySubjectGroupResponse ToResponse(JourneySubjectGroup group, IEnumerable<KnowledgeArea> areas)
    {
        var byId = areas.ToDictionary(x => x.Id);
        return new(group.Id, group.JourneyId, group.Name, group.Order, group.MinimumPercentage, group.MinimumMetric,
            group.Areas.Where(x => byId.ContainsKey(x.KnowledgeAreaId)).Select(x => new JourneySubjectGroupAreaResponse(
                x.KnowledgeAreaId, byId[x.KnowledgeAreaId].Title, byId[x.KnowledgeAreaId].ExpectedQuestions)).ToList());
    }
}
