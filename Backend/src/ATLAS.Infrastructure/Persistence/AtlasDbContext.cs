using ATLAS.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ATLAS.Infrastructure.Persistence;

public sealed class AtlasDbContext(
    DbContextOptions<AtlasDbContext> options) : DbContext(options)
{
    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<RoleEntity> Roles => Set<RoleEntity>();
    public DbSet<PermissionEntity> Permissions => Set<PermissionEntity>();
    public DbSet<UserRoleEntity> UserRoles => Set<UserRoleEntity>();
    public DbSet<RolePermissionEntity> RolePermissions => Set<RolePermissionEntity>();
    public DbSet<BranchEntity> Branches => Set<BranchEntity>();
    public DbSet<DepartmentEntity> Departments => Set<DepartmentEntity>();
    public DbSet<EmployeeEntity> Employees => Set<EmployeeEntity>();
    public DbSet<RequestTypeEntity> RequestTypes => Set<RequestTypeEntity>();
    public DbSet<RequestEntity> Requests => Set<RequestEntity>();
    public DbSet<RequestHistoryEntity> RequestHistory => Set<RequestHistoryEntity>();
    public DbSet<WorkTaskEntity> WorkTasks => Set<WorkTaskEntity>();
    public DbSet<NotificationEntity> Notifications => Set<NotificationEntity>();
    public DbSet<AuditLogEntity> AuditLogs => Set<AuditLogEntity>();
    public DbSet<OutboxMessageEntity> OutboxMessages => Set<OutboxMessageEntity>();
    public DbSet<InboxMessageEntity> InboxMessages => Set<InboxMessageEntity>();
    public DbSet<SchemaMigrationEntity> SchemaMigrations => Set<SchemaMigrationEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserRoleEntity>().HasKey(x => new { x.UserId, x.RoleId });
        modelBuilder.Entity<RolePermissionEntity>().HasKey(x => new { x.RoleId, x.PermissionCode });
        modelBuilder.Entity<InboxMessageEntity>().HasKey(x => new { x.ConsumerName, x.MessageId });

        modelBuilder.Entity<UserEntity>().HasIndex(x => x.Username).IsUnique().HasDatabaseName("uq_users_username");
        modelBuilder.Entity<UserEntity>().HasIndex(x => x.Email).IsUnique().HasDatabaseName("uq_users_email");
        modelBuilder.Entity<UserEntity>().HasIndex(x => x.IsActive).HasDatabaseName("ix_users_active");
        modelBuilder.Entity<RoleEntity>().HasIndex(x => x.Code).IsUnique().HasDatabaseName("uq_roles_code");
        modelBuilder.Entity<UserRoleEntity>().HasIndex(x => x.RoleId).HasDatabaseName("ix_user_roles_role_id");
        modelBuilder.Entity<RolePermissionEntity>().HasIndex(x => x.PermissionCode).HasDatabaseName("ix_role_permissions_permission");
        modelBuilder.Entity<BranchEntity>().HasIndex(x => x.Code).IsUnique().HasDatabaseName("uq_branches_code");
        modelBuilder.Entity<BranchEntity>().HasIndex(x => x.IsActive).HasDatabaseName("ix_branches_active");
        modelBuilder.Entity<DepartmentEntity>().HasIndex(x => new { x.BranchId, x.Code }).IsUnique().HasDatabaseName("uq_departments_branch_code");
        modelBuilder.Entity<DepartmentEntity>().HasIndex(x => new { x.BranchId, x.ParentDepartmentId }).HasDatabaseName("ix_departments_parent");
        modelBuilder.Entity<EmployeeEntity>().HasIndex(x => x.UserId).IsUnique().HasDatabaseName("uq_employees_user");
        modelBuilder.Entity<EmployeeEntity>().HasIndex(x => x.EmployeeNumber).IsUnique().HasDatabaseName("uq_employees_number");
        modelBuilder.Entity<EmployeeEntity>().HasIndex(x => new { x.BranchId, x.DepartmentId }).HasDatabaseName("ix_employees_branch_department");
        modelBuilder.Entity<EmployeeEntity>().HasIndex(x => x.EmploymentStatus).HasDatabaseName("ix_employees_status");
        modelBuilder.Entity<RequestTypeEntity>().HasIndex(x => x.Code).IsUnique().HasDatabaseName("uq_request_types_code");
        modelBuilder.Entity<RequestEntity>().HasIndex(x => x.RequestNumber).IsUnique().HasDatabaseName("uq_requests_number");
        modelBuilder.Entity<RequestEntity>().HasIndex(x => new { x.Status, x.CreatedAtUtc }).HasDatabaseName("ix_requests_status_created");
        modelBuilder.Entity<RequestEntity>().HasIndex(x => new { x.AssignedToUserId, x.Status }).HasDatabaseName("ix_requests_assigned_status");
        modelBuilder.Entity<RequestEntity>().HasIndex(x => new { x.DepartmentId, x.Status }).HasDatabaseName("ix_requests_department_status");
        modelBuilder.Entity<RequestEntity>().HasIndex(x => new { x.Status, x.DueAtUtc }).HasDatabaseName("ix_requests_due");
        modelBuilder.Entity<RequestHistoryEntity>().HasIndex(x => new { x.RequestId, x.CreatedAtUtc }).HasDatabaseName("ix_request_history_request_date");
        modelBuilder.Entity<WorkTaskEntity>().HasIndex(x => new { x.AssignedToUserId, x.Status }).HasDatabaseName("ix_work_tasks_assigned_status");
        modelBuilder.Entity<WorkTaskEntity>().HasIndex(x => x.RequestId).HasDatabaseName("ix_work_tasks_request");
        modelBuilder.Entity<WorkTaskEntity>().HasIndex(x => new { x.Status, x.DueAtUtc }).HasDatabaseName("ix_work_tasks_due");
        modelBuilder.Entity<NotificationEntity>().HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAtUtc }).HasDatabaseName("ix_notifications_user_read_date");
        modelBuilder.Entity<AuditLogEntity>().HasIndex(x => x.CreatedAtUtc).HasDatabaseName("ix_audit_logs_date");
        modelBuilder.Entity<AuditLogEntity>().HasIndex(x => new { x.EntityName, x.EntityId, x.CreatedAtUtc }).HasDatabaseName("ix_audit_logs_entity");
        modelBuilder.Entity<AuditLogEntity>().HasIndex(x => new { x.UserId, x.CreatedAtUtc }).HasDatabaseName("ix_audit_logs_user_date");
        modelBuilder.Entity<OutboxMessageEntity>().HasIndex(x => new { x.ProcessedAtUtc, x.DeadLetteredAtUtc, x.NextAttemptAtUtc, x.LockedUntilUtc, x.CreatedAtUtc }).HasDatabaseName("ix_outbox_queue_ready");
        modelBuilder.Entity<InboxMessageEntity>().HasIndex(x => x.ProcessedAtUtc).HasDatabaseName("ix_inbox_processed_at");

        modelBuilder.Entity<DepartmentEntity>()
            .HasAlternateKey(x => new { x.BranchId, x.Id })
            .HasName("uq_departments_branch_id");

        modelBuilder.Entity<UserRoleEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<UserRoleEntity>().HasOne<RoleEntity>().WithMany()
            .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RolePermissionEntity>().HasOne<RoleEntity>().WithMany()
            .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RolePermissionEntity>().HasOne<PermissionEntity>().WithMany()
            .HasForeignKey(x => x.PermissionCode).HasPrincipalKey(x => x.Code)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DepartmentEntity>().HasOne<BranchEntity>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DepartmentEntity>().HasOne<DepartmentEntity>().WithMany()
            .HasForeignKey(x => new { x.BranchId, x.ParentDepartmentId })
            .HasPrincipalKey(x => new { x.BranchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<EmployeeEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<EmployeeEntity>().HasOne<BranchEntity>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<EmployeeEntity>().HasOne<DepartmentEntity>().WithMany()
            .HasForeignKey(x => new { x.BranchId, x.DepartmentId })
            .HasPrincipalKey(x => new { x.BranchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RequestEntity>().HasOne<RequestTypeEntity>().WithMany()
            .HasForeignKey(x => x.RequestTypeId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RequestEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RequestEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.AssignedToUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RequestEntity>().HasOne<DepartmentEntity>().WithMany()
            .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RequestHistoryEntity>().HasOne<RequestEntity>().WithMany()
            .HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RequestHistoryEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<WorkTaskEntity>().HasOne<RequestEntity>().WithMany()
            .HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<WorkTaskEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<WorkTaskEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.AssignedToUserId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<NotificationEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AuditLogEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);

    }
}
