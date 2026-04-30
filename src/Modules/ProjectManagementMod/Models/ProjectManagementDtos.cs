namespace ProjectManagementMod.Models;

public class ProjectFilter : FilterBase
{
    public string? Keyword { get; set; }

    public ProjectStatus? Status { get; set; }
}

public class WorkItemFilter : FilterBase
{
    public Guid? ProjectItemId { get; set; }

    public Guid? ProjectIterationId { get; set; }

    public WorkItemStatus? Status { get; set; }

    public string? AssigneeEmail { get; set; }

    public string? Keyword { get; set; }
}

public class ProjectCreateDto
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(32, MinimumLength = 2)]
    public string Key { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(0, 999999999)]
    public decimal Budget { get; set; }

    [Required]
    public DateOnly PlannedStartDate { get; set; }

    [Required]
    public DateOnly PlannedEndDate { get; set; }

    [Range(1, 3650)]
    public int EstimatedDays { get; set; }

    [EmailAddress]
    [StringLength(256)]
    public string? OwnerEmail { get; set; }

    public Guid? DefaultWorkflowDefinitionId { get; set; }
}

public class ProjectUpdateDto
{
    [StringLength(120, MinimumLength = 2)]
    public string? Name { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    public ProjectStatus? Status { get; set; }

    [Range(0, 999999999)]
    public decimal? Budget { get; set; }

    [Range(0, 999999999)]
    public decimal? ActualCost { get; set; }

    public DateOnly? PlannedStartDate { get; set; }

    public DateOnly? PlannedEndDate { get; set; }

    [Range(1, 3650)]
    public int? EstimatedDays { get; set; }

    [EmailAddress]
    [StringLength(256)]
    public string? OwnerEmail { get; set; }

    public ProjectRiskLevel? RiskLevel { get; set; }

    public Guid? DefaultWorkflowDefinitionId { get; set; }

    public bool ClearDefaultWorkflow { get; set; }
}

public class ProjectIterationCreateDto
{
    [Required]
    public Guid ProjectItemId { get; set; }

    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(32, MinimumLength = 1)]
    public string Code { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Goal { get; set; }

    [Required]
    public DateOnly StartDate { get; set; }

    [Required]
    public DateOnly EndDate { get; set; }
}

public class ProjectMemberCreateDto
{
    [Required]
    public Guid ProjectItemId { get; set; }

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string DisplayName { get; set; } = string.Empty;

    public ProjectRole Role { get; set; } = ProjectRole.Member;

    [Range(0, 100)]
    public int AllocationPercent { get; set; } = 100;
}

public class WorkflowStepDto
{
    [Required]
    [StringLength(80, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    public ProjectRole Role { get; set; } = ProjectRole.Member;

    public int Sort { get; set; }

    public bool AutoAssignToRole { get; set; } = true;
}

public class WorkflowCreateDto
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool IsDefault { get; set; }

    [MinLength(1)]
    public List<WorkflowStepDto> Steps { get; set; } = [];
}

public class WorkItemCreateDto
{
    [Required]
    public Guid ProjectItemId { get; set; }

    [Required]
    public Guid ProjectIterationId { get; set; }

    public Guid? WorkflowDefinitionId { get; set; }

    [Required]
    [StringLength(160, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(4000)]
    public string? ExecutionContent { get; set; }

    public WorkItemPriority Priority { get; set; } = WorkItemPriority.Medium;

    [EmailAddress]
    [StringLength(256)]
    public string? AssigneeEmail { get; set; }

    public DateOnly? DueDate { get; set; }

    [Range(0, 5000)]
    public double EstimateHours { get; set; }
}

public class WorkItemUpdateDto
{
    [StringLength(160, MinimumLength = 2)]
    public string? Title { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    public WorkItemStatus? Status { get; set; }

    public WorkItemPriority? Priority { get; set; }

    [EmailAddress]
    [StringLength(256)]
    public string? AssigneeEmail { get; set; }

    public DateOnly? DueDate { get; set; }

    [Range(0, 5000)]
    public double? EstimateHours { get; set; }
}

public class WorkItemExecutionUpdateDto
{
    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string ExecutionContent { get; set; } = string.Empty;
}

public class WorkItemActivityCreateDto
{
    public WorkItemActivityType Type { get; set; } = WorkItemActivityType.Comment;

    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;

