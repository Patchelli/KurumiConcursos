using KurumiConcursos.Domain.Entities.Base;
using KurumiConcursos.Domain.Enums;

namespace KurumiConcursos.Domain.Entities;

public sealed class JourneyReferenceGoal : EntityBase
{
    public Guid UserId { get; set; }
    public long JourneyId { get; set; }
    public EReferenceMetric Metric { get; set; }
    public decimal ReferenceValue { get; set; }
    public decimal? MaximumScore { get; set; }
    public DateOnly? PersonalDeadline { get; set; }
}
