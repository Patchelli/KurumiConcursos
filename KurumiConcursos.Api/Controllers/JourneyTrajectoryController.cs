using KurumiConcursos.Api.Extensions;
using KurumiConcursos.ApplicationService.DataTransferObjects;
using KurumiConcursos.ApplicationService.Interfaces.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KurumiConcursos.Api.Controllers;

[ApiController, Route("api/journey-trajectory"), Authorize]
public sealed class JourneyTrajectoryController(IJourneyTrajectoryService service) : ControllerBase
{
    [HttpGet]
    public Task<JourneyTrajectoryResponse?> Get([FromQuery] long journeyId) => service.GetAsync(journeyId, User.GetUserCredential());
    [HttpPut("goal")]
    public Task<bool> SaveGoal(JourneyReferenceGoalRequest request) => service.SaveGoalAsync(request, User.GetUserCredential());
}
