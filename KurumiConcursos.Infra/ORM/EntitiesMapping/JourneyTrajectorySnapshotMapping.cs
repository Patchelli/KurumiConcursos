using KurumiConcursos.Domain.Entities;
using KurumiConcursos.Infra.ORM.EntitiesMapping.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KurumiConcursos.Infra.ORM.EntitiesMapping;

public sealed class JourneyTrajectorySnapshotMapping : MappingBase, IEntityTypeConfiguration<JourneyTrajectorySnapshot>
{
    public void Configure(EntityTypeBuilder<JourneyTrajectorySnapshot> b)
    {
        b.ToTable("journey_trajectory_snapshot", Schema); MappingColumns.Base(b);
        b.Property(x => x.UserId).HasColumnName("user_id"); b.Property(x => x.JourneyId).HasColumnName("journey_id"); b.Property(x => x.ExamDate).HasColumnName("exam_date");
        b.Property(x => x.UsedDeadline).HasColumnName("used_deadline"); b.Property(x => x.DeadlineKind).HasColumnName("deadline_kind").HasMaxLength(20);
        b.Property(x => x.FormulaVersion).HasColumnName("formula_version").HasMaxLength(80);
        b.Property(x => x.InputSnapshotJson).HasColumnName("input_snapshot_json").HasColumnType("jsonb"); b.Property(x => x.ResultJson).HasColumnName("result_json").HasColumnType("jsonb");
        b.HasIndex(x => new { x.UserId, x.JourneyId, x.CreationDate });
    }
}
