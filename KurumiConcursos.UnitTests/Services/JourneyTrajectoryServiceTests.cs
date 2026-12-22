using System.Reflection;
using System.Text.Json;
using KurumiConcursos.ApplicationService.DataTransferObjects;
using KurumiConcursos.ApplicationService.Services.JourneyTrajectoryServices;
using KurumiConcursos.Domain.Entities;
using KurumiConcursos.Domain.Enums;

namespace KurumiConcursos.UnitTests.Services;

public sealed class JourneyTrajectoryServiceTests
{
    [Fact]
    public void PartialAssessmentContributesAreaEvidence()
    {
        var result = Build([Area(1, "Português")], [Assessment(1, 1, 10, 6)]);
        var area = Assert.Single(result.Areas);
        Assert.Equal(60m, area.EstimatedAccuracy);
        Assert.Single(area.History);
    }

    [Fact]
    public void MultipleAssessmentsAccumulateValidQuestionsAndCorrectAnswers()
    {
        var result = Build([Area(1, "Português")], [Assessment(1, 1, 10, 6), Assessment(2, 1, 10, 8)]);
        var area = Assert.Single(result.Areas);
        Assert.Equal(20, area.ValidQuestions);
        Assert.Equal(14, area.CorrectAnswers);
        Assert.Equal(70m, area.EstimatedAccuracy);
    }

    [Fact]
    public void MissingEvidenceIsNullAndZeroCorrectIsZero()
    {
        var none = Build([Area(1, "Português")], []);
        Assert.Null(Assert.Single(none.Areas).EstimatedAccuracy);
        var zero = Build([Area(1, "Português")], [Assessment(1, 1, 10, 0)]);
        Assert.Equal(0m, Assert.Single(zero.Areas).EstimatedAccuracy);
    }

    [Fact]
    public void BayesianEstimateUsesBetaTwoTwoPriorAndKeepsNoEvidenceWithoutRate()
    {
        var result = Build([Area(1, "Português")], [Assessment(1, 1, 10, 6)]);
        var bayesian = Assert.Single(result.Areas).Bayesian;

        Assert.True(bayesian.HasEvidence);
        Assert.Equal(8m, bayesian.PosteriorAlpha);
        Assert.Equal(6m, bayesian.PosteriorBeta);
        Assert.Equal(57.142857m, bayesian.PosteriorMean);
        Assert.Equal("beta-binomial-v1", bayesian.MethodVersion);

        var noEvidence = Assert.Single(Build([Area(1, "Português")], []).Areas).Bayesian;
        Assert.False(noEvidence.HasEvidence);
        Assert.Null(noEvidence.PosteriorMean);
    }

    [Fact]
    public void BayesianEstimateHandlesZeroAllCorrectAndVoidedQuestions()
    {
        var zero = Assert.Single(Build([Area(1, "Português")], [Assessment(1, 1, 10, 0)]).Areas).Bayesian;
        Assert.Equal(14.285714m, zero.PosteriorMean);

        var allCorrect = Assert.Single(Build([Area(1, "Português")], [Assessment(1, 1, 10, 10)]).Areas).Bayesian;
        Assert.Equal(85.714286m, allCorrect.PosteriorMean);

        var voided = Assert.Single(Build([Area(1, "Português")], [Assessment(1, 1, 10, 6, 2)]).Areas).Bayesian;
        Assert.Equal(66.666667m, voided.PosteriorMean);
    }

    [Fact]
    public void SingleQuestionAndVoidedQuestionsAreHandledSafely()
    {
        var one = Build([Area(1, "Português")], [Assessment(1, 1, 1, 1)]);
        Assert.Contains(Assert.Single(one.Areas).Warnings, x => x.Contains("menos de 10"));
        var voided = Build([Area(1, "Português")], [Assessment(1, 1, 10, 6, 2)]);
        Assert.Equal(8, Assert.Single(voided.Areas).ValidQuestions);
        Assert.Equal(75m, Assert.Single(voided.Areas).EstimatedAccuracy);
    }

    [Fact]
    public void InconsistentEvidenceIsFlagged()
    {
        var result = Build([Area(1, "Português")], [Assessment(1, 1, 10, 9, 2)]);
        Assert.Contains(Assert.Single(result.Areas).Warnings, x => x.Contains("inconsistente"));
    }

    [Fact]
    public void GeneralEstimateUsesExpectedQuestionsAndPartialEvidence()
    {
        var result = Build([Area(1, "Português", 10), Area(2, "Contabilidade", 10)],
            [Assessment(1, 1, 10, 6), Assessment(2, 2, 10, 8)]);
        Assert.Equal(70m, result.GeneralEstimate.Accuracy);
        Assert.Equal(100m, result.GeneralEstimate.Coverage);
        Assert.False(result.GeneralEstimate.IsPartial);
    }

