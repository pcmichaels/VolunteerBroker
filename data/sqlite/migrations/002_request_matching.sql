PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS RequestMatches (
    Id TEXT PRIMARY KEY,
    ServiceRequestId TEXT NOT NULL,
    SkillOfferId TEXT NOT NULL,
    MatchedUtc TEXT NOT NULL,
    UNIQUE (ServiceRequestId, SkillOfferId),
    FOREIGN KEY (ServiceRequestId) REFERENCES ServiceRequests(Id) ON DELETE CASCADE,
    FOREIGN KEY (SkillOfferId) REFERENCES SkillOffers(Id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS IX_RequestMatches_ServiceRequestId ON RequestMatches(ServiceRequestId);
CREATE INDEX IF NOT EXISTS IX_RequestMatches_SkillOfferId ON RequestMatches(SkillOfferId);

INSERT OR IGNORE INTO __SchemaMigrations (Id, AppliedUtc)
VALUES ('002_request_matching', CURRENT_TIMESTAMP);
