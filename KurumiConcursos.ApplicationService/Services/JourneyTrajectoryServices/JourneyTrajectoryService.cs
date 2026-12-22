using System.Text.Json;
using KurumiConcursos.ApplicationService.DataTransferObjects;
using KurumiConcursos.ApplicationService.Interfaces.ServiceContracts;
using KurumiConcursos.Domain.Entities;
using KurumiConcursos.Domain.Enums;
using KurumiConcursos.Domain.Interface;
using KurumiConcursos.Domain.ValueObjects;
using KurumiConcursos.Infra.Interfaces.RepositoryContracts;

namespace KurumiConcursos.ApplicationService.Services.JourneyTrajectoryServices;

public sealed class JourneyTrajectoryService(
    IJourneyTrajectoryRepository store,
    IJourneyRepository journeys,
    IMockAssessmentRepository assessments,
    INotificationHandler notifications) : IJourneyTrajectoryService
{
    private const int MinDays = 14, Warn = 21, Stop = 42, RecentAssessmentCount = 2;
    private const decimal BayesianPriorAlpha = 2m, BayesianPriorBeta = 2m;
    private const string BayesianMethodVersion = "beta-binomial-v1", TrajectoryMethodVersion = "linear-regression-v1";

    public async Task<bool> SaveGoalAsync(JourneyReferenceGoalRequest request, UserCredential credential)
    {
        var invalid = request.JourneyId <= 0 || request.ReferenceValue < 0 ||
                      request.PersonalDeadline is { } deadline && deadline <= Today() ||
                      request.Metric == EReferenceMetric.SimpleAccuracyPercentage && request.ReferenceValue > 100 ||
                      request.Metric == EReferenceMetric.Points &&
                      (!request.MaximumScore.HasValue || request.MaximumScore <= 0 || request.ReferenceValue > request.MaximumScore);
        if (invalid)
            return notifications.CreateNotification("Rota", "Meta inválida.");
        if (await journeys.FindByIdAsync(request.JourneyId, credential.UserId, CancellationToken.None) is null)
            return false;

        var goal = await store.FindGoalAsync(credential.UserId, request.JourneyId, true) ??
                   new JourneyReferenceGoal { UserId = credential.UserId, JourneyId = request.JourneyId };
        goal.Metric = request.Metric;
        goal.ReferenceValue = request.ReferenceValue;
        goal.MaximumScore = request.MaximumScore;
        goal.PersonalDeadline = request.PersonalDeadline;
        goal.LastUpdateDate = DateTimeOffset.UtcNow;
        var saved = goal.Id == 0 ? await store.SaveGoalAsync(goal) : await store.UpdateGoalAsync(goal);
        if (saved) await RefreshSnapshotAsync(credential.UserId, request.JourneyId);
        return saved;
    }

    public async Task<JourneyTrajectoryResponse?> GetAsync(long journeyId, UserCredential credential)
    {
        var journey = await journeys.FindByIdAsync(journeyId, credential.UserId, CancellationToken.None, true);
        if (journey is null) return null;
        var goal = await store.FindGoalAsync(credential.UserId, journeyId);
        var items = await assessments.FindAllAsync(x => x.UserId == credential.UserId && x.JourneyId == journeyId);
        return Build(journeyId, goal, journey.ExamDate, journey.KnowledgeAreas, items);
    }

    public async Task RefreshSnapshotAsync(Guid userId, long journeyId)
    {
        var journey = await journeys.FindByIdAsync(journeyId, userId, CancellationToken.None, true);
        if (journey is null) return;
        var goal = await store.FindGoalAsync(userId, journeyId);
        var items = await assessments.FindAllAsync(x => x.UserId == userId && x.JourneyId == journeyId);
        var result = Build(journeyId, goal, journey.ExamDate, journey.KnowledgeAreas, items);
        await store.SaveSnapshotAsync(new JourneyTrajectorySnapshot
        {
            UserId = userId, JourneyId = journeyId, ExamDate = journey.ExamDate,
            UsedDeadline = journey.ExamDate ?? goal?.PersonalDeadline,
            DeadlineKind = journey.ExamDate.HasValue ? "OfficialExam" : goal?.PersonalDeadline.HasValue == true ? "Personal" : null,
            InputSnapshotJson = BuildInputSnapshotJson(goal, items),
            ResultJson = JsonSerializer.Serialize(result)
        });
    }

    private static string BuildInputSnapshotJson(JourneyReferenceGoal? goal, IEnumerable<MockAssessment> items) =>
        JsonSerializer.Serialize(new
        {
            goal = goal is null ? null : new
            {
                goal.Metric,
                goal.ReferenceValue,
                goal.MaximumScore,
                goal.PersonalDeadline
            },
            assessments = items.Select(assessment => new
            {
                assessment.Id,
                assessment.AssessmentDate,
                assessment.Score,
                assessment.TotalQuestions,
                assessment.CorrectAnswers,
                breakdown = assessment.Breakdown.Select(item => new
                {
                    item.KnowledgeAreaId,
                    item.TotalQuestions,
                    item.CorrectAnswers,
                    item.VoidedQuestions,
                    item.ErrorReasonsJson,
                    item.Notes
                })
            })
        });

    private static JourneyTrajectoryResponse Build(long journeyId, JourneyReferenceGoal? goal, DateOnly? examDate,
        ICollection<KnowledgeArea> areas, IList<MockAssessment> items)
    {
        var reasons = new List<string>();
        var warnings = new List<string>();
        var usableItems = items.Where(item => item.AssessmentDate <= Today()).ToList();
        if (usableItems.Count != items.Count) warnings.Add("Simulados com data futura foram ignorados na análise.");
        var expected = areas.Where(x => x.ExpectedQuestions > 0).Select(x => x.Id).ToHashSet();
        if (expected.Count != areas.Count) warnings.Add("Composição da prova não verificável.");
        var views = usableItems.Where(x => x.Score.HasValue).Select(x => Scope(x, areas)).OrderBy(x => x.Date).ToList();
        var areaResults = BuildAreaResults(areas, usableItems);
        var generalEstimate = BuildGeneralEstimate(areas, areaResults);
        var generalHistory = usableItems.Select(item => item.AssessmentDate).Distinct().Order().Select(date =>
        {
            var evidenceAtDate = BuildAreaResults(areas, usableItems.Where(item => item.AssessmentDate <= date));
            var estimateAtDate = BuildGeneralEstimate(areas, evidenceAtDate);
            return new JourneyTrajectoryGeneralEstimateHistoryResponse(date, estimateAtDate.Accuracy,
                estimateAtDate.Coverage, estimateAtDate.IsPartial, true);
        }).ToList();
        var complete = generalHistory.Where(x => !x.IsPartial && x.Accuracy.HasValue).ToList();
        if (views.Any(x => x.Scope != "Complete"))
            warnings.Add("Simulados parciais atualizam as disciplinas avaliadas, mas não são exibidos como resultado observado completo.");
        if (usableItems.Any(item => item.Breakdown.Count > 0 &&
                                    item.Breakdown.Sum(detail => detail.TotalQuestions) == item.TotalQuestions &&
                                    item.Breakdown.Sum(detail => detail.CorrectAnswers) != item.CorrectAnswers))
            warnings.Add("Os acertos do detalhamento não conferem com o total do simulado; esse resultado não é considerado completo.");
        if (goal is null) reasons.Add("Meta não configurada.");
        if (goal?.Metric == EReferenceMetric.Points) reasons.Add("Meta em pontos incompatível com percentual simples.");
        var last = views.Where(x => x.Scope == "Complete").LastOrDefault();
        if (complete.Count == 0) reasons.Add("Nenhuma estimativa geral completa verificável.");
        if (last is not null && Today().DayNumber - last.Date.DayNumber > Warn) warnings.Add("Último simulado completo desatualizado.");
        var usable = complete.Count >= 3 && complete.Select(x => x.Date).Distinct().Count() == complete.Count &&
                     complete[^1].Date.DayNumber - complete[0].Date.DayNumber >= MinDays &&
                     Today().DayNumber - complete[^1].Date.DayNumber <= Stop;
        decimal? estimate = null, trend = null;
        DateOnly? goalDate = null;
        if (usable)
        {
            var xs = complete.Select(x => (x.Date.DayNumber - complete[0].Date.DayNumber) / 7m).ToArray();
            var ys = complete.Select(x => x.Accuracy!.Value).ToArray();
            var meanX = xs.Average(); var meanY = ys.Average();
            var denominator = xs.Sum(x => (x - meanX) * (x - meanX));
            if (denominator == 0) usable = false;
            else
            {
                trend = xs.Zip(ys).Sum(x => (x.First - meanX) * (x.Second - meanY)) / denominator;
                estimate = meanY - trend * meanX + trend * ((Today().DayNumber - complete[0].Date.DayNumber) / 7m);
                if (estimate is < 0 or > 100) { estimate = null; usable = false; reasons.Add("Extrapolação até hoje fora da escala."); }
                else if (goal?.Metric == EReferenceMetric.SimpleAccuracyPercentage && trend > 0 && estimate < goal.ReferenceValue)
                    goalDate = Today().AddDays((int)Math.Ceiling((goal.ReferenceValue - estimate.Value) / trend.Value * 7));
            }
        }
        var projections = new List<JourneyTrajectoryProjectionResponse>();
        AddProjection("OfficialExam", examDate);
        AddProjection("Personal", goal?.PersonalDeadline);
        var firstDate = complete.FirstOrDefault()?.Date;
        var explanationPoints = complete.Select(point => new JourneyTrajectoryTrendPointResponse(point.Date, point.Accuracy!.Value,
            firstDate is null ? 0 : (point.Date.DayNumber - firstDate.Value.DayNumber) / 7m, point.IsReconstructed)).ToList();
        var unavailable = usable ? null : complete.Count < 3 ? "São necessários pelo menos três pontos completos." :
            complete.Select(x => x.Date).Distinct().Count() != complete.Count ? "São necessárias datas distintas." :
            complete.Count > 0 && complete[^1].Date.DayNumber - complete[0].Date.DayNumber < MinDays ? "O período mínimo é de 14 dias." :
            "A evidência mais recente está desatualizada ou a linha não pôde ser ajustada.";
        var explanation = new JourneyTrajectoryCalculationExplanationResponse(TrajectoryMethodVersion, Today(), 3, MinDays, Stop,
            "Estimativas gerais completas, com datas distintas e composição coberta por evidências.",
            "linhaHoje = intercepto + tendência × semanas; projeção = linhaHoje + tendência × semanasRestantes.",
            explanationPoints, estimate, trend, usable, unavailable);
        return new(journeyId, goal?.Metric, goal?.ReferenceValue, goal?.MaximumScore, examDate, goal?.PersonalDeadline, last?.Score,
            last?.Date, estimate, trend, goalDate, projections, views, areaResults, generalEstimate, generalHistory, reasons, warnings, explanation);

        void AddProjection(string kind, DateOnly? deadline)
        {
            var projectionReasons = new List<string>(); decimal? score = null, required = null;
            if (!usable) projectionReasons.Add("Dados insuficientes.");
            else if (deadline is null) projectionReasons.Add("Data não cadastrada.");
            else if (deadline <= Today()) projectionReasons.Add("Data deve ser futura.");
            else
            {
                var weeks = (deadline.Value.DayNumber - Today().DayNumber) / 7m;
                var raw = estimate!.Value + trend!.Value * weeks;
                if (raw is < 0 or > 100) projectionReasons.Add("Extrapolação fora da escala.");
                else { score = raw; if (goal?.Metric == EReferenceMetric.SimpleAccuracyPercentage && estimate < goal.ReferenceValue) required = (goal.ReferenceValue - estimate.Value) / weeks; }
            }
            projections.Add(new(kind, deadline, score, required, score.HasValue, projectionReasons));
        }
    }

    private static JourneyTrajectoryGeneralEstimateResponse BuildGeneralEstimate(
        IEnumerable<KnowledgeArea> areas, IReadOnlyList<JourneyTrajectoryAreaResponse> evidence)
    {
        var configured = areas.Where(area => area.ExpectedQuestions is > 0).ToList();
        var warnings = new List<string>();
        if (configured.Count == 0 || configured.Count != areas.Count())
        {
            warnings.Add("Quantidade esperada de questões não está configurada para todas as disciplinas.");
            return new(null, null, true, [], areas.Select(area => area.Id).ToList(), warnings);
        }

        var byArea = evidence.ToDictionary(area => area.KnowledgeAreaId);
        var withEvidence = configured.Where(area => byArea[area.Id].EstimatedAccuracy.HasValue).ToList();
        var withoutEvidence = configured.Where(area => !byArea[area.Id].EstimatedAccuracy.HasValue).ToList();
        var totalQuestions = configured.Sum(area => area.ExpectedQuestions!.Value);
        var coveredQuestions = withEvidence.Sum(area => area.ExpectedQuestions!.Value);
        if (coveredQuestions == 0)
        {
            warnings.Add("Não há evidências disciplinares para estimar o desempenho geral.");
            return new(null, 0, true, [], withoutEvidence.Select(area => area.Id).ToList(), warnings);
        }

        var accuracy = withEvidence.Sum(area => byArea[area.Id].EstimatedAccuracy!.Value * area.ExpectedQuestions!.Value) / coveredQuestions;
        var partial = coveredQuestions != totalQuestions;
        if (partial) warnings.Add("Estimativa parcial: disciplinas sem evidência não receberam valor zero.");
        warnings.Add("Estimativa usa percentual simples de acertos e exclui anuladas do denominador disciplinar.");
        return new(Math.Round(accuracy, 2), Math.Round(coveredQuestions * 100m / totalQuestions, 2), partial,
            withEvidence.Select(area => area.Id).ToList(), withoutEvidence.Select(area => area.Id).ToList(), warnings);
    }

    private static IReadOnlyList<JourneyTrajectoryAreaResponse> BuildAreaResults(
        IEnumerable<KnowledgeArea> areas, IEnumerable<MockAssessment> assessments)
    {
        var today = Today();
        return areas.OrderBy(area => area.Order).Select(area =>
        {
            var history = assessments.SelectMany(assessment => assessment.Breakdown
                    .Where(item => item.KnowledgeAreaId == area.Id)
                    .Select(item => new JourneyTrajectoryAreaEvidenceResponse(
                        assessment.Id, assessment.AssessmentDate, item.TotalQuestions, item.CorrectAnswers,
                        item.VoidedQuestions, Accuracy(item.CorrectAnswers, item.TotalQuestions - item.VoidedQuestions))))
                .OrderBy(item => item.Date).ThenBy(item => item.AssessmentId).ToList();
            var valid = history.Sum(item => Math.Max(0, item.TotalQuestions - item.VoidedQuestions));
            var correct = history.Sum(item => item.CorrectAnswers);
            var warnings = new List<string>();
            if (history.Count == 0) warnings.Add("Sem evidência em simulados.");
            if (valid is > 0 and < 10) warnings.Add("Evidência limitada: menos de 10 questões válidas.");
            if (history.LastOrDefault() is { } latest && today.DayNumber - latest.Date.DayNumber > Warn)
                warnings.Add("Última evidência está desatualizada.");
            if (history.Any(item => item.CorrectAnswers + item.VoidedQuestions > item.TotalQuestions))
                warnings.Add("Registro de questões inconsistente.");
            var last = history.LastOrDefault();
            var recentEvidence = history.Where(item => item.Accuracy.HasValue).TakeLast(RecentAssessmentCount).ToList();
            var recentValid = recentEvidence.Sum(item => Math.Max(0, item.TotalQuestions - item.VoidedQuestions));
            var recentCorrect = recentEvidence.Sum(item => item.CorrectAnswers);
            var hasEvidence = valid > 0;
            decimal? posteriorAlpha = hasEvidence ? BayesianPriorAlpha + correct : null;
            decimal? posteriorBeta = hasEvidence ? BayesianPriorBeta + valid - correct : null;
            var bayesian = new JourneyTrajectoryBayesianEstimateResponse(hasEvidence, BayesianPriorAlpha, BayesianPriorBeta,
                posteriorAlpha, posteriorBeta, posteriorAlpha is null ? null : Math.Round(posteriorAlpha.Value * 100m / (posteriorAlpha.Value + posteriorBeta!.Value), 6),
                BayesianMethodVersion, "Prior Beta(2,2); questões anuladas não entram no denominador.");
            var recent = new JourneyTrajectoryRecentPerformanceResponse(Accuracy(recentCorrect, recentValid), recentEvidence.Count,
                "Últimos dois registros válidos da disciplina, ordenados por data de realização.", recentEvidence.Count == RecentAssessmentCount && recentValid > 0);
            return new JourneyTrajectoryAreaResponse(area.Id, area.Title, history, valid, correct,
                last?.Date, Accuracy(correct, valid), warnings, bayesian, last?.Accuracy, recent);
        }).ToList();
    }

    private static decimal? Accuracy(int correct, int validQuestions) => validQuestions <= 0
        ? null
        : Math.Round(correct * 100m / validQuestions, 2);

    private static JourneyTrajectoryAssessmentResponse Scope(MockAssessment assessment, ICollection<KnowledgeArea> areas)
    {
        var expected = areas.Where(area => area.ExpectedQuestions > 0)
            .ToDictionary(area => area.Id, area => area.ExpectedQuestions!.Value);
        var covered = assessment.Breakdown.Select(x => x.KnowledgeAreaId).Distinct().ToList();
        var missing = expected.Keys.Except(covered).ToList();
        var unexpected = covered.Except(expected.Keys).Any();
        var configured = expected.Count == areas.Count && areas.Count > 0;
        var totalsMatch = assessment.Breakdown.Sum(x => x.TotalQuestions) == assessment.TotalQuestions;
        var correctAnswersMatch = assessment.Breakdown.Sum(item => item.CorrectAnswers) == assessment.CorrectAnswers;
        var compositionMatches = correctAnswersMatch && assessment.Breakdown.Count == expected.Count &&
            assessment.Breakdown.All(item => expected.TryGetValue(item.KnowledgeAreaId, out var expectedQuestions) &&
                                         item.TotalQuestions == expectedQuestions) &&
            assessment.Breakdown.GroupBy(item => item.KnowledgeAreaId).All(group => group.Count() == 1);
        var scope = !configured || assessment.Breakdown.Count == 0 ? "Unknown" :
            missing.Count > 0 || unexpected || !totalsMatch || !compositionMatches ? "Partial" : "Complete";
        return new(assessment.Id, assessment.AssessmentDate, assessment.Score!.Value, scope, covered, missing);
    }

    private static DateOnly Today() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow, "America/Sao_Paulo").DateTime);
}
