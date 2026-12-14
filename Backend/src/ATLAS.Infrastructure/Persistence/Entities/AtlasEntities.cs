using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ATLAS.Infrastructure.Persistence.Entities;

[Table("users")]
public sealed class UserEntity
{
    [Key, Column("id"), DatabaseGenerated(DatabaseGeneratedOption.Identity)] public long Id { get; set; }
    [Column("username"), MaxLength(100)] public string Username { get; set; } = "";
    [Column("password_hash"), MaxLength(512)] public string PasswordHash { get; set; } = "";
    [Column("display_name"), MaxLength(160)] public string DisplayName { get; set; } = "";
    [Column("email"), MaxLength(254)] public string? Email { get; set; }
    [Column("is_active")] public bool IsActive { get; set; } = true;
    [Column("failed_login_count")] public uint FailedLoginCount { get; set; }
    [Column("locked_until_utc")] public DateTime? LockedUntilUtc { get; set; }
    [Column("last_login_at_utc")] public DateTime? LastLoginAtUtc { get; set; }
    [Column("created_at_utc")] public DateTime CreatedAtUtc { get; set; }
    [Column("updated_at_utc")] public DateTime UpdatedAtUtc { get; set; }
}

[Table("roles")]
public sealed class RoleEntity
{
    [Key, Column("id"), DatabaseGenerated(DatabaseGeneratedOption.Identity)] public long Id { get; set; }
    [Column("code"), MaxLength(50)] public string Code { get; set; } = "";
    [Column("name"), MaxLength(100)] public string Name { get; set; } = "";
    [Column("description"), MaxLength(300)] public string? Description { get; set; }
    [Column("is_active")] public bool IsActive { get; set; } = true;
}

[Table("permissions")]
public sealed class PermissionEntity
{
    [Key, Column("code"), MaxLength(100)] public string Code { get; set; } = "";
    [Column("name"), MaxLength(120)] public string Name { get; set; } = "";
    [Column("description"), MaxLength(300)] public string? Description { get; set; }
}

[Table("user_roles")]
public sealed class UserRoleEntity
{
    [Column("user_id")] public long UserId { get; set; }
    [Column("role_id")] public long RoleId { get; set; }
    [Column("assigned_at_utc")] public DateTime AssignedAtUtc { get; set; }
}

[Table("role_permissions")]
public sealed class RolePermissionEntity
{
    [Column("role_id")] public long RoleId { get; set; }
    [Column("permission_code"), MaxLength(100)] public string PermissionCode { get; set; } = "";
}

[Table("branches")]
public sealed class BranchEntity
{
    [Key, Column("id"), DatabaseGenerated(DatabaseGeneratedOption.Identity)] public long Id { get; set; }
    [Column("code"), MaxLength(40)] public string Code { get; set; } = "";
    [Column("name"), MaxLength(160)] public string Name { get; set; } = "";
    [Column("address"), MaxLength(500)] public string? Address { get; set; }
    [Column("phone_number"), MaxLength(32)] public string? PhoneNumber { get; set; }
    [Column("is_active")] public bool IsActive { get; set; } = true;
    [Column("created_at_utc")] public DateTime CreatedAtUtc { get; set; }
    [Column("updated_at_utc")] public DateTime UpdatedAtUtc { get; set; }
}

[Table("departments")]
public sealed class DepartmentEntity
{
    [Key, Column("id"), DatabaseGenerated(DatabaseGeneratedOption.Identity)] public long Id { get; set; }
    [Column("branch_id")] public long BranchId { get; set; }
    [Column("parent_department_id")] public long? ParentDepartmentId { get; set; }
    [Column("code"), MaxLength(40)] public string Code { get; set; } = "";
    [Column("name"), MaxLength(160)] public string Name { get; set; } = "";
    [Column("description"), MaxLength(500)] public string? Description { get; set; }
    [Column("is_active")] public bool IsActive { get; set; } = true;
    [Column("created_at_utc")] public DateTime CreatedAtUtc { get; set; }
    [Column("updated_at_utc")] public DateTime UpdatedAtUtc { get; set; }
}

