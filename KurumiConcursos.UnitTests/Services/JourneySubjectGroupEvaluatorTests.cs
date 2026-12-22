using KurumiConcursos.ApplicationService.Services.JourneySubjectGroupServices;
using KurumiConcursos.Domain.Entities;
using KurumiConcursos.Domain.Enums;

namespace KurumiConcursos.UnitTests.Services;

public sealed class JourneySubjectGroupEvaluatorTests
{
    [Fact]
    public void CompleteGroupAtExactlyMinimumIsMet()
    {
        var result = Evaluate(60, 30);
        Assert.Equal("Complete", result.Scope);
        Assert.Equal("MinimumMet", result.Status);
        Assert.Equal(50m, result.SimpleAccuracy);
        Assert.Equal(0m, result.DifferenceToMinimum);
    }

    [Fact]
    public void CompleteGroupBelowMinimumIsNotMet()
    {
        var result = Evaluate(60, 29);
        Assert.Equal("MinimumNotMet", result.Status);
        Assert.Equal(-1.6667m, result.DifferenceToMinimum);
    }

    [Fact]
    public void SpecificGroupAtFortyOfEightyMeetsConfiguredFiftyPercentMinimum()
    {
        var result = Evaluate(80, 40);
        Assert.Equal(50m, result.SimpleAccuracy);
        Assert.Equal("MinimumMet", result.Status);
    }

    [Fact]
    public void DifferentDisciplineQuestionCountsUseTotalsInsteadOfAverageRates()
    {
        var group = Group(50m, 1, 2);
        var areas = new[] { Area(1, 20), Area(2, 40) }.ToDictionary(x => x.Id);
        var result = JourneySubjectGroupEvaluator.Evaluate(group, areas, Assessment((1, 20, 20, 0), (2, 40, 10, 0)));
        Assert.Equal(50m, result.SimpleAccuracy);
        Assert.Equal("MinimumMet", result.Status);
    }

    [Fact]
    public void PartialGroupDoesNotClaimMinimumWasMet()
    {
        var result = Evaluate(60, 12, recorded: 20);
        Assert.Equal("Partial", result.Scope);
        Assert.Equal("Partial", result.Status);
        Assert.Equal(60m, result.SimpleAccuracy);
    }

    [Fact]
    public void VoidedQuestionsAreExcludedFromDenominator()
    {
        var result = Evaluate(60, 25, voided: 10);
        Assert.Equal(50, result.ValidQuestions);
        Assert.Equal(50m, result.SimpleAccuracy);
    }

    [Fact]
    public void MissingDisciplineIsNotTreatedAsZero()
    {
        var group = Group(50m, 1, 2);
        var areas = new[] { Area(1, 30), Area(2, 30) }.ToDictionary(x => x.Id);
        var result = JourneySubjectGroupEvaluator.Evaluate(group, areas, Assessment((1, 30, 25, 0)));
        Assert.Contains(2, result.MissingAreaIds);
        Assert.Equal("Partial", result.Status);
    }

    [Fact]
    public void WeightedMetricRemainsIncompatibleWithoutOfficialRule()
    {
        var group = Group(50m, 1);
        group.MinimumMetric = EGroupMinimumMetric.WeightedScorePercentage;
        var result = JourneySubjectGroupEvaluator.Evaluate(group, new[] { Area(1, 80) }.ToDictionary(x => x.Id), Assessment((1, 80, 40, 0)));
        Assert.Equal("MetricIncompatible", result.Status);
        Assert.Null(result.WeightedScorePercentage);
    }

    [Fact]
    public void MissingExpectedQuestionsMakesScopeUnknown()
    {
        var result = JourneySubjectGroupEvaluator.Evaluate(Group(50m, 1), new[] { Area(1, null) }.ToDictionary(x => x.Id), Assessment((1, 20, 10, 0)));
        Assert.Equal("Unknown", result.Scope);
        Assert.Equal("Partial", result.Status);
    }

    private static dynamic Evaluate(int expected, int correct, int? recorded = null, int voided = 0)
    {
        var total = recorded ?? expected;
        return JourneySubjectGroupEvaluator.Evaluate(Group(50m, 1), new[] { Area(1, expected) }.ToDictionary(x => x.Id), Assessment((1, total, correct, voided)));
    }

    private static JourneySubjectGroup Group(decimal? minimum, params long[] areaIds) => new()
    {
        Id = 1, Name = "Básicos", MinimumPercentage = minimum,
        Areas = areaIds.Select(id => new JourneySubjectGroupArea { KnowledgeAreaId = id }).ToList()
    };

    private static KnowledgeArea Area(long id, int? expected) => new() { Id = id, Title = $"Area {id}", ExpectedQuestions = expected };

    private static MockAssessment Assessment(params (long Area, int Total, int Correct, int Voided)[] values) => new()
    {
        Id = 10, AssessmentDate = new DateOnly(2026, 12, 1),
        Breakdown = values.Select(x => new MockAssessmentBreakdown { KnowledgeAreaId = x.Area, TotalQuestions = x.Total, CorrectAnswers = x.Correct, VoidedQuestions = x.Voided }).ToList()
    };
}
