using Entity.ProjectManagementMod;
using EntityFramework.AppDbContext;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ApiTest.ProjectManagement;

public class ProjectManagementModelTests
{
    [Test]
    public async Task ProjectAggregate_ShouldPersistIterationsTasksAndTimeEntries()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<DefaultDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new DefaultDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var tenantId = Guid.CreateVersion7();
        var project = new ProjectItem
        {
            TenantId = tenantId,
            Name = "Delivery Platform",
            Key = "DP",
            Budget = 100_000,
            PlannedStartDate = new DateOnly(2026, 5, 1),
            PlannedEndDate = new DateOnly(2026, 6, 30),
            EstimatedDays = 60,
            OwnerEmail = "owner@example.com",
            Status = ProjectStatus.Active,
        };
        var iteration = new ProjectIteration
        {
            TenantId = tenantId,
            ProjectItem = project,
            Name = "MVP",
            Code = "MVP",
            StartDate = new DateOnly(2026, 5, 1),
            EndDate = new DateOnly(2026, 5, 15),
        };
        var task = new WorkItem
        {
            TenantId = tenantId,
            ProjectItem = project,
            ProjectIteration = iteration,
            Title = "Create project dashboard",
            Status = WorkItemStatus.Done,
            Priority = WorkItemPriority.High,
            EstimateHours = 16,
            ActualHours = 10,
        };
        var timeEntry = new TimeEntry
        {
            TenantId = tenantId,
            WorkItem = task,
            UserEmail = "dev@example.com",
            WorkDate = new DateOnly(2026, 5, 2),
            Hours = 10,
        };

        dbContext.SetTenantId(tenantId);
        dbContext.AddRange(project, iteration, task, timeEntry);
        await dbContext.SaveChangesAsync();

        var persisted = await dbContext.ProjectItems
            .Include(p => p.Iterations)
            .Include(p => p.WorkItems)
            .ThenInclude(w => w.TimeEntries)
            .FirstAsync(p => p.Key == "DP");

        await Assert.That(persisted.Iterations.Count).IsEqualTo(1);
        await Assert.That(persisted.WorkItems.Count).IsEqualTo(1);
        await Assert.That(persisted.WorkItems[0].TimeEntries.Count).IsEqualTo(1);
        await Assert.That(persisted.WorkItems[0].ActualHours).IsEqualTo(10);
    }
}
