using ATLAS.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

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

    // These two tables are maintained by EF Core or by the legacy-schema adoption
    // path. They are mapped for querying/insertion but excluded from application migrations.
    public DbSet<SchemaMigrationEntity> SchemaMigrations => Set<SchemaMigrationEntity>();
    public DbSet<MigrationHistoryEntity> MigrationHistory => Set<MigrationHistoryEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        ConfigureModel(modelBuilder);
    }

    internal static void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserRoleEntity>().HasKey(x => new { x.UserId, x.RoleId });
        modelBuilder.Entity<RolePermissionEntity>().HasKey(x => new { x.RoleId, x.PermissionCode });
        modelBuilder.Entity<InboxMessageEntity>().HasKey(x => new { x.ConsumerName, x.MessageId });

        modelBuilder.Entity<SchemaMigrationEntity>()
            .HasKey(x => x.Version);
        modelBuilder.Entity<SchemaMigrationEntity>()
            .ToTable("schema_migrations", table => table.ExcludeFromMigrations());

        modelBuilder.Entity<MigrationHistoryEntity>(entity =>
        {
            entity.ToTable("__EFMigrationsHistory", table => table.ExcludeFromMigrations());
            entity.HasKey(x => x.MigrationId);
            entity.Property(x => x.MigrationId).HasColumnName("MigrationId").HasMaxLength(150);
            entity.Property(x => x.ProductVersion).HasColumnName("ProductVersion").HasMaxLength(32);
        });

        modelBuilder.Entity<UserEntity>().HasIndex(x => x.Username).IsUnique().HasDatabaseName("uq_users_username");
        modelBuilder.Entity<UserEntity>().HasIndex(x => x.Email).IsUnique().HasDatabaseName("uq_users_email");
        modelBuilder.Entity<UserEntity>().HasIndex(x => x.IsActive).HasDatabaseName("ix_users_active");
        modelBuilder.Entity<UserEntity>().Property(x => x.IsActive).HasDefaultValue(true);
        modelBuilder.Entity<UserEntity>().Property(x => x.FailedLoginCount).HasDefaultValue(0u);

        modelBuilder.Entity<RoleEntity>().HasIndex(x => x.Code).IsUnique().HasDatabaseName("uq_roles_code");
        modelBuilder.Entity<RoleEntity>().Property(x => x.IsActive).HasDefaultValue(true);
        modelBuilder.Entity<PermissionEntity>().HasKey(x => x.Code);

        modelBuilder.Entity<UserRoleEntity>().HasIndex(x => x.RoleId).HasDatabaseName("ix_user_roles_role_id");
        modelBuilder.Entity<RolePermissionEntity>().HasIndex(x => x.PermissionCode).HasDatabaseName("ix_role_permissions_permission");

        modelBuilder.Entity<BranchEntity>().HasIndex(x => x.Code).IsUnique().HasDatabaseName("uq_branches_code");
        modelBuilder.Entity<BranchEntity>().HasIndex(x => x.IsActive).HasDatabaseName("ix_branches_active");
        modelBuilder.Entity<BranchEntity>().Property(x => x.IsActive).HasDefaultValue(true);

        modelBuilder.Entity<DepartmentEntity>().HasIndex(x => new { x.BranchId, x.Code }).IsUnique().HasDatabaseName("uq_departments_branch_code");
        modelBuilder.Entity<DepartmentEntity>().HasIndex(x => new { x.BranchId, x.ParentDepartmentId }).HasDatabaseName("ix_departments_parent");
        modelBuilder.Entity<DepartmentEntity>().Property(x => x.IsActive).HasDefaultValue(true);
        modelBuilder.Entity<DepartmentEntity>()
            .HasAlternateKey(x => new { x.BranchId, x.Id })
            .HasName("uq_departments_branch_id");

        modelBuilder.Entity<EmployeeEntity>().HasIndex(x => x.UserId).IsUnique().HasDatabaseName("uq_employees_user");
        modelBuilder.Entity<EmployeeEntity>().HasIndex(x => x.EmployeeNumber).IsUnique().HasDatabaseName("uq_employees_number");
        modelBuilder.Entity<EmployeeEntity>().HasIndex(x => new { x.BranchId, x.DepartmentId }).HasDatabaseName("ix_employees_branch_department");
        modelBuilder.Entity<EmployeeEntity>().HasIndex(x => x.EmploymentStatus).HasDatabaseName("ix_employees_status");
        modelBuilder.Entity<EmployeeEntity>().Property(x => x.EmploymentStatus).HasDefaultValue("active");

        modelBuilder.Entity<RequestTypeEntity>().HasIndex(x => x.Code).IsUnique().HasDatabaseName("uq_request_types_code");
        modelBuilder.Entity<RequestTypeEntity>().Property(x => x.DefaultPriority).HasDefaultValue((byte)3);
        modelBuilder.Entity<RequestTypeEntity>().Property(x => x.IsActive).HasDefaultValue(true);

        modelBuilder.Entity<RequestEntity>().HasIndex(x => x.RequestNumber).IsUnique().HasDatabaseName("uq_requests_number");
        modelBuilder.Entity<RequestEntity>().HasIndex(x => new { x.Status, x.CreatedAtUtc }).HasDatabaseName("ix_requests_status_created");
        modelBuilder.Entity<RequestEntity>().HasIndex(x => new { x.AssignedToUserId, x.Status }).HasDatabaseName("ix_requests_assigned_status");
        modelBuilder.Entity<RequestEntity>().HasIndex(x => new { x.DepartmentId, x.Status }).HasDatabaseName("ix_requests_department_status");
        modelBuilder.Entity<RequestEntity>().HasIndex(x => new { x.Status, x.DueAtUtc }).HasDatabaseName("ix_requests_due");
        modelBuilder.Entity<RequestEntity>().Property(x => x.Status).HasDefaultValue("new");
        modelBuilder.Entity<RequestEntity>().Property(x => x.Priority).HasDefaultValue((byte)3);

        modelBuilder.Entity<RequestHistoryEntity>().HasIndex(x => new { x.RequestId, x.CreatedAtUtc }).HasDatabaseName("ix_request_history_request_date");

        modelBuilder.Entity<WorkTaskEntity>().HasIndex(x => new { x.AssignedToUserId, x.Status }).HasDatabaseName("ix_work_tasks_assigned_status");
        modelBuilder.Entity<WorkTaskEntity>().HasIndex(x => x.RequestId).HasDatabaseName("ix_work_tasks_request");
        modelBuilder.Entity<WorkTaskEntity>().HasIndex(x => new { x.Status, x.DueAtUtc }).HasDatabaseName("ix_work_tasks_due");
        modelBuilder.Entity<WorkTaskEntity>().Property(x => x.Status).HasDefaultValue("new");
        modelBuilder.Entity<WorkTaskEntity>().Property(x => x.Priority).HasDefaultValue((byte)3);

        modelBuilder.Entity<NotificationEntity>().HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAtUtc }).HasDatabaseName("ix_notifications_user_read_date");
        modelBuilder.Entity<NotificationEntity>().Property(x => x.NotificationType).HasDefaultValue("general");

        modelBuilder.Entity<AuditLogEntity>().HasIndex(x => x.CreatedAtUtc).HasDatabaseName("ix_audit_logs_date");
        modelBuilder.Entity<AuditLogEntity>().HasIndex(x => new { x.EntityName, x.EntityId, x.CreatedAtUtc }).HasDatabaseName("ix_audit_logs_entity");
        modelBuilder.Entity<AuditLogEntity>().HasIndex(x => new { x.UserId, x.CreatedAtUtc }).HasDatabaseName("ix_audit_logs_user_date");

        modelBuilder.Entity<OutboxMessageEntity>()
            .Property(x => x.EventId)
            .HasMaxLength(36)
            .IsFixedLength();
        modelBuilder.Entity<OutboxMessageEntity>().HasIndex(x => new
            {
                x.ProcessedAtUtc,
                x.DeadLetteredAtUtc,
                x.NextAttemptAtUtc,
                x.LockedUntilUtc,
                x.CreatedAtUtc
            })
            .HasDatabaseName("ix_outbox_queue_ready");

        modelBuilder.Entity<InboxMessageEntity>()
            .Property(x => x.MessageId)
            .HasMaxLength(36)
            .IsFixedLength();
        modelBuilder.Entity<InboxMessageEntity>().HasIndex(x => x.ProcessedAtUtc)
            .HasDatabaseName("ix_inbox_processed_at");

        ConfigureRelationships(modelBuilder);
        ConfigureSeedData(modelBuilder);

        var unsupportedCollectionProperties = modelBuilder.Model.GetEntityTypes()
            .SelectMany(entity => entity.GetProperties())
            .Where(property =>
                property.IsPrimitiveCollection ||
                (property.ClrType != typeof(string) &&
                 property.ClrType != typeof(byte[]) &&
                 typeof(System.Collections.IEnumerable).IsAssignableFrom(property.ClrType)))
            .Select(property =>
                $"{property.DeclaringType.DisplayName()}.{property.Name} ({property.ClrType.FullName})")
            .ToArray();

        if (unsupportedCollectionProperties.Length > 0)
        {
            throw new InvalidOperationException(
                "ATLAS EF Core entity properties cannot be collection-valued: " +
                string.Join("; ", unsupportedCollectionProperties));
        }

        foreach (var property in modelBuilder.Model.GetEntityTypes()
                     .SelectMany(entity => entity.GetProperties()))
        {
            var propertyType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
            if (propertyType == typeof(DateTime))
                property.SetPrecision(6);
        }

        // Resolve every scalar mapping while entity/property names are still available.
        // Some provider failures otherwise surface later in relational model creation
        // without identifying which entity property caused the failure.
        foreach (var property in modelBuilder.Model.GetEntityTypes()
                     .SelectMany(entity => entity.GetProperties()))
        {
            try
            {
                _ = property.GetTypeMapping();
            }
            catch (Exception exception)
            {
                var storeType = property.FindAnnotation("Relational:ColumnType")?.Value?.ToString()
                    ?? "<provider default>";
                var maxLength = property.GetMaxLength()?.ToString() ?? "<none>";
                throw new InvalidOperationException(
                    $"EF Core provider could not map {property.DeclaringType.DisplayName()}.{property.Name}; " +
                    $"CLR type={property.ClrType.FullName}; store type={storeType}; max length={maxLength}.",
                    exception);
            }
        }
    }

    private static void ConfigureRelationships(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserRoleEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_user_roles_user");
        modelBuilder.Entity<UserRoleEntity>().HasOne<RoleEntity>().WithMany()
            .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_user_roles_role");

        modelBuilder.Entity<RolePermissionEntity>().HasOne<RoleEntity>().WithMany()
            .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_role_permissions_role");
        modelBuilder.Entity<RolePermissionEntity>().HasOne<PermissionEntity>().WithMany()
            .HasForeignKey(x => x.PermissionCode).HasPrincipalKey(x => x.Code)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_role_permissions_permission");

        modelBuilder.Entity<DepartmentEntity>().HasOne<BranchEntity>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_departments_branch");
        modelBuilder.Entity<DepartmentEntity>().HasOne<DepartmentEntity>().WithMany()
            .HasForeignKey(x => new { x.BranchId, x.ParentDepartmentId })
            .HasPrincipalKey(x => new { x.BranchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_departments_parent");

        modelBuilder.Entity<EmployeeEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_employees_user");
        modelBuilder.Entity<EmployeeEntity>().HasOne<BranchEntity>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_employees_branch");
        modelBuilder.Entity<EmployeeEntity>().HasOne<DepartmentEntity>().WithMany()
            .HasForeignKey(x => new { x.BranchId, x.DepartmentId })
            .HasPrincipalKey(x => new { x.BranchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_employees_department");

        modelBuilder.Entity<RequestEntity>().HasOne<RequestTypeEntity>().WithMany()
            .HasForeignKey(x => x.RequestTypeId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_requests_type");
        modelBuilder.Entity<RequestEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_requests_creator");
        modelBuilder.Entity<RequestEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.AssignedToUserId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_requests_assignee");
        modelBuilder.Entity<RequestEntity>().HasOne<DepartmentEntity>().WithMany()
            .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_requests_department");

        modelBuilder.Entity<RequestHistoryEntity>().HasOne<RequestEntity>().WithMany()
            .HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_request_history_request");
        modelBuilder.Entity<RequestHistoryEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_request_history_user");

        modelBuilder.Entity<WorkTaskEntity>().HasOne<RequestEntity>().WithMany()
            .HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_work_tasks_request");
        modelBuilder.Entity<WorkTaskEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_work_tasks_creator");
        modelBuilder.Entity<WorkTaskEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.AssignedToUserId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_work_tasks_assignee");

        modelBuilder.Entity<NotificationEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_notifications_user");
        modelBuilder.Entity<AuditLogEntity>().HasOne<UserEntity>().WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_audit_logs_user");
    }

    private static void ConfigureSeedData(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RoleEntity>().HasData(
            new RoleEntity { Id = 1, Code = "administrator", Name = "Administrator", Description = "Full system administration access.", IsActive = true },
            new RoleEntity { Id = 2, Code = "manager", Name = "Manager", Description = "Manages day-to-day branch or department operations.", IsActive = true },
            new RoleEntity { Id = 3, Code = "employee", Name = "Employee", Description = "Standard employee access.", IsActive = true });

        var permissions = new[]
        {
            new PermissionEntity { Code = "users.view", Name = "View users", Description = "View user accounts." },
            new PermissionEntity { Code = "users.manage", Name = "Manage users", Description = "Create, update and deactivate user accounts." },
            new PermissionEntity { Code = "roles.manage", Name = "Manage access", Description = "Manage roles and permission assignments." },
            new PermissionEntity { Code = "organization.manage", Name = "Manage organization structure", Description = "Manage branches and departments." },
            new PermissionEntity { Code = "employees.view", Name = "View employees", Description = "View employee records." },
            new PermissionEntity { Code = "employees.manage", Name = "Manage employees", Description = "Create and update employee records." },
            new PermissionEntity { Code = "requests.view", Name = "View requests", Description = "View operational requests." },
            new PermissionEntity { Code = "requests.create", Name = "Create requests", Description = "Create operational requests." },
            new PermissionEntity { Code = "requests.assign", Name = "Assign requests", Description = "Assign requests to users." },
            new PermissionEntity { Code = "requests.manage", Name = "Manage requests", Description = "Update request status and details." },
            new PermissionEntity { Code = "tasks.view", Name = "View tasks", Description = "View tasks assigned to users." },
            new PermissionEntity { Code = "tasks.manage", Name = "Manage tasks", Description = "Create, assign and update tasks." },
            new PermissionEntity { Code = "notifications.view", Name = "View notifications", Description = "View personal notifications." },
            new PermissionEntity { Code = "audit.view", Name = "View audit history", Description = "View system change history." }
        };
        modelBuilder.Entity<PermissionEntity>().HasData(permissions);

        var adminPermissions = permissions.Select(x => x.Code);
        var managerPermissions = new[]
        {
            "employees.view", "requests.view", "requests.create", "requests.assign",
            "requests.manage", "tasks.view", "tasks.manage", "notifications.view"
        };
        var employeePermissions = new[]
        {
            "employees.view", "requests.view", "requests.create",
            "tasks.view", "notifications.view"
        };

        var rolePermissions = adminPermissions
            .Select(code => new RolePermissionEntity { RoleId = 1, PermissionCode = code })
            .Concat(managerPermissions.Select(code => new RolePermissionEntity { RoleId = 2, PermissionCode = code }))
            .Concat(employeePermissions.Select(code => new RolePermissionEntity { RoleId = 3, PermissionCode = code }))
            .ToArray();

        modelBuilder.Entity<RolePermissionEntity>().HasData(rolePermissions);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyUtcTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyUtcTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyUtcTimestamps()
    {
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries())
        {
            var createdProperty = entry.Metadata.FindProperty("CreatedAtUtc");
            var updatedProperty = entry.Metadata.FindProperty("UpdatedAtUtc");
            var assignedProperty = entry.Metadata.FindProperty("AssignedAtUtc");
            var processedProperty = entry.Metadata.FindProperty("ProcessedAtUtc");

            if (entry.State == EntityState.Added)
            {
                if (createdProperty is not null)
                {
                    var created = entry.Property("CreatedAtUtc");
                    if (created.CurrentValue is DateTime value && value == default)
                        created.CurrentValue = now;
                }

                if (updatedProperty is not null)
                {
                    var updated = entry.Property("UpdatedAtUtc");
                    if (updated.CurrentValue is DateTime value && value == default)
                        updated.CurrentValue = now;
                }

                if (assignedProperty is not null)
                {
                    var assigned = entry.Property("AssignedAtUtc");
                    if (assigned.CurrentValue is DateTime value && value == default)
                        assigned.CurrentValue = now;
                }

                if (processedProperty is not null)
                {
                    var processed = entry.Property("ProcessedAtUtc");
                    if (processed.CurrentValue is DateTime value && value == default)
                        processed.CurrentValue = now;
                }
            }
            else if (entry.State == EntityState.Modified && updatedProperty is not null)
            {
                entry.Property("UpdatedAtUtc").CurrentValue = now;
            }
        }
    }
}
