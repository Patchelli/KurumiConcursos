using KurumiConcursos.Domain.Entities;
using KurumiConcursos.Infra.ORM.EntitiesMapping.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KurumiConcursos.Infra.ORM.EntitiesMapping;
public sealed class JourneySubjectGroupMapping : MappingBase, IEntityTypeConfiguration<JourneySubjectGroup>
{
    public void Configure(EntityTypeBuilder<JourneySubjectGroup> b)
    {
        b.ToTable("journey_subject_group", Schema); MappingColumns.Base(b);
        b.Property(x => x.UserId).HasColumnName("user_id"); b.Property(x => x.JourneyId).HasColumnName("journey_id");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(120); b.Property(x => x.Order).HasColumnName("display_order");
        b.Property(x => x.MinimumPercentage).HasColumnName("minimum_percentage").HasPrecision(5, 2); b.Property(x => x.MinimumMetric).HasColumnName("minimum_metric");
        b.HasIndex(x => new { x.UserId, x.JourneyId, x.Name }).IsUnique();
    }
}
