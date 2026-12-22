using KurumiConcursos.Domain.Entities;
using KurumiConcursos.Infra.ORM.EntitiesMapping.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KurumiConcursos.Infra.ORM.EntitiesMapping;
public sealed class JourneySubjectGroupAreaMapping : MappingBase, IEntityTypeConfiguration<JourneySubjectGroupArea>
{
    public void Configure(EntityTypeBuilder<JourneySubjectGroupArea> b)
    {
        b.ToTable("journey_subject_group_area", Schema); MappingColumns.Base(b);
        b.Property(x => x.JourneySubjectGroupId).HasColumnName("journey_subject_group_id"); b.Property(x => x.KnowledgeAreaId).HasColumnName("knowledge_area_id");
        b.HasIndex(x => new { x.JourneySubjectGroupId, x.KnowledgeAreaId }).IsUnique();
        b.HasOne(x => x.Group).WithMany(x => x.Areas).HasForeignKey(x => x.JourneySubjectGroupId).OnDelete(DeleteBehavior.Cascade);
    }
}
