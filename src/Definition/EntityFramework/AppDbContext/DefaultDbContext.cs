


namespace EntityFramework.AppDbContext;

/// <summary>
/// default data access for main business
/// </summary>
/// <param name="options"></param>
public partial class DefaultDbContext(DbContextOptions<DefaultDbContext> options)
    : ContextBase(options)
{
    public DbSet<SystemRole> SystemRoles => Set<SystemRole>();

    public DbSet<SystemUser> SystemUsers => Set<SystemUser>();

    public DbSet<SystemUserRole> SystemUserRoles => Set<SystemUserRole>();

    public DbSet<ProjectItem> ProjectItems => Set<ProjectItem>();

    public DbSet<ProjectIteration> ProjectIterations => Set<ProjectIteration>();

    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();

    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();

    public DbSet<WorkflowStep> WorkflowSteps => Set<WorkflowStep>();

    public DbSet<WorkItem> WorkItems => Set<WorkItem>();

    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

    public DbSet<WorkItemActivity> WorkItemActivities => Set<WorkItemActivity>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ProjectItem>(entity =>
        {
            entity.HasIndex(e => new { e.TenantId, e.Key }).IsUnique();
            entity.HasOne(e => e.DefaultWorkflowDefinition).WithMany().HasForeignKey(e => e.DefaultWorkflowDefinitionId);
            entity.HasMany(e => e.Iterations).WithOne(e => e.ProjectItem).HasForeignKey(e => e.ProjectItemId);
            entity.HasMany(e => e.Members).WithOne(e => e.ProjectItem).HasForeignKey(e => e.ProjectItemId);
            entity.HasMany(e => e.WorkItems).WithOne(e => e.ProjectItem).HasForeignKey(e => e.ProjectItemId);
        });

        builder.Entity<ProjectIteration>(entity =>
        {
            entity.HasIndex(e => new { e.ProjectItemId, e.Code }).IsUnique();
            entity.HasMany(e => e.WorkItems).WithOne(e => e.ProjectIteration).HasForeignKey(e => e.ProjectIterationId);
        });

        builder.Entity<ProjectMember>(entity =>
        {
            entity.HasIndex(e => new { e.ProjectItemId, e.Email }).IsUnique();
        });

        builder.Entity<WorkflowDefinition>(entity =>
        {
            entity.HasIndex(e => new { e.TenantId, e.Name }).IsUnique();
            entity.HasMany(e => e.Steps).WithOne(e => e.WorkflowDefinition).HasForeignKey(e => e.WorkflowDefinitionId);
        });

        builder.Entity<WorkflowStep>(entity =>
        {
            entity.HasIndex(e => new { e.WorkflowDefinitionId, e.Sort }).IsUnique();
        });

        builder.Entity<WorkItem>(entity =>
        {
            entity.HasOne(e => e.WorkflowDefinition).WithMany().HasForeignKey(e => e.WorkflowDefinitionId);
            entity.HasMany(e => e.TimeEntries).WithOne(e => e.WorkItem).HasForeignKey(e => e.WorkItemId);
            entity.HasMany(e => e.Activities).WithOne(e => e.WorkItem).HasForeignKey(e => e.WorkItemId);
        });

        builder.Entity<TimeEntry>(entity =>
        {
            entity.HasIndex(e => new { e.WorkItemId, e.WorkDate });
        });

        builder.Entity<WorkItemActivity>(entity =>
        {
            entity.HasIndex(e => new { e.WorkItemId, e.CreatedTime });
        });

        builder.Entity<SystemRole>(entity =>
        {
            entity.HasMany(e => e.UserRoles).WithOne(e => e.SystemRole).HasForeignKey(e => e.SystemRoleId);
        });

        builder.Entity<SystemUser>(entity =>
        {
            entity.HasMany(e => e.UserRoles).WithOne(e => e.SystemUser).HasForeignKey(e => e.SystemUserId);
        });

        builder.Entity<SystemUserRole>(entity =>
        {
            entity.HasIndex(e => new { e.TenantId, e.SystemUserId, e.SystemRoleId }).IsUnique();
        });
    }
}
