using KurumiConcursos.Domain.Entities.Base;

namespace KurumiConcursos.Domain.Entities;

public sealed class JourneyTrajectorySnapshot : EntityBase
{
    public Guid UserId { get; set; }
    public long JourneyId { get; set; }
    public DateOnly? ExamDate { get; set; }
    public DateOnly? UsedDeadline { get; set; }
    public string? DeadlineKind { get; set; }
    public string FormulaVersion { get; set; } = "trajectory-linear-v1";
    public string InputSnapshotJson { get; set; } = "{}";
    public string ResultJson { get; set; } = "{}";
}
