namespace Entity.ProjectManagementMod;

/// <summary>
/// 项目主体，承载预算、周期、成本和负责人等项目信息。
/// </summary>
public class ProjectItem : EntityBase
{
    [MaxLength(120)]
    public required string Name { get; set; }

    [MaxLength(32)]
    public required string Key { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    public ProjectStatus Status { get; set; } = ProjectStatus.Planning;

    [Precision(18, 2)]
    public decimal Budget { get; set; }

    [Precision(18, 2)]
    public decimal ActualCost { get; set; }

    public DateOnly PlannedStartDate { get; set; }

    public DateOnly PlannedEndDate { get; set; }

    public int EstimatedDays { get; set; }

    [MaxLength(256)]
    public string? OwnerEmail { get; set; }

    public Guid? DefaultWorkflowDefinitionId { get; set; }

    public WorkflowDefinition? DefaultWorkflowDefinition { get; set; }

    public ProjectRiskLevel RiskLevel { get; set; } = ProjectRiskLevel.Low;

    public List<ProjectIteration> Iterations { get; set; } = [];

    public List<ProjectMember> Members { get; set; } = [];

    public List<WorkItem> WorkItems { get; set; } = [];
}

/// <summary>
/// 项目分期/版本/迭代。
/// </summary>
public class ProjectIteration : EntityBase
{
    public Guid ProjectItemId { get; set; }

    public ProjectItem? ProjectItem { get; set; }

    [MaxLength(120)]
    public required string Name { get; set; }

    [MaxLength(32)]
    public required string Code { get; set; }

    [MaxLength(1000)]
    public string? Goal { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public IterationStatus Status { get; set; } = IterationStatus.Planning;

    public List<WorkItem> WorkItems { get; set; } = [];
}

/// <summary>
/// 项目成员与项目级角色权限。
/// </summary>
public class ProjectMember : EntityBase
{
    public Guid ProjectItemId { get; set; }

    public ProjectItem? ProjectItem { get; set; }

    [MaxLength(256)]
    public required string Email { get; set; }

    [MaxLength(120)]
    public required string DisplayName { get; set; }

    public ProjectRole Role { get; set; } = ProjectRole.Member;

    public int AllocationPercent { get; set; } = 100;
}

/// <summary>
/// 工作流定义，由多个角色步骤组成。
/// </summary>
public class WorkflowDefinition : EntityBase
{
    [MaxLength(120)]
    public required string Name { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    public bool IsDefault { get; set; }

    public List<WorkflowStep> Steps { get; set; } = [];
}

/// <summary>
/// 工作流步骤，可按角色进行自动分配。
/// </summary>
public class WorkflowStep : EntityBase
{
    public Guid WorkflowDefinitionId { get; set; }

    public WorkflowDefinition? WorkflowDefinition { get; set; }

    [MaxLength(80)]
    public required string Name { get; set; }

    public ProjectRole Role { get; set; } = ProjectRole.Member;

    public int Sort { get; set; }

    public bool AutoAssignToRole { get; set; } = true;
}

/// <summary>
/// 任务/事项，归属于项目和迭代，可绑定工作流。
/// </summary>
public class WorkItem : EntityBase
{
    public Guid ProjectItemId { get; set; }

    public ProjectItem? ProjectItem { get; set; }

    public Guid ProjectIterationId { get; set; }

    public ProjectIteration? ProjectIteration { get; set; }

    public Guid? WorkflowDefinitionId { get; set; }

    public WorkflowDefinition? WorkflowDefinition { get; set; }

    [MaxLength(160)]
    public required string Title { get; set; }

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(4000)]
    public string? ExecutionContent { get; set; }

    public WorkItemStatus Status { get; set; } = WorkItemStatus.Todo;

    public WorkItemPriority Priority { get; set; } = WorkItemPriority.Medium;

    [MaxLength(256)]
    public string? AssigneeEmail { get; set; }

    [MaxLength(256)]
    public string? ReporterEmail { get; set; }

    public double EstimateHours { get; set; }

    public double ActualHours { get; set; }

    public DateOnly? DueDate { get; set; }

    public List<TimeEntry> TimeEntries { get; set; } = [];

    public List<WorkItemActivity> Activities { get; set; } = [];
}

/// <summary>
/// 工时登记，用于统计和报表导出。
/// </summary>
public class TimeEntry : EntityBase
{
    public Guid WorkItemId { get; set; }

    public WorkItem? WorkItem { get; set; }

    [MaxLength(256)]
    public required string UserEmail { get; set; }

    public DateOnly WorkDate { get; set; }

    public double Hours { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }
}

/// <summary>
/// 任务执行记录/评论/状态变更。
/// </summary>
public class WorkItemActivity : EntityBase
{
    public Guid WorkItemId { get; set; }

    public WorkItem? WorkItem { get; set; }

    public WorkItemActivityType Type { get; set; } = WorkItemActivityType.Comment;

    [MaxLength(256)]
    public required string OperatorEmail { get; set; }

    [MaxLength(4000)]
    public required string Content { get; set; }

    [MaxLength(500)]
    public string? AttachmentPath { get; set; }

    [MaxLength(500)]
    public string? AttachmentUrl { get; set; }
}

public enum WorkItemActivityType
{
    Comment = 0,
    Execution = 1,
    StatusChanged = 2,
    Attachment = 3,
}

public enum ProjectStatus
{
    Planning = 0,
    Active = 1,
    Paused = 2,
    Completed = 3,
    Archived = 4,
}

public enum ProjectRiskLevel
{
    Low = 0,
    Medium = 1,
    High = 2,
}

public enum IterationStatus
{
    Planning = 0,
    Active = 1,
    Released = 2,
    Closed = 3,
}

public enum ProjectRole
{
    Owner = 0,
    Manager = 1,
    Developer = 2,
    Tester = 3,
    Reviewer = 4,
    Viewer = 5,
    Member = 6,
}

public enum WorkItemStatus
{
    Todo = 0,
    InProgress = 1,
    InReview = 2,
    Done = 3,
    Blocked = 4,
}

public enum WorkItemPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3,
}
