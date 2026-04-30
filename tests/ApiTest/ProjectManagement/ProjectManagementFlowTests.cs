using ApiTest.Data;
using Perigon.AspNetCore.Constants;
using Perigon.AspNetCore.Models;
using ProjectManagementMod.Models;
using Share.Models.Auth;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SystemMod.Models;

namespace ApiTest.ProjectManagement;

public class ProjectManagementFlowTests
{
    [ClassDataSource<TestHttpClientData>(Shared = SharedType.PerTestSession)]
    [Test]
    public async Task ProjectManagementCoreFlow_ShouldCreateProjectAndCompleteTaskLifecycle(TestHttpClientData httpClientData)
    {
        var adminClient = httpClientData.HttpClient;
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var roleName = $"ProjectMember{suffix}";
        var userName = $"pmuser{suffix}";
        var email = $"pmuser.{suffix}@example.com";
        const string password = "ProjectD.2026";

        var userClient = await CreateProjectUserAsync(adminClient, suffix, roleName, userName, email, password);

        var workflowResponse = await userClient.PostAsJsonAsync("/api/project-management/workflows", new WorkflowCreateDto
        {
            Name = $"Delivery Flow {suffix}",
            Description = "Workflow for integration validation",
            IsDefault = true,
            Steps =
            [
                new WorkflowStepDto { Name = "Backlog", Role = Entity.ProjectManagementMod.ProjectRole.Manager, Sort = 1, AutoAssignToRole = true },
                new WorkflowStepDto { Name = "Build", Role = Entity.ProjectManagementMod.ProjectRole.Developer, Sort = 2, AutoAssignToRole = true },
                new WorkflowStepDto { Name = "Review", Role = Entity.ProjectManagementMod.ProjectRole.Reviewer, Sort = 3, AutoAssignToRole = false },
            ],
        });

        await Assert.That(workflowResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var workflow = await workflowResponse.Content.ReadFromJsonAsync<WorkflowDefinitionDto>();
        await Assert.That(workflow).IsNotNull();
        await Assert.That(workflow!.Steps.Count).IsEqualTo(3);

        var projectResponse = await userClient.PostAsJsonAsync("/api/project-management/projects", new ProjectCreateDto
        {
            Name = $"Project {suffix}",
            Key = $"P{suffix[..4].ToUpperInvariant()}",
            Description = "Integration flow project",
            Budget = 50000,
            PlannedStartDate = new DateOnly(2026, 5, 1),
            PlannedEndDate = new DateOnly(2026, 5, 31),
            EstimatedDays = 30,
            DefaultWorkflowDefinitionId = workflow.Id,
        });

        await Assert.That(projectResponse.StatusCode).IsEqualTo(HttpStatusCode.Created);
        var project = await projectResponse.Content.ReadFromJsonAsync<ProjectDetailDto>();
        await Assert.That(project).IsNotNull();
        await Assert.That(project!.DefaultWorkflowDefinitionId).IsEqualTo(workflow.Id);

        var iterationResponse = await userClient.PostAsJsonAsync("/api/project-management/iterations", new ProjectIterationCreateDto
        {
            ProjectItemId = project.Id,
            Name = $"Sprint {suffix}",
            Code = $"SP{suffix[..4].ToUpperInvariant()}",
            Goal = "Validate end to end project flow",
            StartDate = new DateOnly(2026, 5, 1),
            EndDate = new DateOnly(2026, 5, 14),
        });

        await Assert.That(iterationResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var iteration = await iterationResponse.Content.ReadFromJsonAsync<ProjectIterationDto>();
        await Assert.That(iteration).IsNotNull();

        var memberResponse = await userClient.PostAsJsonAsync("/api/project-management/members", new ProjectMemberCreateDto
        {
            ProjectItemId = project.Id,
            Email = "admin@default.com",
            DisplayName = "Platform Admin",
            Role = Entity.ProjectManagementMod.ProjectRole.Reviewer,
            AllocationPercent = 20,
        });

        await Assert.That(memberResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var member = await memberResponse.Content.ReadFromJsonAsync<ProjectMemberDto>();
        await Assert.That(member).IsNotNull();
        await Assert.That(member!.Email).IsEqualTo("admin@default.com");

        var workItemResponse = await userClient.PostAsJsonAsync("/api/project-management/work-items", new WorkItemCreateDto
        {
            ProjectItemId = project.Id,
            ProjectIterationId = iteration!.Id,
            WorkflowDefinitionId = workflow.Id,
            Title = $"Implement feature {suffix}",
            Description = "## Scope\n- project\n- workflow\n- time tracking",
            ExecutionContent = "### Initial Plan\n- create resource\n- validate state",
            Priority = Entity.ProjectManagementMod.WorkItemPriority.High,
            AssigneeEmail = email,
            DueDate = new DateOnly(2026, 5, 10),
            EstimateHours = 8,
        });

        await Assert.That(workItemResponse.StatusCode).IsEqualTo(HttpStatusCode.Created);
        var workItem = await workItemResponse.Content.ReadFromJsonAsync<WorkItemDto>();
        await Assert.That(workItem).IsNotNull();
        await Assert.That(workItem!.ExecutionContent).IsEqualTo("### Initial Plan\n- create resource\n- validate state");

        var moveToProgress = await userClient.PatchAsync($"/api/project-management/work-items/{workItem.Id}/move?status={(int)Entity.ProjectManagementMod.WorkItemStatus.InProgress}", null);
        await Assert.That(moveToProgress.StatusCode).IsEqualTo(HttpStatusCode.NoContent);

        var executionUpdate = await userClient.PutAsJsonAsync($"/api/project-management/work-items/{workItem.Id}/execution", new WorkItemExecutionUpdateDto
        {
            ExecutionContent = "### Progress Update\n- workflow linked\n- project member added",
        });
        await Assert.That(executionUpdate.StatusCode).IsEqualTo(HttpStatusCode.NoContent);

        var commentResponse = await userClient.PostAsJsonAsync($"/api/project-management/work-items/{workItem.Id}/activities", new WorkItemActivityCreateDto
        {
            Type = Entity.ProjectManagementMod.WorkItemActivityType.Comment,
            Content = "Ready for reviewer validation.",
        });
        await Assert.That(commentResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var timeEntryResponse = await userClient.PostAsJsonAsync("/api/project-management/time-entries", new TimeEntryCreateDto
        {
            WorkItemId = workItem.Id,
            WorkDate = new DateOnly(2026, 5, 2),
            Hours = 2.5,
            Description = "Implemented workflow binding",
        });
        await Assert.That(timeEntryResponse.StatusCode).IsEqualTo(HttpStatusCode.NoContent);

        var moveToReview = await userClient.PatchAsync($"/api/project-management/work-items/{workItem.Id}/move?status={(int)Entity.ProjectManagementMod.WorkItemStatus.InReview}", null);
        await Assert.That(moveToReview.StatusCode).IsEqualTo(HttpStatusCode.NoContent);

        var moveToDone = await userClient.PatchAsync($"/api/project-management/work-items/{workItem.Id}/move?status={(int)Entity.ProjectManagementMod.WorkItemStatus.Done}", null);
        await Assert.That(moveToDone.StatusCode).IsEqualTo(HttpStatusCode.NoContent);

        var detailResponse = await userClient.GetAsync($"/api/project-management/work-items/{workItem.Id}");
        await Assert.That(detailResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var detail = await detailResponse.Content.ReadFromJsonAsync<WorkItemDto>();
        await Assert.That(detail).IsNotNull();
        await Assert.That(detail!.Status).IsEqualTo(Entity.ProjectManagementMod.WorkItemStatus.Done);
        await Assert.That(detail.ActualHours).IsEqualTo(2.5);
        await Assert.That(detail.ExecutionContent).IsEqualTo("### Progress Update\n- workflow linked\n- project member added");
        await Assert.That(detail.Activities.Count).IsGreaterThanOrEqualTo(4);

        var activitiesResponse = await userClient.GetAsync($"/api/project-management/work-items/{workItem.Id}/activities");
        await Assert.That(activitiesResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var activities = await activitiesResponse.Content.ReadFromJsonAsync<List<WorkItemActivityDto>>();
        await Assert.That(activities).IsNotNull();
        await Assert.That(activities!.Any(x => x.Type == Entity.ProjectManagementMod.WorkItemActivityType.Comment)).IsTrue();
        await Assert.That(activities.Any(x => x.Type == Entity.ProjectManagementMod.WorkItemActivityType.StatusChanged)).IsTrue();

        var projectDetailResponse = await userClient.GetAsync($"/api/project-management/projects/{project.Id}");
        await Assert.That(projectDetailResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var projectDetail = await projectDetailResponse.Content.ReadFromJsonAsync<ProjectDetailDto>();
        await Assert.That(projectDetail).IsNotNull();
        await Assert.That(projectDetail!.OwnerEmail).IsEqualTo(email);
        await Assert.That(projectDetail.Members.Any(x => x.Email == email && x.Role == Entity.ProjectManagementMod.ProjectRole.Owner)).IsTrue();
        await Assert.That(projectDetail!.Members.Any(x => x.Email == "admin@default.com")).IsTrue();
        await Assert.That(projectDetail.Iterations.Count).IsEqualTo(1);

        var dashboardResponse = await userClient.GetAsync("/api/project-management/dashboard");
        await Assert.That(dashboardResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var dashboard = await dashboardResponse.Content.ReadFromJsonAsync<DashboardDto>();
        await Assert.That(dashboard).IsNotNull();
        await Assert.That(dashboard!.ProjectCount).IsGreaterThan(0);
        await Assert.That(dashboard.DoneWorkItemCount).IsGreaterThan(0);
    }

    [ClassDataSource<TestHttpClientData>(Shared = SharedType.PerTestSession)]
    [Test]
    public async Task UploadSvgImage_ShouldRejectUnsupportedFileType(TestHttpClientData httpClientData)
    {
        var adminClient = httpClientData.HttpClient;
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var roleName = $"ProjectUpload{suffix}";
        var userName = $"uploaduser{suffix}";
        var email = $"uploaduser.{suffix}@example.com";
        const string password = "ProjectD.2026";

        var userClient = await CreateProjectUserAsync(adminClient, suffix, roleName, userName, email, password);
        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert('x')</script></svg>"u8.ToArray());
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/svg+xml");
        form.Add(fileContent, "file", "test.svg");

        var response = await userClient.PostAsync("/api/project-management/uploads/images", form);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
    }

    [ClassDataSource<TestHttpClientData>(Shared = SharedType.PerTestSession)]
    [Test]
    public async Task UpdateProjectOwner_ShouldTransferProjectAccessToNewOwner(TestHttpClientData httpClientData)
    {
        var adminClient = httpClientData.HttpClient;
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var originalOwnerEmail = $"owner.{suffix}@example.com";
        var originalOwnerClient = await CreateProjectUserAsync(
            adminClient,
            suffix,
            $"ProjectOwner{suffix}",
            $"owner{suffix}",
            originalOwnerEmail,
            "ProjectD.2026"
        );

        var workflowResponse = await originalOwnerClient.PostAsJsonAsync("/api/project-management/workflows", new WorkflowCreateDto
        {
            Name = $"Owner Flow {suffix}",
            Description = "Workflow for owner transfer validation",
            IsDefault = false,
            Steps =
            [
                new WorkflowStepDto { Name = "Todo", Role = Entity.ProjectManagementMod.ProjectRole.Owner, Sort = 1, AutoAssignToRole = true },
                new WorkflowStepDto { Name = "Doing", Role = Entity.ProjectManagementMod.ProjectRole.Developer, Sort = 2, AutoAssignToRole = true },
            ],
        });
        workflowResponse.EnsureSuccessStatusCode();
        var workflow = await workflowResponse.Content.ReadFromJsonAsync<WorkflowDefinitionDto>()
            ?? throw new InvalidOperationException("Failed to create workflow.");

        var createProjectResponse = await originalOwnerClient.PostAsJsonAsync("/api/project-management/projects", new ProjectCreateDto
        {
            Name = $"Owner Transfer {suffix}",
            Key = $"T{suffix[..4].ToUpperInvariant()}",
            Description = "Project owner transfer test",
            Budget = 1000,
            PlannedStartDate = new DateOnly(2026, 6, 1),
            PlannedEndDate = new DateOnly(2026, 6, 30),
            EstimatedDays = 30,
            DefaultWorkflowDefinitionId = workflow.Id,
        });
        createProjectResponse.EnsureSuccessStatusCode();
        var project = await createProjectResponse.Content.ReadFromJsonAsync<ProjectDetailDto>()
            ?? throw new InvalidOperationException("Failed to create project.");

        var nextOwnerEmail = $"next-owner.{suffix}@example.com";
        var nextOwnerClient = await CreateProjectUserAsync(
            adminClient,
            $"next{suffix}",
            $"ProjectOwnerNext{suffix}",
            $"nextowner{suffix}",
            nextOwnerEmail,
            "ProjectD.2026"
        );

        var updateResponse = await originalOwnerClient.PutAsJsonAsync($"/api/project-management/projects/{project.Id}", new ProjectUpdateDto
        {
            OwnerEmail = nextOwnerEmail,
        });

        await Assert.That(updateResponse.StatusCode).IsEqualTo(HttpStatusCode.NoContent);

        var projectDetailResponse = await nextOwnerClient.GetAsync($"/api/project-management/projects/{project.Id}");
        await Assert.That(projectDetailResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var updatedProject = await projectDetailResponse.Content.ReadFromJsonAsync<ProjectDetailDto>();
        await Assert.That(updatedProject).IsNotNull();
        await Assert.That(updatedProject!.OwnerEmail).IsEqualTo(nextOwnerEmail);
        await Assert.That(updatedProject.Members.Any(x => x.Email == nextOwnerEmail && x.Role == Entity.ProjectManagementMod.ProjectRole.Owner)).IsTrue();
        await Assert.That(updatedProject.Members.Any(x => x.Email == originalOwnerEmail && x.Role == Entity.ProjectManagementMod.ProjectRole.Owner)).IsFalse();

        var newOwnerIterationResponse = await nextOwnerClient.PostAsJsonAsync("/api/project-management/iterations", new ProjectIterationCreateDto
        {
            ProjectItemId = project.Id,
            Name = $"Transfer Sprint {suffix}",
            Code = $"TR{suffix[..4].ToUpperInvariant()}",
            Goal = "Ensure new owner has access",
            StartDate = new DateOnly(2026, 6, 1),
            EndDate = new DateOnly(2026, 6, 14),
        });
        await Assert.That(newOwnerIterationResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var previousOwnerIterationResponse = await originalOwnerClient.PostAsJsonAsync("/api/project-management/iterations", new ProjectIterationCreateDto
        {
            ProjectItemId = project.Id,
            Name = $"Former Owner Sprint {suffix}",
            Code = $"FO{suffix[..4].ToUpperInvariant()}",
            Goal = "Former owner should not retain implicit access",
            StartDate = new DateOnly(2026, 6, 15),
            EndDate = new DateOnly(2026, 6, 28),
        });
        await Assert.That(previousOwnerIterationResponse.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    private static async Task<HttpClient> CreateProjectUserAsync(
        HttpClient adminClient,
        string suffix,
        string roleName,
        string userName,
        string email,
        string password)
    {
        var rolesResponse = await adminClient.GetAsync("/api/systemrole?pageIndex=1&pageSize=50");
        rolesResponse.EnsureSuccessStatusCode();
        var roles = await rolesResponse.Content.ReadFromJsonAsync<PageList<SystemRoleDto>>()
            ?? throw new InvalidOperationException("Failed to query roles.");
        var builtInUserRole = roles.Data.FirstOrDefault(x => x.Name == WebConst.User)
            ?? throw new InvalidOperationException("Built-in user role not found.");

        var customRoleResponse = await adminClient.PostAsJsonAsync("/api/systemrole", new SystemRoleCreateDto
        {
            Name = roleName,
            DisplayName = $"Project Member {suffix}",
            Description = "Project management integration role",
        });
        customRoleResponse.EnsureSuccessStatusCode();
        var customRole = await customRoleResponse.Content.ReadFromJsonAsync<SystemRoleDto>()
            ?? throw new InvalidOperationException("Failed to create role.");

        var createUserResponse = await adminClient.PostAsJsonAsync("/api/systemuser", new SystemUserCreateDto
        {
            UserName = userName,
            Email = email,
            RealName = $"Project User {suffix}",
            Password = password,
            RoleIds = [builtInUserRole.Id, customRole.Id],
        });
        createUserResponse.EnsureSuccessStatusCode();

        var userClient = (GlobalHooks.App ?? throw new InvalidOperationException("App not started."))
            .CreateHttpClient("AdminService");
        var loginResponse = await userClient.PostAsJsonAsync("/api/systemuser/authorize", new SystemLoginDto
        {
            UserName = userName,
            Password = password,
        });
        loginResponse.EnsureSuccessStatusCode();
        var token = await loginResponse.Content.ReadFromJsonAsync<AccessTokenDto>()
            ?? throw new InvalidOperationException("Failed to acquire token.");

        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        return userClient;
    }
}
