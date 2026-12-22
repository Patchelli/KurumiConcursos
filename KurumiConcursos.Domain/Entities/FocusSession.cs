using KurumiConcursos.Domain.Entities.Base;
using KurumiConcursos.Domain.Enums;

namespace KurumiConcursos.Domain.Entities;

public sealed class FocusSession : EntityBase
{
    public Guid UserId { get; set; }
    public long JourneyId { get; set; }
    public long? KnowledgeAreaId { get; set; }
    public long? SyllabusNodeId { get; set; }
    public DateOnly StudyDate { get; set; }
    public int DurationSeconds { get; set; }
    public EStudyActivityType ActivityType { get; set; } = EStudyActivityType.Unclassified;
    public string? Notes { get; set; }
}
