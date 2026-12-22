using KurumiConcursos.ApplicationService.DataTransferObjects;
using KurumiConcursos.Domain.Entities;
using KurumiConcursos.Domain.Enums;

namespace KurumiConcursos.ApplicationService.Services.JourneySubjectGroupServices;

/// <summary>Calcula somente acertos simples. Pontuação ponderada depende de regra oficial ainda não modelada.</summary>
public static class JourneySubjectGroupEvaluator
{
    public static JourneySubjectGroupAssessmentResponse Evaluate(JourneySubjectGroup group,
        IReadOnlyDictionary<long, KnowledgeArea> journeyAreas, MockAssessment assessment)
    {
        var areaIds = group.Areas.Select(x => x.KnowledgeAreaId).Distinct().ToList();
        var reasons = new List<string>();
        var groupAreas = areaIds.Where(journeyAreas.ContainsKey).Select(id => journeyAreas[id]).ToList();
        if (areaIds.Count == 0) reasons.Add("O grupo ainda não possui disciplinas configuradas.");
        if (groupAreas.Count != areaIds.Count) reasons.Add("Há disciplinas do grupo que não pertencem mais à jornada.");

        var details = assessment.Breakdown.Where(x => areaIds.Contains(x.KnowledgeAreaId)).ToList();
        var evaluated = details.Where(x => x.TotalQuestions > 0).Select(x => x.KnowledgeAreaId).Distinct().ToList();
        var missing = areaIds.Except(evaluated).ToList();
        var registered = details.Sum(x => x.TotalQuestions);
        var valid = details.Sum(x => Math.Max(0, x.TotalQuestions - x.VoidedQuestions));
        var correct = details.Sum(x => x.CorrectAnswers);
        var invalid = details.Any(x => x.VoidedQuestions < 0 || x.CorrectAnswers < 0 || x.CorrectAnswers + x.VoidedQuestions > x.TotalQuestions);
        if (invalid) reasons.Add("O detalhamento possui totais inválidos.");

        var expectedAvailable = groupAreas.Count == areaIds.Count && groupAreas.All(x => x.ExpectedQuestions is > 0);
        var expectedTotal = expectedAvailable ? groupAreas.Sum(x => x.ExpectedQuestions!.Value) : 0;
        if (!expectedAvailable && areaIds.Count > 0) reasons.Add("A quantidade esperada de questões não está configurada para todas as disciplinas do grupo.");
        var matchesExpected = expectedAvailable && missing.Count == 0 && details.GroupBy(x => x.KnowledgeAreaId).All(x =>
            journeyAreas[x.Key].ExpectedQuestions == x.Sum(y => y.TotalQuestions)) && registered == expectedTotal;
        var scope = areaIds.Count == 0 || invalid || !expectedAvailable ? "Unknown" : matchesExpected ? "Complete" : "Partial";
        if (scope == "Partial") reasons.Add("O simulado não cobre toda a composição configurada para este grupo.");
        if (scope == "Unknown" && details.Count > 0) reasons.Add("Não foi possível confirmar a abrangência do grupo.");

        decimal? accuracy = valid > 0 && !invalid ? Math.Round(correct * 100m / valid, 4) : null;
        if (valid == 0 && details.Count > 0) reasons.Add("Não há questões válidas no detalhamento do grupo.");
        decimal? weighted = null;
        if (group.MinimumMetric == EGroupMinimumMetric.WeightedScorePercentage)
            reasons.Add("A pontuação ponderada não pode ser verificada sem regra oficial de pontuação.");

        var status = details.Count == 0 ? "NotEvaluated"
            : scope != "Complete" ? "Partial"
            : group.MinimumPercentage is null ? "NoMinimum"
            : group.MinimumMetric != EGroupMinimumMetric.SimpleAccuracyPercentage ? "MetricIncompatible"
            : accuracy >= group.MinimumPercentage ? "MinimumMet" : "MinimumNotMet";
        decimal? difference = group.MinimumMetric == EGroupMinimumMetric.SimpleAccuracyPercentage && accuracy.HasValue && group.MinimumPercentage.HasValue
            ? Math.Round(accuracy.Value - group.MinimumPercentage.Value, 4) : null;
        return new(group.Id, group.Name, group.MinimumMetric, group.MinimumPercentage, registered, valid, correct, accuracy, weighted,
            difference, scope, status, evaluated, missing, reasons);
    }
}
