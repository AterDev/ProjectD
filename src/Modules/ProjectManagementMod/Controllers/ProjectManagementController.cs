using Microsoft.AspNetCore.Http;
using ProjectManagementMod.Managers;
using Share.Models;

namespace ProjectManagementMod.Controllers;

[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Authorize(Policy = WebConst.User)]
[Route("api/project-management")]
public class ProjectManagementController(
    Localizer localizer,
    ProjectManagementManager manager,
    IUserContext user,
    ILogger<ProjectManagementController> logger
) : RestControllerBase<ProjectManagementManager>(localizer, manager, user, logger)
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardDto>> GetDashboard(CancellationToken cancellationToken)
    {
        return await _manager.GetDashboardAsync(cancellationToken);
    }

    [HttpGet("projects")]
    public async Task<ActionResult<PageList<ProjectListItemDto>>> ListProjects(
        [FromQuery] ProjectFilter filter,
        CancellationToken cancellationToken
    )
    {
        return await _manager.ListProjectsAsync(filter, cancellationToken);
    }

    [HttpGet("projects/{id:guid}")]
    public async Task<ActionResult<ProjectDetailDto>> GetProject(Guid id, CancellationToken cancellationToken)
    {
        var project = await _manager.GetProjectAsync(id, cancellationToken);
        return project is null ? NotFound() : project;
    }

    [HttpPost("projects")]
    public async Task<ActionResult<ProjectDetailDto>> CreateProject(
        ProjectCreateDto dto,
        CancellationToken cancellationToken
    )
    {
        var project = await _manager.CreateProjectAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetProject), new { id = project.Id }, project);
    }

    [HttpPut("projects/{id:guid}")]
    public async Task<IActionResult> UpdateProject(Guid id, ProjectUpdateDto dto, CancellationToken cancellationToken)
    {
        return await _manager.UpdateProjectAsync(id, dto, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpDelete("projects/{id:guid}")]
    public async Task<IActionResult> DeleteProject(Guid id, CancellationToken cancellationToken)
    {
        return await _manager.DeleteProjectAsync(id, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpGet("projects/{id:guid}/export")]
    public async Task<IActionResult> ExportProjectReport(Guid id, CancellationToken cancellationToken)
    {
        var bytes = await _manager.ExportProjectReportCsvAsync(id, cancellationToken);
        return File(bytes, "text/csv; charset=utf-8", $"project-{id:N}-report.csv");
    }

    [HttpPost("iterations")]
    public async Task<ActionResult<ProjectIterationDto>> CreateIteration(
        ProjectIterationCreateDto dto,
        CancellationToken cancellationToken
    )
    {
        return await _manager.CreateIterationAsync(dto, cancellationToken);
    }

    [HttpPost("members")]
    public async Task<ActionResult<ProjectMemberDto>> AddMember(
        ProjectMemberCreateDto dto,
        CancellationToken cancellationToken
    )
    {
        return await _manager.AddMemberAsync(dto, cancellationToken);
    }

    [HttpGet("workflows")]
    public async Task<ActionResult<List<WorkflowDefinitionDto>>> ListWorkflows(CancellationToken cancellationToken)
    {
        return await _manager.ListWorkflowsAsync(cancellationToken);
    }

    [HttpPost("workflows")]
    public async Task<ActionResult<WorkflowDefinitionDto>> CreateWorkflow(
        WorkflowCreateDto dto,
        CancellationToken cancellationToken
    )
    {
        return await _manager.CreateWorkflowAsync(dto, cancellationToken);
    }

    [HttpGet("work-items")]
    public async Task<ActionResult<PageList<WorkItemDto>>> ListWorkItems(
        [FromQuery] WorkItemFilter filter,
        CancellationToken cancellationToken
    )
    {
        return await _manager.ListWorkItemsAsync(filter, cancellationToken);
    }

    [HttpGet("work-items/{id:guid}")]
    public async Task<ActionResult<WorkItemDto>> GetWorkItem(Guid id, CancellationToken cancellationToken)
    {
        var item = await _manager.GetWorkItemAsync(id, cancellationToken);
        return item is null ? NotFound() : item;
    }

    [HttpPost("work-items")]
    public async Task<ActionResult<WorkItemDto>> CreateWorkItem(
        WorkItemCreateDto dto,
        CancellationToken cancellationToken
    )
    {
        var item = await _manager.CreateWorkItemAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetWorkItem), new { id = item.Id }, item);
    }

    [HttpPut("work-items/{id:guid}")]
    public async Task<IActionResult> UpdateWorkItem(Guid id, WorkItemUpdateDto dto, CancellationToken cancellationToken)
    {
        return await _manager.UpdateWorkItemAsync(id, dto, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpPatch("work-items/{id:guid}/move")]
    public async Task<IActionResult> MoveWorkItem(
        Guid id,
        [FromQuery] WorkItemStatus status,
        [FromQuery] string? assigneeEmail,
        CancellationToken cancellationToken
    )
    {
        return await _manager.MoveWorkItemAsync(id, status, assigneeEmail, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpPost("time-entries")]
    public async Task<IActionResult> LogTime(TimeEntryCreateDto dto, CancellationToken cancellationToken)
    {
        return await _manager.LogTimeAsync(dto, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpGet("work-items/{id:guid}/activities")]
    public async Task<ActionResult<List<WorkItemActivityDto>>> ListActivities(Guid id, CancellationToken cancellationToken)
    {
        return await _manager.ListWorkItemActivitiesAsync(id, cancellationToken);
    }

    [HttpPost("work-items/{id:guid}/activities")]
    public async Task<ActionResult<WorkItemActivityDto>> AddActivity(
        Guid id,
        WorkItemActivityCreateDto dto,
        CancellationToken cancellationToken
    )
    {
        return await _manager.AddWorkItemActivityAsync(id, dto, cancellationToken);
    }

    [HttpPut("work-items/{id:guid}/execution")]
    public async Task<IActionResult> UpdateExecution(
        Guid id,
        WorkItemExecutionUpdateDto dto,
        CancellationToken cancellationToken
    )
    {
        return await _manager.UpdateExecutionContentAsync(id, dto, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpPost("uploads/images")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<UploadResult>> UploadImage(
        IFormFile file,
        [FromQuery] Guid? workItemId,
        CancellationToken cancellationToken
    )
    {
        return await _manager.UploadWorkItemImageAsync(file, workItemId, cancellationToken);
    }
}
