/*
  Migration 0002: Peer evaluation per target group member + comment
  Target DBMS: SQL Server (run against AMS_Development and AMS_Test)
  Idempotent: safe to run multiple times.

  Extends dbo.Votes from 1 vote per (assignment, group, voter) to
  1 vote per (assignment, group, voter, target_student_id) with optional comment (<= 500 chars),
  matching SRS BR-PEER-02..08.
*/

IF COL_LENGTH(N'dbo.Votes', N'target_student_id') IS NULL
    ALTER TABLE dbo.Votes ADD target_student_id BIGINT NULL;

IF COL_LENGTH(N'dbo.Votes', N'vote_comment') IS NULL
    ALTER TABLE dbo.Votes ADD vote_comment NVARCHAR(500) NOT NULL
        CONSTRAINT DF_Votes_vote_comment DEFAULT N'';
GO

/* Backfill pre-existing seed rows to another member in the same group so CK_Votes_not_self holds. */
UPDATE v
SET v.target_student_id = (
    SELECT TOP (1) gm.student_id
    FROM dbo.GroupMembers gm
    WHERE gm.group_id = v.group_id
      AND gm.student_id <> v.student_id
    ORDER BY gm.student_id
)
FROM dbo.Votes v
WHERE v.target_student_id IS NULL;

/* Remove any legacy vote in a 1-member group that cannot have a peer target. */
DELETE FROM dbo.Votes
WHERE target_student_id IS NULL;
GO

ALTER TABLE dbo.Votes ALTER COLUMN target_student_id BIGINT NOT NULL;

IF EXISTS (
    SELECT 1
    FROM sys.key_constraints
    WHERE name = N'UQ_Votes_assignment_group_student'
      AND parent_object_id = OBJECT_ID(N'dbo.Votes')
)
    ALTER TABLE dbo.Votes DROP CONSTRAINT UQ_Votes_assignment_group_student;

IF NOT EXISTS (
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = N'FK_Votes_target_member'
      AND parent_object_id = OBJECT_ID(N'dbo.Votes')
)
    ALTER TABLE dbo.Votes
        ADD CONSTRAINT FK_Votes_target_member
        FOREIGN KEY (group_id, target_student_id)
        REFERENCES dbo.GroupMembers(group_id, student_id);

IF NOT EXISTS (
    SELECT 1
    FROM sys.key_constraints
    WHERE name = N'UQ_Votes_assignment_group_student_target'
      AND parent_object_id = OBJECT_ID(N'dbo.Votes')
)
    ALTER TABLE dbo.Votes
        ADD CONSTRAINT UQ_Votes_assignment_group_student_target
        UNIQUE (assignment_id, group_id, student_id, target_student_id);

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_Votes_not_self'
      AND parent_object_id = OBJECT_ID(N'dbo.Votes')
)
    ALTER TABLE dbo.Votes
        ADD CONSTRAINT CK_Votes_not_self
        CHECK (student_id <> target_student_id);
GO

