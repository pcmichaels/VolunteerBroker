PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS __SchemaMigrations (
    Id TEXT PRIMARY KEY,
    AppliedUtc TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Volunteers (
    Id TEXT PRIMARY KEY,
    DisplayName TEXT NOT NULL,
    Email TEXT NOT NULL,
    Phone TEXT NOT NULL,
    HomeLocation TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Organisations (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    ContactEmail TEXT NOT NULL,
    ContactPhone TEXT NOT NULL,
    ServiceArea TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS ServiceRequests (
    Id TEXT PRIMARY KEY,
    OrganisationId TEXT NULL,
    RequesterName TEXT NOT NULL,
    RequesterContact TEXT NOT NULL,
    BeneficiaryName TEXT NOT NULL,
    ServiceType TEXT NOT NULL,
    Description TEXT NOT NULL,
    HoursRequestedPerWeek REAL NOT NULL,
    Status TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (OrganisationId) REFERENCES Organisations(Id)
);

CREATE TABLE IF NOT EXISTS SkillOffers (
    Id TEXT PRIMARY KEY,
    VolunteerId TEXT NOT NULL,
    ServiceType TEXT NOT NULL,
    HoursAvailablePerWeek REAL NOT NULL,
    Notes TEXT NOT NULL,
    IsActive INTEGER NOT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    FOREIGN KEY (VolunteerId) REFERENCES Volunteers(Id)
);

CREATE TABLE IF NOT EXISTS VolunteeringActivities (
    Id TEXT PRIMARY KEY,
    VolunteerId TEXT NOT NULL,
    ServiceRequestId TEXT NULL,
    SkillOfferId TEXT NULL,
    Location TEXT NOT NULL,
    HoursDelivered REAL NOT NULL,
    ActivityDateUtc TEXT NOT NULL,
    Notes TEXT NOT NULL,
    FOREIGN KEY (VolunteerId) REFERENCES Volunteers(Id),
    FOREIGN KEY (ServiceRequestId) REFERENCES ServiceRequests(Id),
    FOREIGN KEY (SkillOfferId) REFERENCES SkillOffers(Id)
);

CREATE INDEX IF NOT EXISTS IX_ServiceRequests_OrganisationId ON ServiceRequests(OrganisationId);
CREATE INDEX IF NOT EXISTS IX_SkillOffers_VolunteerId ON SkillOffers(VolunteerId);
CREATE INDEX IF NOT EXISTS IX_VolunteeringActivities_VolunteerId ON VolunteeringActivities(VolunteerId);
CREATE INDEX IF NOT EXISTS IX_VolunteeringActivities_ServiceRequestId ON VolunteeringActivities(ServiceRequestId);

CREATE VIEW IF NOT EXISTS HourLedger AS
SELECT
    'global' AS Scope,
    NULL AS ServiceRequestId,
    COALESCE((SELECT SUM(HoursRequestedPerWeek) FROM ServiceRequests), 0.0) AS RequestedHours,
    COALESCE((SELECT SUM(HoursAvailablePerWeek) FROM SkillOffers WHERE IsActive = 1), 0.0) AS OfferedHours,
    COALESCE((SELECT SUM(HoursDelivered) FROM VolunteeringActivities), 0.0) AS DeliveredHours;

INSERT OR IGNORE INTO __SchemaMigrations (Id, AppliedUtc)
VALUES ('001_initial_schema', CURRENT_TIMESTAMP);
