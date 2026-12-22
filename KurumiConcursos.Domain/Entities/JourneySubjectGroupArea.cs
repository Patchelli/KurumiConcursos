using KurumiConcursos.Domain.Entities.Base;

namespace KurumiConcursos.Domain.Entities;

public sealed class JourneySubjectGroupArea : EntityBase
{
    public long JourneySubjectGroupId { get; set; }
    public JourneySubjectGroup Group { get; set; } = null!;
    public long KnowledgeAreaId { get; set; }
}
