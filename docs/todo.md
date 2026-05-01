# TODO

## Phase 1 - Foundations and Project Setup

Objective: Establish the baseline .NET + React solution structure and development workflow.
Dependencies: None.
Estimated effort: 1-2 days.

- [x] 1.1.1 - Create .NET backend project structure (API, services, repositories, domain models).
- [x] 1.1.2 - Create React frontend project structure for volunteer and organisation flows.
- [x] 1.1.3 - Configure shared environment settings for local development.
- [x] 1.1.4 - Add basic health-check endpoint and frontend app shell.
- [x] 1.1.5 - Document local run instructions in README.

## Phase 2 - SQLite Schema and Manual Repository Layer

Objective: Implement persistent storage using SQLite with manually written SQL and repository contracts.
Dependencies: Phase 1.
Estimated effort: 2-3 days.

- [x] 2.1.1 - Design SQLite schema for Volunteer, Organisation, ServiceRequest, SkillOffer, VolunteeringActivity, and HourLedger views/queries.
- [x] 2.1.2 - Add database initialization and migration/bootstrap script strategy for SQLite.
- [x] 2.1.3 - Implement repository interfaces for all core entities.
- [x] 2.1.4 - Implement repository classes with manual SQL queries (no ORM).
- [x] 2.1.5 - Add repository tests for create/read/update flows and hour calculations.

## Phase 3 - Backend Service Layer and API Endpoints

Objective: Build service orchestration and API endpoints for all core use cases in the specification.
Dependencies: Phase 2.
Estimated effort: 3-5 days.

- [x] 3.1.1 - Implement volunteer account service (history, locations, total contributed hours, active offers).
- [x] 3.1.2 - Implement organisation service (profile, request list, add request flow).
- [x] 3.1.3 - Implement skill offer service (create/update/list volunteer skill offers with weekly hours).
- [x] 3.1.4 - Implement request service for self and on-behalf-of requests (requester + beneficiary).
- [x] 3.1.5 - Implement hour ledger service methods for requested/offered/delivered hour totals.
- [x] 3.1.6 - Expose REST API endpoints for each service area.
- [x] 3.1.7 - Add validation and error handling for all API payloads.
- [x] 3.1.8 - Add integration tests for end-to-end API flows against SQLite.

## Phase 4 - React User Experience

Objective: Deliver the required frontend pages and interactions mapped to the backend APIs.
Dependencies: Phase 3.
Estimated effort: 3-5 days.

- [x] 4.1.1 - Build volunteer account page UI showing volunteering history, locations, total hours, and active skill offers.
- [x] 4.1.2 - Build organisation page UI showing organisation profile and request listings.
- [x] 4.1.3 - Build organisation request creation UI for adding new service requests.
- [x] 4.1.4 - Build volunteer skill offer UI for creating and editing offers and weekly hour availability.
- [x] 4.1.5 - Build request-on-behalf-of UI flow capturing requester and beneficiary details.
- [x] 4.1.6 - Add frontend API client layer and error/loading states.
- [x] 4.1.7 - Add frontend tests for the core user journeys.

## Phase 5 - Matching, Hour Transparency, and Quality Hardening

Objective: Complete service-exchange behavior, transparency, and release-ready quality checks.
Dependencies: Phase 4.
Estimated effort: 2-4 days.

### Phase 5.1 - Matching and Hour Reporting

Objective: Make the service exchange visible and measurable.
Dependencies: Phase 4.
Estimated effort: 1-2 days.

- [x] 5.1.1 - Implement matching workflow between service requests and volunteer skill offers.
- [x] 5.1.2 - Add backend/query support to show requested vs offered vs delivered hours per request.
- [x] 5.1.3 - Add frontend summary components for hour transparency by volunteer and organisation.

### Phase 5.2 - Security, Validation, and Final Documentation

Objective: Ensure stable behavior and documentation alignment before release.
Dependencies: Phase 5.1.
Estimated effort: 1-2 days.

- [x] 5.2.1 - Harden input validation and authorization boundaries for volunteer/organisation actions.
- [x] 5.2.2 - Add final integration and regression test pass for all core use cases in spec.md.
- [x] 5.2.3 - Update README to reflect implemented features and remaining gaps.
- [x] 5.2.4 - Review and update docs/spec.md and docs/todo.md for final consistency.

## Phase 6 - Jobs, volunteer job board, and requestor model

Objective: Implement the Job-centric exchange described in `docs/spec.md`: volunteers see cross-organisation available jobs and a jobs-done panel; organisations see and create volunteer jobs; volunteers elect jobs whole or part; clarify Organisation as charitable/non-profit and Requestor as poster of a job.

Dependencies: Phase 5.
Estimated effort: 4-7 days.

### Phase 6.1 - Domain and SQLite schema for Job

Objective: Persist jobs and volunteer commitments with manual SQL.

Dependencies: Phase 6 introduction.
Estimated effort: 1-2 days.

- [x] 6.1.1 - Extend SQLite schema for Job (requestor reference, date range with nullable end, hours-per-week vs task-definition representation, organisation ownership where requestor is organisation).
- [x] 6.1.2 - Extend schema for volunteer election/commitment (whole vs partial; hours or scope fields as needed).
- [x] 6.1.3 - Decide and document mapping between Job and existing ServiceRequest rows (migrate, link table, or supersede) and update repositories accordingly.
- [x] 6.1.4 - Add repository interfaces and manual-SQL implementations for Job list/detail/create and commitment create/list.
- [x] 6.1.5 - Add repository tests for job lifecycle and whole/partial election rules.

### Phase 6.2 - Backend services and APIs

Objective: Expose job discovery and management endpoints aligned to volunteer vs organisation actors.

Dependencies: Phase 6.1.
Estimated effort: 1-2 days.

- [x] 6.2.1 - Implement job service (create/update/list by organisation; global or volunteer-visible available jobs query).
- [x] 6.2.2 - Implement endpoints for volunteer: list available jobs; list completed jobs summary for jobs-done panel; elect job whole or partial.
- [x] 6.2.3 - Implement endpoints for organisation: list own jobs; create new volunteer job with validation (date range, hours vs task definition).
- [x] 6.2.4 - Extend authorization rules so organisation actions apply only to its jobs; volunteer elections apply only to authenticated volunteer context.
- [x] 6.2.5 - Add API integration tests for job board and creation flows.

### Phase 6.3 - React volunteer and organisation UX

Objective: Match signed-in experiences to spec (job list + jobs done; org job list + create).

Dependencies: Phase 6.2.
Estimated effort: 2-3 days.

- [x] 6.3.1 - Volunteer signed-in view: available jobs list (any organisation) with detail and elect whole/partial actions.
- [x] 6.3.2 - Volunteer signed-in view: panel summarising voluntary jobs completed to date.
- [x] 6.3.3 - Organisation signed-in view: list organisation volunteer jobs with status and key fields (dates, hours/week or task summary).
- [x] 6.3.4 - Organisation signed-in view: create volunteer job form (date range, optional end date, hours per week or task definition).
- [x] 6.3.5 - Frontend tests for volunteer job discovery and organisation job creation paths.

### Phase 6.4 - Documentation and consistency pass

Objective: Keep README and specs aligned after Job feature delivery.

Dependencies: Phase 6.3.
Estimated effort: 0.5 day.

- [x] 6.4.1 - Update README implemented vs not-yet-implemented once Phase 6 ships.
- [x] 6.4.2 - Reconcile `docs/spec.md` wording with implemented Job vs ServiceRequest behavior (remove ambiguity).
