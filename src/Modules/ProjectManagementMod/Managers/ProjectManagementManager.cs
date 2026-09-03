using Microsoft.AspNetCore.Http;
using Share.Exceptions;
using Share.Models;

namespace ProjectManagementMod.Managers;

/// <summary>
/// 项目管理核心业务服务，聚合项目、迭代、任务、工作流和统计能力。
/// </summary>
public class ProjectManagementManager(
    TenantDbFactory dbContextFactory,
    IUserContext userContext,
    ILogger<ProjectManagementManager> logger,
    LocalFileStorageService localFileStorageService
) : ManagerBase<DefaultDbContext, ProjectItem>(dbContextFactory, userContext, logger)
{
    private readonly LocalFileStorageService _localFileStorageService = localFileStorageService;

    public async Task<PageList<ProjectListItemDto>> ListProjectsAsync(
        ProjectFilter filter,
        CancellationToken cancellationToken = default
    )
    {
        var query = _dbContext.ProjectItems
            .AsNoTracking()
            .AsQueryable();

        query = ApplyTenantFilter(query);

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var keyword = filter.Keyword.Trim();
            query = query.Where(p => p.Name.Contains(keyword) || p.Key.Contains(keyword));
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(p => p.Status == filter.Status.Value);
        }

        query = query.OrderByDescending(p => p.CreatedTime);

        var count = await query.CountAsync(cancellationToken);
        var data = await query
            .Skip((filter.PageIndex - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(p => new ProjectListItemDto
            {
                Id = p.Id,
                Name = p.Name,
                Key = p.Key,
                Status = p.Status,
                RiskLevel = p.RiskLevel,
                Budget = p.Budget,
                ActualCost = p.ActualCost,
                PlannedStartDate = p.PlannedStartDate,
                PlannedEndDate = p.PlannedEndDate,
                OwnerEmail = p.OwnerEmail,
                IterationCount = p.Iterations.Count,
                WorkItemCount = p.WorkItems.Count,
                DoneWorkItemCount = p.WorkItems.Count(w => w.Status == WorkItemStatus.Done),
                CreatedTime = p.CreatedTime,
            })
            .ToListAsync(cancellationToken);

        return new PageList<ProjectListItemDto>
        {
            Count = count,
            Data = data,
            PageIndex = filter.PageIndex,
        };
    }

    public async Task<ProjectDetailDto?> GetProjectAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await ApplyTenantFilter(_dbContext.ProjectItems.AsNoTracking())
            .Where(p => p.Id == id)
            .Select(p => new ProjectDetailDto
            {
                Id = p.Id,
                Name = p.Name,
                Key = p.Key,
                Description = p.Description,
                Status = p.Status,
                RiskLevel = p.RiskLevel,
                Budget = p.Budget,
                ActualCost = p.ActualCost,
                PlannedStartDate = p.PlannedStartDate,
                PlannedEndDate = p.PlannedEndDate,
                EstimatedDays = p.EstimatedDays,
                OwnerEmail = p.OwnerEmail,
                DefaultWorkflowDefinitionId = p.DefaultWorkflowDefinitionId,
                DefaultWorkflowName = p.DefaultWorkflowDefinition != null ? p.DefaultWorkflowDefinition.Name : null,
                IterationCount = p.Iterations.Count,
                WorkItemCount = p.WorkItems.Count,
                DoneWorkItemCount = p.WorkItems.Count(w => w.Status == WorkItemStatus.Done),
                CreatedTime = p.CreatedTime,
                Iterations = p.Iterations
                    .OrderBy(i => i.StartDate)
                    .Select(i => new ProjectIterationDto
                    {
                        Id = i.Id,
                        Name = i.Name,
                        Code = i.Code,
                        Goal = i.Goal,
                        StartDate = i.StartDate,
                        EndDate = i.EndDate,
                        Status = i.Status,
                    })
                    .ToList(),
                Members = p.Members
                    .OrderBy(m => m.Role)
                    .ThenBy(m => m.DisplayName)
                    .Select(m => new ProjectMemberDto
                    {
                        Id = m.Id,
                        Email = m.Email,
                        DisplayName = m.DisplayName,
                        Role = m.Role,
                        AllocationPercent = m.AllocationPercent,
                    })
                    .ToList(),
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ProjectDetailDto> CreateProjectAsync(ProjectCreateDto dto, CancellationToken cancellationToken = default)
    {
        ValidateDateRange(dto.PlannedStartDate, dto.PlannedEndDate, "Project date range is invalid.");
        var key = dto.Key.Trim().ToUpperInvariant();
        var exists = await ApplyTenantFilter(_dbContext.ProjectItems.AsNoTracking())
            .AnyAsync(p => p.Key == key, cancellationToken);
        if (exists)
        {
            throw new BusinessException("Project key already exists.", StatusCodes.Status409Conflict);
        }

        var defaultWorkflowId = await ResolveProjectWorkflowAsync(dto.DefaultWorkflowDefinitionId, cancellationToken);
        var ownerEmail = NormalizeEmail(dto.OwnerEmail) ?? NormalizeEmail(_userContext.Email);

        var entity = new ProjectItem
        {
            Name = dto.Name.Trim(),
            Key = key,
            Description = dto.Description,
            Budget = dto.Budget,
            PlannedStartDate = dto.PlannedStartDate,
            PlannedEndDate = dto.PlannedEndDate,
            EstimatedDays = dto.EstimatedDays,
            OwnerEmail = ownerEmail,
            DefaultWorkflowDefinitionId = defaultWorkflowId,
            Status = ProjectStatus.Planning,
        };

        await ExecuteInTransactionAsync(async () =>
        {
            await InsertAsync(entity, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(ownerEmail))
            {
                _dbContext.ProjectMembers.Add(new ProjectMember
                {
                    ProjectItemId = entity.Id,
                    Email = ownerEmail,
                    DisplayName = ownerEmail,
                    Role = ProjectRole.Owner,
                    AllocationPercent = 100,
                    TenantId = entity.TenantId,
                });
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }, cancellationToken);

        return await GetProjectAsync(entity.Id, cancellationToken)
            ?? throw new BusinessException("Project was not created.");
    }

    public async Task<bool> UpdateProjectAsync(Guid id, ProjectUpdateDto dto, CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.ProjectItems.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (project is null || !await HasPermissionAsync(id))
        {
            return false;
        }

        var startDate = dto.PlannedStartDate ?? project.PlannedStartDate;
        var endDate = dto.PlannedEndDate ?? project.PlannedEndDate;
        ValidateDateRange(startDate, endDate, "Project date range is invalid.");

        var previousOwnerEmail = project.OwnerEmail;
        var nextOwnerEmail = dto.OwnerEmail is null ? project.OwnerEmail : NormalizeEmail(dto.OwnerEmail);

        project.Name = dto.Name?.Trim() ?? project.Name;
        project.Description = dto.Description ?? project.Description;
        project.Status = dto.Status ?? project.Status;
        project.Budget = dto.Budget ?? project.Budget;
        project.ActualCost = dto.ActualCost ?? project.ActualCost;
        project.PlannedStartDate = dto.PlannedStartDate ?? project.PlannedStartDate;
        project.PlannedEndDate = dto.PlannedEndDate ?? project.PlannedEndDate;
        project.EstimatedDays = dto.EstimatedDays ?? project.EstimatedDays;
        project.OwnerEmail = nextOwnerEmail;
        project.RiskLevel = dto.RiskLevel ?? project.RiskLevel;
        if (dto.ClearDefaultWorkflow)
        {
            project.DefaultWorkflowDefinitionId = null;
        }
        else if (dto.DefaultWorkflowDefinitionId.HasValue)
        {
            project.DefaultWorkflowDefinitionId = await ResolveProjectWorkflowAsync(dto.DefaultWorkflowDefinitionId, cancellationToken);
        }
        project.UpdatedTime = DateTimeOffset.UtcNow;

        await ExecuteInTransactionAsync(async () =>
        {
            await SyncProjectOwnerMemberAsync(project, previousOwnerEmail, nextOwnerEmail, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return true;
    }

    public async Task<bool> DeleteProjectAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!await HasPermissionAsync(id))
        {
            return false;
        }

        return await DeleteOrUpdateAsync([id], cancellationToken: cancellationToken) > 0;
    }

    public async Task<ProjectIterationDto> CreateIterationAsync(
        ProjectIterationCreateDto dto,
        CancellationToken cancellationToken = default
    )
    {
        await EnsureProjectAccessAsync(dto.ProjectItemId, cancellationToken);
        ValidateDateRange(dto.StartDate, dto.EndDate, "Iteration date range is invalid.");

        var project = await _dbContext.ProjectItems
            .AsNoTracking()
            .FirstAsync(p => p.Id == dto.ProjectItemId, cancellationToken);

        var entity = new ProjectIteration
        {
            ProjectItemId = dto.ProjectItemId,
            Name = dto.Name.Trim(),
            Code = dto.Code.Trim().ToUpperInvariant(),
            Goal = dto.Goal,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            TenantId = project.TenantId,
        };

        _dbContext.ProjectIterations.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ProjectIterationDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Code = entity.Code,
            Goal = entity.Goal,
            StartDate = entity.StartDate,
            EndDate = entity.EndDate,
            Status = entity.Status,
        };
    }

    public async Task<ProjectMemberDto> AddMemberAsync(
        ProjectMemberCreateDto dto,
        CancellationToken cancellationToken = default
    )
    {
        await EnsureProjectAccessAsync(dto.ProjectItemId, cancellationToken);

        var email = NormalizeEmail(dto.Email)
            ?? throw new BusinessException("Project member email is required.", StatusCodes.Status400BadRequest);

        var exists = await ApplyTenantFilterFor(_dbContext.ProjectMembers.AsNoTracking())
            .AnyAsync(x => x.ProjectItemId == dto.ProjectItemId && x.Email == email, cancellationToken);
        if (exists)
        {
            throw new BusinessException("Project member already exists.", StatusCodes.Status409Conflict);
        }

        var project = await _dbContext.ProjectItems
            .AsNoTracking()
            .FirstAsync(p => p.Id == dto.ProjectItemId, cancellationToken);

        var member = new ProjectMember
        {
            ProjectItemId = dto.ProjectItemId,
            Email = email,
            DisplayName = dto.DisplayName.Trim(),
            Role = dto.Role,
            AllocationPercent = Math.Clamp(dto.AllocationPercent, 0, 100),
            TenantId = project.TenantId,
        };

        _dbContext.ProjectMembers.Add(member);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ProjectMemberDto
        {
            Id = member.Id,
            Email = member.Email,
            DisplayName = member.DisplayName,
            Role = member.Role,
            AllocationPercent = member.AllocationPercent,
        };
    }

    public async Task<List<WorkflowDefinitionDto>> ListWorkflowsAsync(CancellationToken cancellationToken = default)
    {
        return await ApplyTenantFilterFor(_dbContext.WorkflowDefinitions.AsNoTracking())
            .OrderByDescending(w => w.IsDefault)
            .ThenBy(w => w.Name)
            .Select(w => new WorkflowDefinitionDto
            {
                Id = w.Id,
                Name = w.Name,
                Description = w.Description,
                IsDefault = w.IsDefault,
                Steps = w.Steps
                    .OrderBy(s => s.Sort)
                    .Select(s => new WorkflowStepDetailDto
                    {
                        Id = s.Id,
                        Name = s.Name,
                        Role = s.Role,
                        Sort = s.Sort,
                        AutoAssignToRole = s.AutoAssignToRole,
                    })
                    .ToList(),
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<WorkflowDefinitionDto> CreateWorkflowAsync(
        WorkflowCreateDto dto,
        CancellationToken cancellationToken = default
    )
    {
        if (dto.Steps.Count == 0)
        {
            throw new BusinessException("Workflow must contain at least one step.", StatusCodes.Status400BadRequest);
        }

        if (dto.IsDefault)
        {
            await ApplyTenantFilterFor(_dbContext.WorkflowDefinitions)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsDefault, false), cancellationToken);
        }

        var workflow = new WorkflowDefinition
        {
            Name = dto.Name.Trim(),
            Description = dto.Description,
            IsDefault = dto.IsDefault,
            TenantId = _userContext.TenantId,
            Steps = dto.Steps
                .OrderBy(s => s.Sort)
                .Select(s => new WorkflowStep
                {
                    Name = s.Name.Trim(),
                    Role = s.Role,
                    Sort = s.Sort,
                    AutoAssignToRole = s.AutoAssignToRole,
                    TenantId = _userContext.TenantId,
                })
                .ToList(),
        };

        _dbContext.WorkflowDefinitions.Add(workflow);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return (await ListWorkflowsAsync(cancellationToken)).First(w => w.Id == workflow.Id);
    }

    public async Task<PageList<WorkItemDto>> ListWorkItemsAsync(
        WorkItemFilter filter,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyTenantFilterFor(_dbContext.WorkItems.AsNoTracking())
            .Include(w => w.ProjectItem)
            .Include(w => w.ProjectIteration)
            .Include(w => w.WorkflowDefinition)
            .AsQueryable();

        if (filter.ProjectItemId.HasValue)
        {
            query = query.Where(w => w.ProjectItemId == filter.ProjectItemId.Value);
        }

        if (filter.ProjectIterationId.HasValue)
        {
            query = query.Where(w => w.ProjectIterationId == filter.ProjectIterationId.Value);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(w => w.Status == filter.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.AssigneeEmail))
        {
            var assignee = filter.AssigneeEmail.Trim().ToLowerInvariant();
            query = query.Where(w => w.AssigneeEmail == assignee);
        }

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var keyword = filter.Keyword.Trim();
            query = query.Where(w => w.Title.Contains(keyword));
        }

        query = query.OrderByDescending(w => w.Priority).ThenByDescending(w => w.CreatedTime);

        var count = await query.CountAsync(cancellationToken);
        var data = await query
            .Skip((filter.PageIndex - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(w => new WorkItemDto
            {
                Id = w.Id,
                ProjectItemId = w.ProjectItemId,
                ProjectName = w.ProjectItem!.Name,
                ProjectIterationId = w.ProjectIterationId,
                IterationName = w.ProjectIteration!.Name,
                WorkflowDefinitionId = w.WorkflowDefinitionId,
                WorkflowName = w.WorkflowDefinition != null ? w.WorkflowDefinition.Name : null,
                Title = w.Title,
                Description = w.Description,
                ExecutionContent = w.ExecutionContent,
                Status = w.Status,
                Priority = w.Priority,
                AssigneeEmail = w.AssigneeEmail,
                ReporterEmail = w.ReporterEmail,
                EstimateHours = w.EstimateHours,
                ActualHours = w.ActualHours,
                DueDate = w.DueDate,
                CreatedTime = w.CreatedTime,
            })
            .ToListAsync(cancellationToken);

        return new PageList<WorkItemDto>
        {
            Count = count,
            Data = data,
            PageIndex = filter.PageIndex,
        };
    }

    public async Task<WorkItemDto> CreateWorkItemAsync(
        WorkItemCreateDto dto,
        CancellationToken cancellationToken = default
    )
    {
        await EnsureProjectAccessAsync(dto.ProjectItemId, cancellationToken);

        var project = await _dbContext.ProjectItems
            .AsNoTracking()
            .FirstAsync(p => p.Id == dto.ProjectItemId, cancellationToken);
        var iterationExists = await _dbContext.ProjectIterations.AnyAsync(
            i => i.Id == dto.ProjectIterationId && i.ProjectItemId == dto.ProjectItemId,
            cancellationToken
        );
        if (!iterationExists)
        {
            throw new BusinessException("The selected iteration does not belong to the project.", StatusCodes.Status400BadRequest);
        }

        var workflowId = dto.WorkflowDefinitionId ?? project.DefaultWorkflowDefinitionId;
        if (workflowId.HasValue)
        {
            await EnsureWorkflowExistsAsync(workflowId.Value, cancellationToken);
        }

        var workItem = new WorkItem
        {
            ProjectItemId = dto.ProjectItemId,
            ProjectIterationId = dto.ProjectIterationId,
            WorkflowDefinitionId = workflowId,
            Title = dto.Title.Trim(),
            Description = dto.Description,
            ExecutionContent = dto.ExecutionContent,
            Priority = dto.Priority,
            AssigneeEmail = NormalizeEmail(dto.AssigneeEmail),
            ReporterEmail = _userContext.Email,
            DueDate = dto.DueDate,
            EstimateHours = dto.EstimateHours,
            TenantId = project.TenantId,
        };

        if (string.IsNullOrWhiteSpace(workItem.AssigneeEmail) && workflowId.HasValue)
        {
            workItem.AssigneeEmail = await ResolveAutoAssigneeAsync(
                dto.ProjectItemId,
                workflowId.Value,
                cancellationToken
            );
        }

        _dbContext.WorkItems.Add(workItem);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _dbContext.WorkItemActivities.Add(new WorkItemActivity
        {
            WorkItemId = workItem.Id,
            Type = WorkItemActivityType.Comment,
            OperatorEmail = NormalizeEmail(_userContext.Email) ?? workItem.ReporterEmail ?? "system",
            Content = $"Created work item: {workItem.Title}",
            TenantId = workItem.TenantId,
        });
        if (!string.IsNullOrWhiteSpace(dto.ExecutionContent))
        {
            _dbContext.WorkItemActivities.Add(new WorkItemActivity
            {
                WorkItemId = workItem.Id,
                Type = WorkItemActivityType.Execution,
                OperatorEmail = NormalizeEmail(_userContext.Email) ?? workItem.ReporterEmail ?? "system",
                Content = dto.ExecutionContent!,
                TenantId = workItem.TenantId,
            });
        }
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetWorkItemAsync(workItem.Id, cancellationToken)
            ?? throw new BusinessException("Work item was not created.");
    }

    public async Task<WorkItemDto?> GetWorkItemAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await ApplyTenantFilterFor(_dbContext.WorkItems.AsNoTracking())
            .Include(w => w.ProjectItem)
            .Include(w => w.ProjectIteration)
            .Include(w => w.WorkflowDefinition)
            .Where(w => w.Id == id)
            .Select(w => new WorkItemDto
            {
                Id = w.Id,
                ProjectItemId = w.ProjectItemId,
                ProjectName = w.ProjectItem!.Name,
                ProjectIterationId = w.ProjectIterationId,
                IterationName = w.ProjectIteration!.Name,
                WorkflowDefinitionId = w.WorkflowDefinitionId,
                WorkflowName = w.WorkflowDefinition != null ? w.WorkflowDefinition.Name : null,
                Title = w.Title,
                Description = w.Description,
                ExecutionContent = w.ExecutionContent,
                Status = w.Status,
                Priority = w.Priority,
                AssigneeEmail = w.AssigneeEmail,
                ReporterEmail = w.ReporterEmail,
                EstimateHours = w.EstimateHours,
                ActualHours = w.ActualHours,
                DueDate = w.DueDate,
                CreatedTime = w.CreatedTime,
                Activities = w.Activities
                    .OrderByDescending(a => a.CreatedTime)
                    .Select(a => new WorkItemActivityDto
                    {
                        Id = a.Id,
                        Type = a.Type,
                        OperatorEmail = a.OperatorEmail,
                        Content = a.Content,
                        AttachmentPath = a.AttachmentPath,
                        AttachmentUrl = a.AttachmentUrl,
                        CreatedTime = a.CreatedTime,
                    })
                    .ToList(),
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> UpdateWorkItemAsync(
        Guid id,
        WorkItemUpdateDto dto,
        CancellationToken cancellationToken = default
    )
    {
        var item = await _dbContext.WorkItems.FirstOrDefaultAsync(w => w.Id == id, cancellationToken);
        if (item is null || !await HasPermissionAsync(item.ProjectItemId))
        {
            return false;
        }

        item.Title = dto.Title?.Trim() ?? item.Title;
        item.Description = dto.Description ?? item.Description;
        item.Status = dto.Status ?? item.Status;
        item.Priority = dto.Priority ?? item.Priority;
        item.AssigneeEmail = dto.AssigneeEmail is null ? item.AssigneeEmail : NormalizeEmail(dto.AssigneeEmail);
        item.DueDate = dto.DueDate ?? item.DueDate;
        item.EstimateHours = dto.EstimateHours ?? item.EstimateHours;
        item.UpdatedTime = DateTimeOffset.UtcNow;

        return await _dbContext.SaveChangesAsync(cancellationToken) > 0;
    }

    public async Task<bool> MoveWorkItemAsync(
        Guid id,
        WorkItemStatus status,
        string? assigneeEmail,
        CancellationToken cancellationToken = default
    )
    {
        var item = await _dbContext.WorkItems.FirstOrDefaultAsync(w => w.Id == id, cancellationToken);
        if (item is null || !await HasPermissionAsync(item.ProjectItemId))
        {
            return false;
        }

        var oldStatus = item.Status;
        item.Status = status;
        item.AssigneeEmail = assigneeEmail is null ? item.AssigneeEmail : NormalizeEmail(assigneeEmail);
        item.UpdatedTime = DateTimeOffset.UtcNow;

        _dbContext.WorkItemActivities.Add(new WorkItemActivity
        {
            WorkItemId = item.Id,
            Type = WorkItemActivityType.StatusChanged,
            OperatorEmail = NormalizeEmail(_userContext.Email) ?? item.ReporterEmail ?? "system",
            Content = $"Status changed from {oldStatus} to {status}.",
            TenantId = item.TenantId,
        });
        return await _dbContext.SaveChangesAsync(cancellationToken) > 0;
    }

    public async Task<bool> LogTimeAsync(TimeEntryCreateDto dto, CancellationToken cancellationToken = default)
    {
        var workItem = await _dbContext.WorkItems.FirstOrDefaultAsync(w => w.Id == dto.WorkItemId, cancellationToken);
        if (workItem is null || !await HasPermissionAsync(workItem.ProjectItemId))
        {
            return false;
        }

        var entry = new TimeEntry
        {
            WorkItemId = dto.WorkItemId,
            UserEmail = NormalizeEmail(dto.UserEmail) ?? NormalizeEmail(_userContext.Email) ?? throw new BusinessException("User email is required for time entry.", StatusCodes.Status400BadRequest),
            WorkDate = dto.WorkDate,
            Hours = dto.Hours,
            Description = dto.Description,
            TenantId = workItem.TenantId,
        };
        workItem.ActualHours += dto.Hours;
        workItem.UpdatedTime = DateTimeOffset.UtcNow;

        _dbContext.TimeEntries.Add(entry);
        _dbContext.WorkItemActivities.Add(new WorkItemActivity
        {
            WorkItemId = workItem.Id,
            Type = WorkItemActivityType.Execution,
            OperatorEmail = entry.UserEmail,
            Content = $"Logged {dto.Hours:0.##}h on {dto.WorkDate:yyyy-MM-dd}. {dto.Description}".Trim(),
            TenantId = workItem.TenantId,
        });
        return await _dbContext.SaveChangesAsync(cancellationToken) > 0;
    }

    public async Task<List<WorkItemActivityDto>> ListWorkItemActivitiesAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        var workItem = await _dbContext.WorkItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (workItem is null || !await HasPermissionAsync(workItem.ProjectItemId))
        {
            throw new BusinessException("Work item not found or access denied.", StatusCodes.Status404NotFound);
        }

        return await ApplyTenantFilterFor(_dbContext.WorkItemActivities.AsNoTracking())
            .Where(x => x.WorkItemId == id)
            .OrderByDescending(x => x.CreatedTime)
            .Select(x => new WorkItemActivityDto
            {
                Id = x.Id,
                Type = x.Type,
                OperatorEmail = x.OperatorEmail,
                Content = x.Content,
                AttachmentPath = x.AttachmentPath,
                AttachmentUrl = x.AttachmentUrl,
                CreatedTime = x.CreatedTime,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<WorkItemActivityDto> AddWorkItemActivityAsync(
        Guid workItemId,
        WorkItemActivityCreateDto dto,
        CancellationToken cancellationToken = default
    )
    {
        var workItem = await _dbContext.WorkItems.FirstOrDefaultAsync(x => x.Id == workItemId, cancellationToken)
            ?? throw new BusinessException("Work item not found.", StatusCodes.Status404NotFound);

        if (!await HasPermissionAsync(workItem.ProjectItemId))
        {
            throw new BusinessException("Work item not found or access denied.", StatusCodes.Status404NotFound);
        }

        var activity = new WorkItemActivity
        {
            WorkItemId = workItemId,
            Type = dto.Type,
            OperatorEmail = NormalizeEmail(_userContext.Email) ?? workItem.ReporterEmail ?? "system",
            Content = dto.Content.Trim(),
            AttachmentPath = dto.AttachmentPath,
            AttachmentUrl = dto.AttachmentUrl,
            TenantId = workItem.TenantId,
        };

        _dbContext.WorkItemActivities.Add(activity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new WorkItemActivityDto
        {
            Id = activity.Id,
            Type = activity.Type,
            OperatorEmail = activity.OperatorEmail,
            Content = activity.Content,
            AttachmentPath = activity.AttachmentPath,
            AttachmentUrl = activity.AttachmentUrl,
            CreatedTime = activity.CreatedTime,
        };
    }

    public async Task<bool> UpdateExecutionContentAsync(
        Guid workItemId,
        WorkItemExecutionUpdateDto dto,
        CancellationToken cancellationToken = default
    )
    {
        var workItem = await _dbContext.WorkItems.FirstOrDefaultAsync(x => x.Id == workItemId, cancellationToken)
            ?? throw new BusinessException("Work item not found.", StatusCodes.Status404NotFound);

        if (!await HasPermissionAsync(workItem.ProjectItemId))
        {
            throw new BusinessException("Work item not found or access denied.", StatusCodes.Status404NotFound);
        }

        workItem.ExecutionContent = dto.ExecutionContent.Trim();
        workItem.UpdatedTime = DateTimeOffset.UtcNow;

        _dbContext.WorkItemActivities.Add(new WorkItemActivity
        {
            WorkItemId = workItem.Id,
            Type = WorkItemActivityType.Execution,
            OperatorEmail = NormalizeEmail(_userContext.Email) ?? workItem.ReporterEmail ?? "system",
            Content = workItem.ExecutionContent,
            TenantId = workItem.TenantId,
        });

        return await _dbContext.SaveChangesAsync(cancellationToken) > 0;
    }

    public async Task<UploadResult> UploadWorkItemImageAsync(
        IFormFile file,
        Guid? workItemId,
        CancellationToken cancellationToken = default
    )
    {
        if (workItemId.HasValue)
        {
            var workItem = await _dbContext.WorkItems.FirstOrDefaultAsync(x => x.Id == workItemId.Value, cancellationToken)
                ?? throw new BusinessException("Work item not found.", StatusCodes.Status404NotFound);

            if (!await HasPermissionAsync(workItem.ProjectItemId))
            {
                throw new BusinessException("Work item not found or access denied.", StatusCodes.Status404NotFound);
            }

            var upload = await _localFileStorageService.SaveImageAsync(file, "work-items", cancellationToken);
            _dbContext.WorkItemActivities.Add(new WorkItemActivity
            {
                WorkItemId = workItem.Id,
                Type = WorkItemActivityType.Attachment,
                OperatorEmail = NormalizeEmail(_userContext.Email) ?? workItem.ReporterEmail ?? "system",
                Content = file.FileName,
                AttachmentPath = upload.FilePath,
                AttachmentUrl = upload.Url,
                TenantId = workItem.TenantId,
            });
            await _dbContext.SaveChangesAsync(cancellationToken);
            return upload;
        }

        return await _localFileStorageService.SaveImageAsync(file, "project-management", cancellationToken);
    }

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var projects = ApplyTenantFilter(_dbContext.ProjectItems.AsNoTracking());
        var workItems = ApplyTenantFilterFor(_dbContext.WorkItems.AsNoTracking());

        var statusMetrics = await workItems
            .GroupBy(w => w.Status)
            .Select(g => new StatusMetricDto(g.Key.ToString(), g.Count()))
            .ToListAsync(cancellationToken);

        return new DashboardDto
        {
            ProjectCount = await projects.CountAsync(cancellationToken),
            ActiveProjectCount = await projects.CountAsync(p => p.Status == ProjectStatus.Active, cancellationToken),
            WorkItemCount = await workItems.CountAsync(cancellationToken),
            DoneWorkItemCount = await workItems.CountAsync(w => w.Status == WorkItemStatus.Done, cancellationToken),
            TotalEstimateHours = await workItems.SumAsync(w => w.EstimateHours, cancellationToken),
            TotalActualHours = await workItems.SumAsync(w => w.ActualHours, cancellationToken),
            TotalBudget = await projects.SumAsync(p => p.Budget, cancellationToken),
            TotalActualCost = await projects.SumAsync(p => p.ActualCost, cancellationToken),
            WorkItemStatusMetrics = statusMetrics,
        };
    }

    public async Task<byte[]> ExportProjectReportCsvAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        await EnsureProjectAccessAsync(projectId, cancellationToken);

        var items = await ApplyTenantFilterFor(_dbContext.WorkItems.AsNoTracking())
            .Include(w => w.ProjectItem)
            .Include(w => w.ProjectIteration)
            .Where(w => w.ProjectItemId == projectId)
            .OrderBy(w => w.ProjectIteration!.StartDate)
            .ThenBy(w => w.CreatedTime)
            .Select(w => new WorkItemDto
            {
                Id = w.Id,
                ProjectItemId = w.ProjectItemId,
                ProjectName = w.ProjectItem!.Name,
                ProjectIterationId = w.ProjectIterationId,
                IterationName = w.ProjectIteration!.Name,
                WorkflowDefinitionId = w.WorkflowDefinitionId,
                WorkflowName = w.WorkflowDefinition != null ? w.WorkflowDefinition.Name : null,
                Title = w.Title,
                Description = w.Description,
                ExecutionContent = w.ExecutionContent,
                Status = w.Status,
                Priority = w.Priority,
                AssigneeEmail = w.AssigneeEmail,
                ReporterEmail = w.ReporterEmail,
                EstimateHours = w.EstimateHours,
                ActualHours = w.ActualHours,
                DueDate = w.DueDate,
                CreatedTime = w.CreatedTime,
            })
            .ToListAsync(cancellationToken);

        var builder = new StringBuilder();
        builder.AppendLine("Title,Iteration,Status,Priority,Assignee,EstimateHours,ActualHours,DueDate");
        foreach (var item in items)
        {
            builder.AppendLine(string.Join(",", [
                EscapeCsv(item.Title),
                EscapeCsv(item.IterationName),
                item.Status.ToString(),
                item.Priority.ToString(),
                EscapeCsv(item.AssigneeEmail ?? string.Empty),
                item.EstimateHours.ToString("0.##"),
                item.ActualHours.ToString("0.##"),
                item.DueDate?.ToString("yyyy-MM-dd") ?? string.Empty,
            ]));
        }

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
    }

    public override async Task<bool> HasPermissionAsync(Guid id)
    {
        if (_userContext.IsAdmin)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(_userContext.Email))
        {
            return false;
        }

        var email = _userContext.Email.Trim().ToLowerInvariant();
        var query = _dbContext.ProjectMembers
            .AsNoTracking()
            .Where(m => m.ProjectItemId == id && m.Email == email);

        query = ApplyTenantFilterFor(query);
        return await query.AnyAsync();
    }

    private async Task EnsureProjectAccessAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var exists = await ApplyTenantFilter(_dbContext.ProjectItems.AsNoTracking())
            .AnyAsync(p => p.Id == projectId, cancellationToken);
        if (!exists || !await HasPermissionAsync(projectId))
        {
            throw new BusinessException("Project not found or access denied.", StatusCodes.Status404NotFound);
        }
    }

    private async Task EnsureWorkflowExistsAsync(Guid workflowDefinitionId, CancellationToken cancellationToken)
    {
        var exists = await ApplyTenantFilterFor(_dbContext.WorkflowDefinitions.AsNoTracking())
            .AnyAsync(x => x.Id == workflowDefinitionId, cancellationToken);
        if (!exists)
        {
            throw new BusinessException("Workflow not found.", StatusCodes.Status400BadRequest);
        }
    }

    private async Task<Guid?> ResolveProjectWorkflowAsync(Guid? requestedWorkflowId, CancellationToken cancellationToken)
    {
        if (requestedWorkflowId.HasValue)
        {
            await EnsureWorkflowExistsAsync(requestedWorkflowId.Value, cancellationToken);
            return requestedWorkflowId.Value;
        }

        return await ApplyTenantFilterFor(_dbContext.WorkflowDefinitions.AsNoTracking())
            .Where(x => x.IsDefault)
            .OrderBy(x => x.Name)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static string? NormalizeEmail(string? email)
    {
        return string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
    }

    private async Task SyncProjectOwnerMemberAsync(
        ProjectItem project,
        string? previousOwnerEmail,
        string? nextOwnerEmail,
        CancellationToken cancellationToken)
    {
        if (string.Equals(previousOwnerEmail, nextOwnerEmail, StringComparison.OrdinalIgnoreCase))
        {
            if (!string.IsNullOrWhiteSpace(nextOwnerEmail))
            {
                var currentOwner = await _dbContext.ProjectMembers
                    .FirstOrDefaultAsync(m => m.ProjectItemId == project.Id && m.Email == nextOwnerEmail, cancellationToken);
                if (currentOwner is not null)
                {
                    currentOwner.Role = ProjectRole.Owner;
                    currentOwner.AllocationPercent = 100;
                    currentOwner.UpdatedTime = DateTimeOffset.UtcNow;
                }
            }

            return;
        }

        if (!string.IsNullOrWhiteSpace(previousOwnerEmail))
        {
            var previousOwner = await _dbContext.ProjectMembers
                .FirstOrDefaultAsync(m => m.ProjectItemId == project.Id && m.Email == previousOwnerEmail, cancellationToken);
            if (previousOwner is not null && previousOwner.Role == ProjectRole.Owner)
            {
                _dbContext.ProjectMembers.Remove(previousOwner);
            }
        }

        if (string.IsNullOrWhiteSpace(nextOwnerEmail))
        {
            return;
        }

        var nextOwner = await _dbContext.ProjectMembers
            .FirstOrDefaultAsync(m => m.ProjectItemId == project.Id && m.Email == nextOwnerEmail, cancellationToken);
        if (nextOwner is null)
        {
            _dbContext.ProjectMembers.Add(new ProjectMember
            {
                ProjectItemId = project.Id,
                Email = nextOwnerEmail,
                DisplayName = nextOwnerEmail,
                Role = ProjectRole.Owner,
                AllocationPercent = 100,
                TenantId = project.TenantId,
            });
            return;
        }

        nextOwner.Role = ProjectRole.Owner;
        nextOwner.AllocationPercent = 100;
        nextOwner.UpdatedTime = DateTimeOffset.UtcNow;
    }

    private static void ValidateDateRange(DateOnly startDate, DateOnly endDate, string message)
    {
        if (endDate < startDate)
        {
            throw new BusinessException(message, StatusCodes.Status400BadRequest);
        }
    }

    private IQueryable<TEntity> ApplyTenantFilterFor<TEntity>(IQueryable<TEntity> query)
        where TEntity : class, ITenantEntityBase
    {
        // ContextBase applies the tenant filter for every tenant-scoped entity.
        return query;
    }

    private async Task<string?> ResolveAutoAssigneeAsync(
        Guid projectId,
        Guid workflowDefinitionId,
        CancellationToken cancellationToken
    )
    {
        var firstStepRole = await _dbContext.WorkflowSteps
            .AsNoTracking()
            .Where(s => s.WorkflowDefinitionId == workflowDefinitionId && s.AutoAssignToRole)
            .OrderBy(s => s.Sort)
            .Select(s => s.Role)
            .FirstOrDefaultAsync(cancellationToken);

        return await _dbContext.ProjectMembers
            .AsNoTracking()
            .Where(m => m.ProjectItemId == projectId && m.Role == firstStepRole)
            .OrderBy(m => m.DisplayName)
            .Select(m => m.Email)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static string EscapeCsv(string value)
    {
        if (!value.Contains(',') && !value.Contains('"') && !value.Contains('\n'))
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