[Table("employees")]
public sealed class EmployeeEntity
{
    [Key, Column("id"), DatabaseGenerated(DatabaseGeneratedOption.Identity)] public long Id { get; set; }
    [Column("user_id")] public long? UserId { get; set; }
    [Column("branch_id")] public long BranchId { get; set; }
    [Column("department_id")] public long? DepartmentId { get; set; }
    [Column("employee_number"), MaxLength(50)] public string EmployeeNumber { get; set; } = "";
    [Column("first_name"), MaxLength(100)] public string FirstName { get; set; } = "";
    [Column("last_name"), MaxLength(100)] public string LastName { get; set; } = "";
    [Column("job_title"), MaxLength(120)] public string? JobTitle { get; set; }
    [Column("work_email"), MaxLength(254)] public string? WorkEmail { get; set; }
    [Column("work_phone"), MaxLength(32)] public string? WorkPhone { get; set; }
    [Column("employment_status"), MaxLength(24)] public string EmploymentStatus { get; set; } = "active";
    [Column("hired_at_utc")] public DateTime? HiredAtUtc { get; set; }
    [Column("created_at_utc")] public DateTime CreatedAtUtc { get; set; }
    [Column("updated_at_utc")] public DateTime UpdatedAtUtc { get; set; }
}

[Table("request_types")]
public sealed class RequestTypeEntity
{
    [Key, Column("id"), DatabaseGenerated(DatabaseGeneratedOption.Identity)] public long Id { get; set; }
    [Column("code"), MaxLength(40)] public string Code { get; set; } = "";
    [Column("name"), MaxLength(120)] public string Name { get; set; } = "";
    [Column("description"), MaxLength(500)] public string? Description { get; set; }
    [Column("default_priority")] public byte DefaultPriority { get; set; } = 3;
    [Column("is_active")] public bool IsActive { get; set; } = true;
}

[Table("requests")]
public sealed class RequestEntity
{
    [Key, Column("id"), DatabaseGenerated(DatabaseGeneratedOption.Identity)] public long Id { get; set; }
    [Column("request_number"), MaxLength(40)] public string RequestNumber { get; set; } = "";
    [Column("request_type_id")] public long RequestTypeId { get; set; }
    [Column("created_by_user_id")] public long CreatedByUserId { get; set; }
    [Column("assigned_to_user_id")] public long? AssignedToUserId { get; set; }
    [Column("department_id")] public long? DepartmentId { get; set; }
    [Column("title"), MaxLength(240)] public string Title { get; set; } = "";
    [Column("description"), Column(TypeName = "text")] public string? Description { get; set; }
    [Column("status"), MaxLength(24)] public string Status { get; set; } = "new";
    [Column("priority")] public byte Priority { get; set; } = 3;
    [Column("due_at_utc")] public DateTime? DueAtUtc { get; set; }
    [Column("closed_at_utc")] public DateTime? ClosedAtUtc { get; set; }
    [Column("created_at_utc")] public DateTime CreatedAtUtc { get; set; }
    [Column("updated_at_utc")] public DateTime UpdatedAtUtc { get; set; }
}

[Table("request_history")]
public sealed class RequestHistoryEntity
{
    [Key, Column("id"), DatabaseGenerated(DatabaseGeneratedOption.Identity)] public long Id { get; set; }
    [Column("request_id")] public long RequestId { get; set; }
    [Column("changed_by_user_id")] public long? ChangedByUserId { get; set; }
    [Column("action"), MaxLength(40)] public string Action { get; set; } = "";
    [Column("old_value"), MaxLength(500)] public string? OldValue { get; set; }
    [Column("new_value"), MaxLength(500)] public string? NewValue { get; set; }
    [Column("note"), MaxLength(1000)] public string? Note { get; set; }
    [Column("created_at_utc")] public DateTime CreatedAtUtc { get; set; }
}

