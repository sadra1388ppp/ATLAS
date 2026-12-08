-- ATLAS initial database schema
-- MariaDB 11.4 / InnoDB / utf8mb4
-- Run once against the already-created "atlas" database in HeidiSQL.
-- SQL files in Backend/database/migrations are the database source of truth.
-- All *_at_utc values are UTC. The application must convert to/from local time.

USE atlas;

CREATE TABLE schema_migrations (
    version VARCHAR(20) NOT NULL,
    description VARCHAR(200) NOT NULL,
    applied_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    PRIMARY KEY (version)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE users (
    id BIGINT NOT NULL AUTO_INCREMENT,
    username VARCHAR(100) NOT NULL,
    password_hash VARCHAR(512) NOT NULL,
    display_name VARCHAR(160) NOT NULL,
    email VARCHAR(254) NULL,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    failed_login_count INT UNSIGNED NOT NULL DEFAULT 0,
    locked_until_utc DATETIME(6) NULL,
    last_login_at_utc DATETIME(6) NULL,
    created_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (id),
    UNIQUE KEY uq_users_username (username),
    UNIQUE KEY uq_users_email (email),
    KEY ix_users_active (is_active)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE roles (
    id BIGINT NOT NULL AUTO_INCREMENT,
    code VARCHAR(50) NOT NULL,
    name VARCHAR(100) NOT NULL,
    description VARCHAR(300) NULL,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    PRIMARY KEY (id),
    UNIQUE KEY uq_roles_code (code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE permissions (
    code VARCHAR(100) NOT NULL,
    name VARCHAR(120) NOT NULL,
    description VARCHAR(300) NULL,
    PRIMARY KEY (code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE user_roles (
    user_id BIGINT NOT NULL,
    role_id BIGINT NOT NULL,
    assigned_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    PRIMARY KEY (user_id, role_id),
    KEY ix_user_roles_role_id (role_id),
    CONSTRAINT fk_user_roles_user
        FOREIGN KEY (user_id) REFERENCES users (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    CONSTRAINT fk_user_roles_role
        FOREIGN KEY (role_id) REFERENCES roles (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE role_permissions (
    role_id BIGINT NOT NULL,
    permission_code VARCHAR(100) NOT NULL,
    PRIMARY KEY (role_id, permission_code),
    KEY ix_role_permissions_permission (permission_code),
    CONSTRAINT fk_role_permissions_role
        FOREIGN KEY (role_id) REFERENCES roles (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    CONSTRAINT fk_role_permissions_permission
        FOREIGN KEY (permission_code) REFERENCES permissions (code)
        ON UPDATE RESTRICT ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE branches (
    id BIGINT NOT NULL AUTO_INCREMENT,
    code VARCHAR(40) NOT NULL,
    name VARCHAR(160) NOT NULL,
    address VARCHAR(500) NULL,
    phone_number VARCHAR(32) NULL,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    created_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (id),
    UNIQUE KEY uq_branches_code (code),
    KEY ix_branches_active (is_active)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE departments (
    id BIGINT NOT NULL AUTO_INCREMENT,
    branch_id BIGINT NOT NULL,
    parent_department_id BIGINT NULL,
    code VARCHAR(40) NOT NULL,
    name VARCHAR(160) NOT NULL,
    description VARCHAR(500) NULL,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    created_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (id),
    UNIQUE KEY uq_departments_branch_code (branch_id, code),
    UNIQUE KEY uq_departments_branch_id (branch_id, id),
    KEY ix_departments_parent (branch_id, parent_department_id),
    CONSTRAINT fk_departments_branch
        FOREIGN KEY (branch_id) REFERENCES branches (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    CONSTRAINT fk_departments_parent
        FOREIGN KEY (branch_id, parent_department_id)
        REFERENCES departments (branch_id, id)
        ON UPDATE RESTRICT ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE employees (
    id BIGINT NOT NULL AUTO_INCREMENT,
    user_id BIGINT NULL,
    branch_id BIGINT NOT NULL,
    department_id BIGINT NULL,
    employee_number VARCHAR(50) NOT NULL,
    first_name VARCHAR(100) NOT NULL,
    last_name VARCHAR(100) NOT NULL,
    job_title VARCHAR(120) NULL,
    work_email VARCHAR(254) NULL,
    work_phone VARCHAR(32) NULL,
    employment_status VARCHAR(24) NOT NULL DEFAULT 'active',
    hired_at_utc DATETIME(6) NULL,
    created_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (id),
    UNIQUE KEY uq_employees_user (user_id),
    UNIQUE KEY uq_employees_number (employee_number),
    KEY ix_employees_branch_department (branch_id, department_id),
    KEY ix_employees_status (employment_status),
    CONSTRAINT fk_employees_user
        FOREIGN KEY (user_id) REFERENCES users (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    CONSTRAINT fk_employees_branch
        FOREIGN KEY (branch_id) REFERENCES branches (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    CONSTRAINT fk_employees_department
        FOREIGN KEY (branch_id, department_id)
        REFERENCES departments (branch_id, id)
        ON UPDATE RESTRICT ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE request_types (
    id BIGINT NOT NULL AUTO_INCREMENT,
    code VARCHAR(40) NOT NULL,
    name VARCHAR(120) NOT NULL,
    description VARCHAR(500) NULL,
    default_priority TINYINT UNSIGNED NOT NULL DEFAULT 3,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    PRIMARY KEY (id),
    UNIQUE KEY uq_request_types_code (code),
    CONSTRAINT chk_request_types_priority CHECK (default_priority BETWEEN 1 AND 5)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE requests (
    id BIGINT NOT NULL AUTO_INCREMENT,
    request_number VARCHAR(40) NOT NULL,
    request_type_id BIGINT NOT NULL,
    created_by_user_id BIGINT NOT NULL,
    assigned_to_user_id BIGINT NULL,
    department_id BIGINT NULL,
    title VARCHAR(240) NOT NULL,
    description TEXT NULL,
    status VARCHAR(24) NOT NULL DEFAULT 'new',
    priority TINYINT UNSIGNED NOT NULL DEFAULT 3,
    due_at_utc DATETIME(6) NULL,
    closed_at_utc DATETIME(6) NULL,
    created_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (id),
    UNIQUE KEY uq_requests_number (request_number),
    KEY ix_requests_status_created (status, created_at_utc),
    KEY ix_requests_assigned_status (assigned_to_user_id, status),
    KEY ix_requests_department_status (department_id, status),
    KEY ix_requests_due (status, due_at_utc),
    CONSTRAINT chk_requests_priority CHECK (priority BETWEEN 1 AND 5),
    CONSTRAINT fk_requests_type
        FOREIGN KEY (request_type_id) REFERENCES request_types (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    CONSTRAINT fk_requests_creator
        FOREIGN KEY (created_by_user_id) REFERENCES users (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    CONSTRAINT fk_requests_assignee
        FOREIGN KEY (assigned_to_user_id) REFERENCES users (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    CONSTRAINT fk_requests_department
        FOREIGN KEY (department_id) REFERENCES departments (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE request_history (
    id BIGINT NOT NULL AUTO_INCREMENT,
    request_id BIGINT NOT NULL,
    changed_by_user_id BIGINT NULL,
    action VARCHAR(40) NOT NULL,
    old_value VARCHAR(500) NULL,
    new_value VARCHAR(500) NULL,
    note VARCHAR(1000) NULL,
    created_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    PRIMARY KEY (id),
    KEY ix_request_history_request_date (request_id, created_at_utc),
    CONSTRAINT fk_request_history_request
        FOREIGN KEY (request_id) REFERENCES requests (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    CONSTRAINT fk_request_history_user
        FOREIGN KEY (changed_by_user_id) REFERENCES users (id)
        ON UPDATE RESTRICT ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE work_tasks (
    id BIGINT NOT NULL AUTO_INCREMENT,
    request_id BIGINT NULL,
    title VARCHAR(240) NOT NULL,
    description TEXT NULL,
    created_by_user_id BIGINT NOT NULL,
    assigned_to_user_id BIGINT NULL,
    status VARCHAR(24) NOT NULL DEFAULT 'new',
    priority TINYINT UNSIGNED NOT NULL DEFAULT 3,
    due_at_utc DATETIME(6) NULL,
    completed_at_utc DATETIME(6) NULL,
    created_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (id),
    KEY ix_work_tasks_assigned_status (assigned_to_user_id, status),
    KEY ix_work_tasks_request (request_id),
    KEY ix_work_tasks_due (status, due_at_utc),
    CONSTRAINT chk_work_tasks_priority CHECK (priority BETWEEN 1 AND 5),
    CONSTRAINT fk_work_tasks_request
        FOREIGN KEY (request_id) REFERENCES requests (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    CONSTRAINT fk_work_tasks_creator
        FOREIGN KEY (created_by_user_id) REFERENCES users (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    CONSTRAINT fk_work_tasks_assignee
        FOREIGN KEY (assigned_to_user_id) REFERENCES users (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE notifications (
    id BIGINT NOT NULL AUTO_INCREMENT,
    user_id BIGINT NOT NULL,
    title VARCHAR(200) NOT NULL,
    message VARCHAR(1000) NULL,
    notification_type VARCHAR(40) NOT NULL DEFAULT 'general',
    is_read TINYINT(1) NOT NULL DEFAULT 0,
    created_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    read_at_utc DATETIME(6) NULL,
    PRIMARY KEY (id),
    KEY ix_notifications_user_read_date (user_id, is_read, created_at_utc),
    CONSTRAINT fk_notifications_user
        FOREIGN KEY (user_id) REFERENCES users (id)
        ON UPDATE RESTRICT ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE audit_logs (
    id BIGINT NOT NULL AUTO_INCREMENT,
    user_id BIGINT NULL,
    action VARCHAR(80) NOT NULL,
    entity_name VARCHAR(100) NOT NULL,
    entity_id VARCHAR(80) NULL,
    description VARCHAR(1000) NULL,
    ip_address VARCHAR(45) NULL,
    created_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    PRIMARY KEY (id),
    KEY ix_audit_logs_date (created_at_utc),
    KEY ix_audit_logs_entity (entity_name, entity_id, created_at_utc),
    KEY ix_audit_logs_user_date (user_id, created_at_utc),
    CONSTRAINT fk_audit_logs_user
        FOREIGN KEY (user_id) REFERENCES users (id)
        ON UPDATE RESTRICT ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- The first administrator account is created through the application.
-- Never store a default username or password in this script.
INSERT INTO roles (code, name, description) VALUES
    ('administrator', 'Administrator', 'Full system administration access.'),
    ('manager', 'Manager', 'Manages day-to-day branch or department operations.'),
    ('employee', 'Employee', 'Standard employee access.');

INSERT INTO permissions (code, name, description) VALUES
    ('users.view', 'View users', 'View user accounts.'),
    ('users.manage', 'Manage users', 'Create, update and deactivate user accounts.'),
    ('roles.manage', 'Manage access', 'Manage roles and permission assignments.'),
    ('organization.manage', 'Manage organization structure', 'Manage branches and departments.'),
    ('employees.view', 'View employees', 'View employee records.'),
    ('employees.manage', 'Manage employees', 'Create and update employee records.'),
    ('requests.view', 'View requests', 'View operational requests.'),
    ('requests.create', 'Create requests', 'Create operational requests.'),
    ('requests.assign', 'Assign requests', 'Assign requests to users.'),
    ('requests.manage', 'Manage requests', 'Update request status and details.'),
    ('tasks.view', 'View tasks', 'View tasks assigned to users.'),
    ('tasks.manage', 'Manage tasks', 'Create, assign and update tasks.'),
    ('notifications.view', 'View notifications', 'View personal notifications.'),
    ('audit.view', 'View audit history', 'View system change history.');

INSERT INTO role_permissions (role_id, permission_code)
SELECT roles.id, permissions.code
FROM roles
CROSS JOIN permissions
WHERE roles.code = 'administrator';

INSERT INTO role_permissions (role_id, permission_code)
SELECT roles.id, permissions.code
FROM roles
JOIN permissions ON permissions.code IN (
    'employees.view',
    'requests.view',
    'requests.create',
    'requests.assign',
    'requests.manage',
    'tasks.view',
    'tasks.manage',
    'notifications.view'
)
WHERE roles.code = 'manager';

INSERT INTO role_permissions (role_id, permission_code)
SELECT roles.id, permissions.code
FROM roles
JOIN permissions ON permissions.code IN (
    'employees.view',
    'requests.view',
    'requests.create',
    'tasks.view',
    'notifications.view'
)
WHERE roles.code = 'employee';

INSERT INTO schema_migrations (version, description)
VALUES ('001', 'Initial ATLAS database schema');
