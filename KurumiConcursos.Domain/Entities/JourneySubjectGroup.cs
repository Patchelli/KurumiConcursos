using KurumiConcursos.Domain.Entities.Base;
using KurumiConcursos.Domain.Enums;

namespace KurumiConcursos.Domain.Entities;

public sealed class JourneySubjectGroup : EntityBase
{
    public Guid UserId { get; set; }
    public long JourneyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Order { get; set; }
    public decimal? MinimumPercentage { get; set; }
    public EGroupMinimumMetric MinimumMetric { get; set; } = EGroupMinimumMetric.SimpleAccuracyPercentage;
    public ICollection<JourneySubjectGroupArea> Areas { get; set; } = [];
}