    [Fact]
    public void EqualWeightAreasProduceTheDocumentedSeventyOnePercentExample()
    {
        var result = Build([Area(1, "Português", 10), Area(2, "Contabilidade", 10)],
            [Assessment(1, 1, 100, 66), Assessment(2, 2, 100, 76)]);
        Assert.Equal(71m, result.GeneralEstimate.Accuracy);
    }

    [Fact]
    public void MissingAreaDoesNotBecomeZeroAndCoverageIsReported()
    {
        var result = Build([Area(1, "Português", 10), Area(2, "Contabilidade", 20)], [Assessment(1, 1, 10, 6)]);
        Assert.Equal(60m, result.GeneralEstimate.Accuracy);
        Assert.Equal(33.33m, result.GeneralEstimate.Coverage);
        Assert.True(result.GeneralEstimate.IsPartial);
    }

    [Fact]
    public void ExpectedQuestionsMissingMakesGeneralEstimateUnavailable()
    {
        var result = Build([Area(1, "Português")], [Assessment(1, 1, 10, 6)]);
        Assert.Null(result.GeneralEstimate.Accuracy);
    }

    [Fact]
    public void GeneralEstimateHistoryUsesOnlyEvidenceAvailableOnEachDate()
    {
        var result = Build([Area(1, "Português", 10), Area(2, "Contabilidade", 10)],
            [Assessment(1, 1, 100, 60), Assessment(2, 2, 100, 76), Assessment(3, 1, 100, 72)]);
        Assert.Equal(3, result.GeneralEstimateHistory.Count);
        Assert.Equal(68m, result.GeneralEstimateHistory[1].Accuracy);
        Assert.Equal(71m, result.GeneralEstimateHistory[2].Accuracy);
        Assert.All(result.GeneralEstimateHistory, item => Assert.True(item.IsReconstructed));
    }

    [Fact]
    public void CompleteAssessmentRequiresMatchingConfiguredComposition()
    {
        var areas = new[] { Area(1, "Português", 10), Area(2, "Contabilidade", 20) };
        var complete = AssessmentWithBreakdown((1, 10, 8), (2, 20, 14));
        var partial = AssessmentWithBreakdown((1, 9, 8), (2, 20, 14));

        Assert.Equal("Complete", Assert.Single(Build(areas, [complete]).Assessments).Scope);
        Assert.Equal("Partial", Assert.Single(Build(areas, [partial]).Assessments).Scope);
    }

    [Fact]
    public void CompleteAssessmentRequiresBreakdownCorrectAnswersToMatchItsHeader()
    {
        var areas = new[] { Area(1, "Português", 10), Area(2, "Contabilidade", 20) };
        var inconsistent = AssessmentWithBreakdown((1, 10, 8), (2, 20, 14));
        inconsistent.CorrectAnswers = 25;
        inconsistent.Score = 83.33m;

        var result = Build(areas, [inconsistent]);

        Assert.Equal("Partial", Assert.Single(result.Assessments).Scope);
        Assert.Null(result.LastObservedScore);
        Assert.Contains(result.Warnings, warning => warning.Contains("acertos do detalhamento"));
    }

    [Fact]
    public void FutureAssessmentIsIgnoredByTrajectoryCalculations()
    {
        var future = Assessment(1, 1, 10, 10);
        future.AssessmentDate = new DateOnly(2099, 1, 1);

        var result = Build([Area(1, "Português", 10)], [future]);

        Assert.Empty(result.Assessments);
        Assert.Null(Assert.Single(result.Areas).EstimatedAccuracy);
        Assert.Contains(result.Warnings, warning => warning.Contains("data futura"));
    }

    [Fact]
    public void SnapshotInputDoesNotSerializeEntityNavigationCycles()
    {
        var assessment = Assessment(1, 1, 10, 6);
        assessment.Breakdown.Single().MockAssessment = assessment;
        var method = typeof(JourneyTrajectoryService).GetMethod("BuildInputSnapshotJson", BindingFlags.NonPublic | BindingFlags.Static)!;

        var json = (string)method.Invoke(null, [null, new[] { assessment }])!;
        using var document = JsonDocument.Parse(json);

        var breakdown = document.RootElement.GetProperty("assessments")[0].GetProperty("breakdown")[0];
        Assert.Equal(1, breakdown.GetProperty("KnowledgeAreaId").GetInt64());
        Assert.False(breakdown.TryGetProperty("MockAssessment", out _));
    }

