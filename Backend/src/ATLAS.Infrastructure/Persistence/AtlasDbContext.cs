using ATLAS.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ATLAS.Infrastructure.Persistence;

public sealed class AtlasDbContext(
    DbContextOptions<AtlasDbContext> options) : DbContext(options)
{
    public DbSet<InformationSchemaTable> InformationSchemaTables => Set<InformationSchemaTable>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<RequestType> RequestTypes => Set<RequestType>();
    public DbSet<RequestHistory> RequestHistory => Set<RequestHistory>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Request> Requests => Set<Request>();
    public DbSet<WorkTask> WorkTasks => Set<WorkTask>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<SchemaMigration> SchemaMigrations => Set<SchemaMigration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<InformationSchemaTable>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("TABLES", "information_schema");
            entity.Property(item => item.TableSchema).HasColumnName("TABLE_SCHEMA");
            entity.Property(item => item.TableName).HasColumnName("TABLE_NAME");
            entity.Property(item => item.TableType).HasColumnName("TABLE_TYPE");
            entity.Property(item => item.Engine).HasColumnName("ENGINE");
            entity.Property(item => item.TableCollation).HasColumnName("TABLE_COLLATION");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("roles");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.ToTable("permissions");
            entity.HasKey(item => item.Code);
            entity.Property(item => item.Code).HasColumnName("code").HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("user_roles");
            entity.HasKey(item => new { item.UserId, item.RoleId });
            entity.Property(item => item.UserId).HasColumnName("user_id");
            entity.Property(item => item.RoleId).HasColumnName("role_id");
        });

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("role_permissions");
            entity.HasKey(item => new { item.RoleId, item.PermissionCode });
            entity.Property(item => item.RoleId).HasColumnName("role_id");
            entity.Property(item => item.PermissionCode).HasColumnName("permission_code").HasMaxLength(100);
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("employees");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<RequestType>(entity =>
        {
            entity.ToTable("request_types");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<RequestHistory>(entity =>
        {
            entity.ToTable("request_history");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.Username).HasColumnName("username").HasMaxLength(100).IsRequired();
            entity.Property(item => item.PasswordHash).HasColumnName("password_hash").HasMaxLength(512).IsRequired();
            entity.Property(item => item.DisplayName).HasColumnName("display_name").HasMaxLength(160).IsRequired();
            entity.Property(item => item.Email).HasColumnName("email").HasMaxLength(254);
            entity.Property(item => item.IsActive).HasColumnName("is_active").HasColumnType("tinyint(1)").IsRequired();
            entity.Property(item => item.CreatedAtUtc).HasColumnName("created_at_utc").HasColumnType("datetime(6)").IsRequired();
        });

        modelBuilder.Entity<Branch>(entity =>
        {
            entity.ToTable("branches");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.Code).HasColumnName("code").HasMaxLength(40).IsRequired();
            entity.Property(item => item.Name).HasColumnName("name").HasMaxLength(160).IsRequired();
            entity.Property(item => item.Address).HasColumnName("address").HasMaxLength(500);
            entity.Property(item => item.IsActive).HasColumnName("is_active").HasColumnType("tinyint(1)").IsRequired();
        });

        modelBuilder.Entity<Department>(entity =>
        {
            entity.ToTable("departments");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.BranchId).HasColumnName("branch_id").IsRequired();
            entity.Property(item => item.IsActive).HasColumnName("is_active").HasColumnType("tinyint(1)").IsRequired();
        });

        modelBuilder.Entity<Request>(entity =>
        {
            entity.ToTable("requests");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
        });

        modelBuilder.Entity<WorkTask>(entity =>
        {
            entity.ToTable("work_tasks");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.UserId).HasColumnName("user_id");
            entity.Property(item => item.Action).HasColumnName("action").HasMaxLength(80).IsRequired();
            entity.Property(item => item.EntityName).HasColumnName("entity_name").HasMaxLength(100).IsRequired();
            entity.Property(item => item.EntityId).HasColumnName("entity_id").HasMaxLength(80);
            entity.Property(item => item.Description).HasColumnName("description").HasMaxLength(1000);
            entity.Property(item => item.CreatedAtUtc).HasColumnName("created_at_utc").HasColumnType("datetime(6)").IsRequired();
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("outbox_messages");
            entity.HasKey(item => item.EventId);
            entity.Property(item => item.EventId).HasColumnName("event_id").HasColumnType("char(36)").HasMaxLength(36).IsRequired();
            entity.Property(item => item.EventType).HasColumnName("event_type").HasMaxLength(160).IsRequired();
            entity.Property(item => item.Payload).HasColumnName("payload").HasColumnType("longtext").IsRequired();
            entity.Property(item => item.OccurredAtUtc).HasColumnName("occurred_at_utc").HasColumnType("datetime(6)").IsRequired();
            entity.Property(item => item.CreatedAtUtc).HasColumnName("created_at_utc").HasColumnType("datetime(6)").IsRequired();
            entity.Property(item => item.NextAttemptAtUtc).HasColumnName("next_attempt_at_utc").HasColumnType("datetime(6)").IsRequired();
            entity.Property(item => item.LockedUntilUtc).HasColumnName("locked_until_utc").HasColumnType("datetime(6)");
            entity.Property(item => item.PublishedAtUtc).HasColumnName("published_at_utc").HasColumnType("datetime(6)");
            entity.Property(item => item.ProcessedAtUtc).HasColumnName("processed_at_utc").HasColumnType("datetime(6)");
            entity.Property(item => item.DeadLetteredAtUtc).HasColumnName("dead_lettered_at_utc").HasColumnType("datetime(6)");
            entity.Property(item => item.AttemptCount).HasColumnName("attempt_count").HasColumnType("int unsigned").IsRequired();
            entity.Property(item => item.LastError).HasColumnName("last_error").HasMaxLength(2000);
        });

        modelBuilder.Entity<InboxMessage>(entity =>
        {
            entity.ToTable("inbox_messages");
            entity.HasKey(item => new { item.ConsumerName, item.MessageId });
            entity.Property(item => item.ConsumerName).HasColumnName("consumer_name").HasMaxLength(120).IsRequired();
            entity.Property(item => item.MessageId).HasColumnName("message_id").HasColumnType("char(36)").HasMaxLength(36).IsRequired();
            entity.Property(item => item.ProcessedAtUtc).HasColumnName("processed_at_utc").HasColumnType("datetime(6)").IsRequired();
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("notifications");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(item => item.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            entity.Property(item => item.Message).HasColumnName("message").HasMaxLength(1000);
            entity.Property(item => item.NotificationType).HasColumnName("notification_type").HasMaxLength(40).IsRequired();
            entity.Property(item => item.IsRead).HasColumnName("is_read").HasColumnType("tinyint(1)").IsRequired();
            entity.Property(item => item.CreatedAtUtc).HasColumnName("created_at_utc").HasColumnType("datetime(6)").IsRequired();
        });

        modelBuilder.Entity<SchemaMigration>(entity =>
        {
            entity.ToTable("schema_migrations");
            entity.HasKey(item => item.Version);
            entity.Property(item => item.Version).HasColumnName("version").HasMaxLength(20).IsRequired();
            entity.Property(item => item.Description).HasColumnName("description").HasMaxLength(200).IsRequired();
            entity.Property(item => item.AppliedAtUtc).HasColumnName("applied_at_utc").HasColumnType("datetime(6)").IsRequired();
        });
    }
}
