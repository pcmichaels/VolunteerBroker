PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS Jobs (
    Id TEXT PRIMARY KEY,
    RequestorType TEXT NOT NULL,
    RequestorName TEXT NOT NULL,
    RequestorContact TEXT NOT NULL,
    OrganisationId TEXT NULL,
    LegacyServiceRequestId TEXT NULL,
    Title TEXT NOT NULL,
    Description TEXT NOT NULL,
    HoursPerWeek REAL NULL,
    TaskDefinition TEXT NULL,
    StartUtc TEXT NOT NULL,
    EndUtc TEXT NULL,
    Status TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    CHECK (RequestorType IN ('Organisation', 'Individual')),
    CHECK ((HoursPerWeek IS NOT NULL AND TaskDefinition IS NULL) OR (HoursPerWeek IS NULL AND TaskDefinition IS NOT NULL)),
    CHECK (EndUtc IS NULL OR EndUtc >= StartUtc),
    CHECK ((RequestorType = 'Organisation' AND OrganisationId IS NOT NULL) OR (RequestorType = 'Individual' AND OrganisationId IS NULL)),
    FOREIGN KEY (OrganisationId) REFERENCES Organisations(Id),
    FOREIGN KEY (LegacyServiceRequestId) REFERENCES ServiceRequests(Id)
);

CREATE UNIQUE INDEX IF NOT EXISTS UX_Jobs_LegacyServiceRequestId ON Jobs(LegacyServiceRequestId);
CREATE INDEX IF NOT EXISTS IX_Jobs_OrganisationId ON Jobs(OrganisationId);
CREATE INDEX IF NOT EXISTS IX_Jobs_Status ON Jobs(Status);
CREATE INDEX IF NOT EXISTS IX_Jobs_StartUtc_EndUtc ON Jobs(StartUtc, EndUtc);

CREATE TABLE IF NOT EXISTS JobCommitments (
    Id TEXT PRIMARY KEY,
    JobId TEXT NOT NULL,
    VolunteerId TEXT NOT NULL,
    ElectionType TEXT NOT NULL,
    CommittedHoursPerWeek REAL NULL,
    CommittedTaskScope TEXT NULL,
    Status TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    CHECK (ElectionType IN ('Whole', 'Partial')),
    CHECK ((ElectionType = 'Whole' AND CommittedHoursPerWeek IS NULL) OR (ElectionType = 'Partial')),
    CHECK ((ElectionType = 'Whole') OR (CommittedHoursPerWeek IS NOT NULL OR LENGTH(TRIM(IFNULL(CommittedTaskScope, ''))) > 0)),
    FOREIGN KEY (JobId) REFERENCES Jobs(Id) ON DELETE CASCADE,
    FOREIGN KEY (VolunteerId) REFERENCES Volunteers(Id),
    UNIQUE (JobId, VolunteerId)
);

CREATE INDEX IF NOT EXISTS IX_JobCommitments_JobId ON JobCommitments(JobId);
CREATE INDEX IF NOT EXISTS IX_JobCommitments_VolunteerId ON JobCommitments(VolunteerId);

INSERT OR IGNORE INTO __SchemaMigrations (Id, AppliedUtc)
VALUES ('003_job_model', CURRENT_TIMESTAMP);