    [Fact]
    public void ProjectionAndRequiredPaceUseTheSameRegressionEstimateForToday()
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
            DateTimeOffset.UtcNow, "America/Sao_Paulo").DateTime);
        var goal = new JourneyReferenceGoal
        {
            Metric = EReferenceMetric.SimpleAccuracyPercentage,
            ReferenceValue = 80,
            PersonalDeadline = today.AddDays(28)
        };
        var assessments = new List<MockAssessment>
        {
            CompleteAssessment(1, today.AddDays(-28), 6),
            CompleteAssessment(2, today.AddDays(-14), 7),
            CompleteAssessment(3, today, 8)
        };

        var result = Build([Area(1, "Português", 10)], assessments, goal);
        var projection = Assert.Single(result.Projections, item => item.Kind == "Personal");
        var weeks = (goal.PersonalDeadline!.Value.DayNumber - today.DayNumber) / 7m;

        Assert.NotNull(result.EstimatedTodayScore);
        Assert.NotNull(result.WeeklyTrend);
        Assert.True(projection.Available);
        Assert.Equal(result.EstimatedTodayScore!.Value + result.WeeklyTrend!.Value * weeks, projection.ProjectedScore!.Value);
        Assert.Equal((goal.ReferenceValue - result.EstimatedTodayScore.Value) / weeks, projection.RequiredWeeklyTrend!.Value);
    }

    [Fact]
    public void OfficialAndPersonalDeadlinesAreKeptSeparateInProjections()
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow, "America/Sao_Paulo").DateTime);
        var goal = new JourneyReferenceGoal { Metric = EReferenceMetric.SimpleAccuracyPercentage, ReferenceValue = 80, PersonalDeadline = today.AddDays(21) };
        var result = Build([Area(1, "Português", 10)], [CompleteAssessment(1, today.AddDays(-28), 6), CompleteAssessment(2, today.AddDays(-14), 7), CompleteAssessment(3, today, 8)], goal, today.AddDays(35));

        Assert.Equal(today.AddDays(35), Assert.Single(result.Projections, item => item.Kind == "OfficialExam").Deadline);
        Assert.Equal(today.AddDays(21), Assert.Single(result.Projections, item => item.Kind == "Personal").Deadline);
    }

    [Fact]
    public void EqualOfficialAndPersonalDeadlinesRemainExplicitlyEqual()
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow, "America/Sao_Paulo").DateTime);
        var deadline = today.AddDays(28);
        var goal = new JourneyReferenceGoal { Metric = EReferenceMetric.SimpleAccuracyPercentage, ReferenceValue = 80, PersonalDeadline = deadline };
        var result = Build([Area(1, "Português", 10)], [CompleteAssessment(1, today.AddDays(-28), 6), CompleteAssessment(2, today.AddDays(-14), 7), CompleteAssessment(3, today, 8)], goal, deadline);

        Assert.Equal(deadline, Assert.Single(result.Projections, item => item.Kind == "OfficialExam").Deadline);
        Assert.Equal(deadline, Assert.Single(result.Projections, item => item.Kind == "Personal").Deadline);
    }

    private static JourneyTrajectoryResponse Build(ICollection<KnowledgeArea> areas, IList<MockAssessment> assessments,
        JourneyReferenceGoal? goal = null, DateOnly? examDate = null)
    {
        var method = typeof(JourneyTrajectoryService).GetMethod("Build", BindingFlags.NonPublic | BindingFlags.Static)!;
        return (JourneyTrajectoryResponse)method.Invoke(null, [1L, goal, examDate, areas, assessments])!;
    }
    private static KnowledgeArea Area(long id, string title, int? expected = null) => new() { Id = id, Title = title, Order = (int)id, ExpectedQuestions = expected };
    private static MockAssessment Assessment(long id, long area, int total, int correct, int voided = 0) => new()
    {
        Id = id, AssessmentDate = new DateOnly(2026, 12, 1).AddDays((int)id), TotalQuestions = total,
        CorrectAnswers = correct, Score = correct * 100m / total,
        Breakdown = [new MockAssessmentBreakdown { KnowledgeAreaId = area, TotalQuestions = total, CorrectAnswers = correct, VoidedQuestions = voided }]
    };
    private static MockAssessment AssessmentWithBreakdown(params (long AreaId, int Total, int Correct)[] values) => new()
    {
        Id = 99, AssessmentDate = new DateOnly(2026, 12, 1), TotalQuestions = values.Sum(value => value.Total),
        CorrectAnswers = values.Sum(value => value.Correct), Score = values.Sum(value => value.Correct) * 100m / values.Sum(value => value.Total),
        Breakdown = values.Select(value => new MockAssessmentBreakdown
        {
            KnowledgeAreaId = value.AreaId, TotalQuestions = value.Total, CorrectAnswers = value.Correct
        }).ToList()
    };

    private static MockAssessment CompleteAssessment(long id, DateOnly date, int correct) => new()
    {
        Id = id,
        AssessmentDate = date,
        TotalQuestions = 10,
        CorrectAnswers = correct,
        Score = correct * 10m,
        Breakdown = [new MockAssessmentBreakdown { KnowledgeAreaId = 1, TotalQuestions = 10, CorrectAnswers = correct }]
    };
}