[Table("work_tasks")]
public sealed class WorkTaskEntity
{
    [Key, Column("id"), DatabaseGenerated(DatabaseGeneratedOption.Identity)] public long Id { get; set; }
    [Column("request_id")] public long? RequestId { get; set; }
    [Column("title"), MaxLength(240)] public string Title { get; set; } = "";
    [Column("description"), Column(TypeName = "text")] public string? Description { get; set; }
    [Column("created_by_user_id")] public long CreatedByUserId { get; set; }
    [Column("assigned_to_user_id")] public long? AssignedToUserId { get; set; }
    [Column("status"), MaxLength(24)] public string Status { get; set; } = "new";
    [Column("priority")] public byte Priority { get; set; } = 3;
    [Column("due_at_utc")] public DateTime? DueAtUtc { get; set; }
    [Column("completed_at_utc")] public DateTime? CompletedAtUtc { get; set; }
    [Column("created_at_utc")] public DateTime CreatedAtUtc { get; set; }
    [Column("updated_at_utc")] public DateTime UpdatedAtUtc { get; set; }
}

[Table("notifications")]
public sealed class NotificationEntity
{
    [Key, Column("id"), DatabaseGenerated(DatabaseGeneratedOption.Identity)] public long Id { get; set; }
    [Column("user_id")] public long UserId { get; set; }
    [Column("title"), MaxLength(200)] public string Title { get; set; } = "";
    [Column("message"), MaxLength(1000)] public string? Message { get; set; }
    [Column("notification_type"), MaxLength(40)] public string NotificationType { get; set; } = "general";
    [Column("is_read")] public bool IsRead { get; set; }
    [Column("created_at_utc")] public DateTime CreatedAtUtc { get; set; }
    [Column("read_at_utc")] public DateTime? ReadAtUtc { get; set; }
}

[Table("audit_logs")]
public sealed class AuditLogEntity
{
    [Key, Column("id"), DatabaseGenerated(DatabaseGeneratedOption.Identity)] public long Id { get; set; }
    [Column("user_id")] public long? UserId { get; set; }
    [Column("action"), MaxLength(80)] public string Action { get; set; } = "";
    [Column("entity_name"), MaxLength(100)] public string EntityName { get; set; } = "";
    [Column("entity_id"), MaxLength(80)] public string? EntityId { get; set; }
    [Column("description"), MaxLength(1000)] public string? Description { get; set; }
    [Column("ip_address"), MaxLength(45)] public string? IpAddress { get; set; }
    [Column("created_at_utc")] public DateTime CreatedAtUtc { get; set; }
}

[Table("outbox_messages")]
public sealed class OutboxMessageEntity
{
    [Key, Column("event_id"), MaxLength(36)] public string EventId { get; set; } = "";
    [Column("event_type"), MaxLength(160)] public string EventType { get; set; } = "";
    [Column("payload"), Column(TypeName = "longtext")] public string Payload { get; set; } = "";
    [Column("occurred_at_utc")] public DateTime OccurredAtUtc { get; set; }
    [Column("created_at_utc")] public DateTime CreatedAtUtc { get; set; }
    [Column("next_attempt_at_utc")] public DateTime NextAttemptAtUtc { get; set; }
    [Column("locked_until_utc")] public DateTime? LockedUntilUtc { get; set; }
    [Column("published_at_utc")] public DateTime? PublishedAtUtc { get; set; }
    [Column("processed_at_utc")] public DateTime? ProcessedAtUtc { get; set; }
    [Column("dead_lettered_at_utc")] public DateTime? DeadLetteredAtUtc { get; set; }
    [Column("attempt_count")] public uint AttemptCount { get; set; }
    [Column("last_error"), MaxLength(2000)] public string? LastError { get; set; }
}

[Table("inbox_messages")]
public sealed class InboxMessageEntity
{
    [Column("consumer_name"), MaxLength(120)] public string ConsumerName { get; set; } = "";
    [Column("message_id"), MaxLength(36)] public string MessageId { get; set; } = "";
    [Column("processed_at_utc")] public DateTime ProcessedAtUtc { get; set; }
}

[Table("schema_migrations")]
public sealed class SchemaMigrationEntity
{
    [Key, Column("version"), MaxLength(20)] public string Version { get; set; } = "";
    [Column("description"), MaxLength(200)] public string Description { get; set; } = "";
    [Column("applied_at_utc")] public DateTime AppliedAtUtc { get; set; }
}
