using KurumiConcursos.Api.Extensions;
using KurumiConcursos.ApplicationService.DataTransferObjects;
using KurumiConcursos.ApplicationService.Interfaces.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KurumiConcursos.Api.Controllers;

[ApiController, Route("api/journey-subject-groups"), Authorize]
public sealed class JourneySubjectGroupsController(IJourneySubjectGroupService service) : ControllerBase
{
    [HttpGet]
    public Task<IList<JourneySubjectGroupResponse>?> Get([FromQuery] long journeyId) => service.GetAsync(journeyId, User.GetUserCredential());

    [HttpPost]
    public Task<JourneySubjectGroupResponse?> Create(JourneySubjectGroupSaveRequest request) => service.CreateAsync(request, User.GetUserCredential());

    [HttpPut("{id:long}")]
    public Task<JourneySubjectGroupResponse?> Update(long id, JourneySubjectGroupSaveRequest request) => service.UpdateAsync(id, request, User.GetUserCredential());

    [HttpDelete("{id:long}")]
    public Task<bool> Delete(long id) => service.DeleteAsync(id, User.GetUserCredential());

    [HttpGet("assessment-results")]
    public Task<IList<JourneySubjectGroupAssessmentResponse>?> AssessmentResults([FromQuery] long journeyId, [FromQuery] long assessmentId) =>
        service.GetAssessmentResultsAsync(journeyId, assessmentId, User.GetUserCredential());

    [HttpGet("history")]
    public Task<IList<JourneySubjectGroupHistoryResponse>?> History([FromQuery] long journeyId) => service.GetHistoryAsync(journeyId, User.GetUserCredential());
}
