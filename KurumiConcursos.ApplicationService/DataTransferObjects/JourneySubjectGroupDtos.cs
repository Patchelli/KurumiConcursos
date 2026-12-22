using KurumiConcursos.Domain.Enums;

namespace KurumiConcursos.ApplicationService.DataTransferObjects;

public sealed record JourneySubjectGroupSaveRequest(long JourneyId, string Name, int Order,
    decimal? MinimumPercentage, EGroupMinimumMetric MinimumMetric, IReadOnlyList<long> KnowledgeAreaIds);

public sealed record JourneySubjectGroupAreaResponse(long KnowledgeAreaId, string Title, int? ExpectedQuestions);

public sealed record JourneySubjectGroupResponse(long Id, long JourneyId, string Name, int Order,
    decimal? MinimumPercentage, EGroupMinimumMetric MinimumMetric,
    IReadOnlyList<JourneySubjectGroupAreaResponse> Areas);

public sealed record JourneySubjectGroupAssessmentResponse(long GroupId, string GroupName,
    EGroupMinimumMetric Metric, decimal? MinimumPercentage, int RegisteredQuestions, int ValidQuestions,
    int CorrectAnswers, decimal? SimpleAccuracy, decimal? WeightedScorePercentage,
    decimal? DifferenceToMinimum, string Scope, string Status,
    IReadOnlyList<long> EvaluatedAreaIds, IReadOnlyList<long> MissingAreaIds,
    IReadOnlyList<string> Reasons);

public sealed record JourneySubjectGroupHistoryResponse(long GroupId, string GroupName,
    IReadOnlyList<JourneySubjectGroupHistoryPointResponse> Points);

public sealed record JourneySubjectGroupHistoryPointResponse(long AssessmentId, DateOnly Date,
    decimal? Accuracy, int ValidQuestions, string Scope, string Status);
