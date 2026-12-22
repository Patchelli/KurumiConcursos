using KurumiConcursos.Domain.Entities;
using KurumiConcursos.Infra.ORM.EntitiesMapping.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KurumiConcursos.Infra.ORM.EntitiesMapping;

public sealed class JourneyReferenceGoalMapping : MappingBase, IEntityTypeConfiguration<JourneyReferenceGoal>
{
    public void Configure(EntityTypeBuilder<JourneyReferenceGoal> b)
    {
        b.ToTable("journey_reference_goal", Schema); MappingColumns.Base(b);
        b.Property(x => x.UserId).HasColumnName("user_id"); b.Property(x => x.JourneyId).HasColumnName("journey_id");
        b.Property(x => x.Metric).HasColumnName("metric"); b.Property(x => x.ReferenceValue).HasColumnName("reference_value").HasPrecision(8, 2);
        b.Property(x => x.MaximumScore).HasColumnName("maximum_score").HasPrecision(8, 2);
        b.Property(x => x.PersonalDeadline).HasColumnName("personal_deadline");
        b.HasIndex(x => new { x.UserId, x.JourneyId }).IsUnique();
    }
}