    [StringLength(500)]
    public string? AttachmentPath { get; set; }

    [StringLength(500)]
    public string? AttachmentUrl { get; set; }
}

public class TimeEntryCreateDto
{
    [Required]
    public Guid WorkItemId { get; set; }

    [EmailAddress]
    [StringLength(256)]
    public string? UserEmail { get; set; }

    [Required]
    public DateOnly WorkDate { get; set; }

    [Range(0.1, 24)]
    public double Hours { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }
}

public class ProjectListItemDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public ProjectStatus Status { get; set; }

    public ProjectRiskLevel RiskLevel { get; set; }

    public decimal Budget { get; set; }

    public decimal ActualCost { get; set; }

    public DateOnly PlannedStartDate { get; set; }

    public DateOnly PlannedEndDate { get; set; }

    public string? OwnerEmail { get; set; }

    public int IterationCount { get; set; }

    public int WorkItemCount { get; set; }

    public int DoneWorkItemCount { get; set; }

    public DateTimeOffset CreatedTime { get; set; }
}

public class ProjectDetailDto : ProjectListItemDto
{
    public string? Description { get; set; }

    public int EstimatedDays { get; set; }

    public Guid? DefaultWorkflowDefinitionId { get; set; }

    public string? DefaultWorkflowName { get; set; }

    public List<ProjectIterationDto> Iterations { get; set; } = [];

    public List<ProjectMemberDto> Members { get; set; } = [];
}

public class ProjectIterationDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string? Goal { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public IterationStatus Status { get; set; }
}

public class ProjectMemberDto
{
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public ProjectRole Role { get; set; }

    public int AllocationPercent { get; set; }
}

public class WorkflowDefinitionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsDefault { get; set; }

    public List<WorkflowStepDetailDto> Steps { get; set; } = [];
}

public class WorkflowStepDetailDto : WorkflowStepDto
{
    public Guid Id { get; set; }
}

public class WorkItemDto
{
    public Guid Id { get; set; }

    public Guid ProjectItemId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public Guid ProjectIterationId { get; set; }

    public string IterationName { get; set; } = string.Empty;

    public Guid? WorkflowDefinitionId { get; set; }

    public string? WorkflowName { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? ExecutionContent { get; set; }

    public WorkItemStatus Status { get; set; }

    public WorkItemPriority Priority { get; set; }

    public string? AssigneeEmail { get; set; }

    public string? ReporterEmail { get; set; }

    public double EstimateHours { get; set; }

    public double ActualHours { get; set; }

    public DateOnly? DueDate { get; set; }

    public DateTimeOffset CreatedTime { get; set; }

    public List<WorkItemActivityDto> Activities { get; set; } = [];
}

public class WorkItemActivityDto
{
    public Guid Id { get; set; }

    public WorkItemActivityType Type { get; set; }

    public string OperatorEmail { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string? AttachmentPath { get; set; }

    public string? AttachmentUrl { get; set; }

    public DateTimeOffset CreatedTime { get; set; }
}

public class DashboardDto
{
    public int ProjectCount { get; set; }

    public int ActiveProjectCount { get; set; }

    public int WorkItemCount { get; set; }

    public int DoneWorkItemCount { get; set; }

    public double TotalEstimateHours { get; set; }

    public double TotalActualHours { get; set; }

    public decimal TotalBudget { get; set; }

    public decimal TotalActualCost { get; set; }

    public List<StatusMetricDto> WorkItemStatusMetrics { get; set; } = [];
}

public record StatusMetricDto(string Status, int Count);
