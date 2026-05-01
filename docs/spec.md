# Volunteer Broker Specification

## Product Vision

Volunteer Broker is an application for organisations and individuals to request voluntary services and for volunteers to offer time and skills.

The platform operates as a service exchange centered on **jobs** posted by **requestors** (typically organisations). Volunteers discover open jobs, elect to take work **in whole or in part**, and their completed voluntary work is recorded.

At a high level:
- **Jobs** describe needed voluntary work (timing, hours or task shape, and who posted them).
- Volunteer hours offered and delivered are recorded in the system.
- Requested or committed hours are visible so participants can see progress and fairness.

## Core Use Cases

1. A volunteer signs in and sees a **list of available jobs** from any organisation (and elsewhere as applicable), and a **summary panel** of voluntary jobs they have done so far.
2. An organisation signs in, sees its volunteer jobs, and **creates a new volunteer job**.
3. A volunteer **elects** to perform a job **in whole or in part** (commitment scoped to that job).
4. An organisation requests support via a job (for example, a hospice posting a cleaner role for 3 hours per week within a date range).
5. An organisation requests specialist support via a job (for example, an aid agency posting 5 consultancy hours with a task-oriented description).
6. A volunteer offers general or specialist skills with weekly hour availability (for example, a plumber offering 3 hours per week), which may complement job discovery and matching.
7. A person requests services on behalf of someone else (for example, an elderly relative); the **requestor** on the job or related record identifies who asked versus who benefits.

## Functional Requirements

1. The system must allow volunteers to register and manage a volunteer account.
2. The system must allow organisations to register and manage an organisation account.
3. The system must allow **requestors** (individuals or organisations) to create and manage **jobs** according to the Job definition below.
4. When a volunteer is signed in, the system must show **available jobs** from any organisation (cross-organisation job listing appropriate for discovery).
5. When a volunteer is signed in, the system must show a **panel summarising voluntary jobs they have completed** (and sufficient detail to understand what was done and where, consistent with activity history).
6. When an organisation is signed in, the system must show **its volunteer jobs** and allow **creation of new volunteer jobs**.
7. The system must allow a volunteer to **elect** to take a job **in whole or in part**, and persist that commitment.
8. The system must allow requestors (legacy wording: requesters) to create service requests or equivalent job-linked flows for themselves or on behalf of another person where beneficiary differs from requestor.
9. The system must allow volunteers to publish skill offers with available hours per week.
10. The system must store and display requested or committed hours per job (and per service request where still used).
11. The system must store and display offered and delivered volunteer hours.
12. The system must track where volunteering was performed and associate it with volunteer activity history.
13. The system must support explicit matching between service requests and skill offers where still applicable, and align matching with job commitments as the model evolves.
14. The system must expose hour transparency for organisation and volunteer views at job and/or request level as appropriate.

## Technical Architecture

### Technology Stack

- Back-end: .NET
- Front-end: React
- Database: SQLite

### Data Access Approach

- The system will use a service/repository pattern.
- Services contain business logic and orchestration.
- Repositories handle data access responsibilities.
- No ORM will be used.
- Repository methods will use manually written SQL queries.

### Database Choice Constraint

- SQLite is the required and only database for this system.
- This choice is intentional because the data model is simple and does not require a heavier database platform.

## Pages and Features

### Volunteer experience (signed-in)

- **Available jobs:** list of open jobs from organisations (and other requestors as supported), suitable for browsing and electing to participate.
- **Jobs done panel:** summary of voluntary jobs the volunteer has completed so far; populated from **Completed** job commitments (see Implementation status section). Activity history linkage for jobs is future refinement.
- **Volunteer account page** (extended): volunteering completed, locations, total hours, active skill offers, and matched-request transparency where still used.

### Organisation experience (signed-in)

- **Volunteer jobs:** list of jobs created by the organisation (current and past).
- **Create job:** flow to define a new volunteer job per the Job definition below.
- **Organisation profile and legacy flows:** organisation profile; listing of service requests if retained alongside jobs; add new service requests or jobs per unified UX decisions; requested hours per request/job and status; matching with volunteer skill offers where applicable; requested vs offered vs delivered hour transparency.

### Skill Offering

- Volunteers can create one or more skill offers.
- Each skill offer includes:
  - skill/service type
  - number of hours offered per week
  - optional notes (for example, experience level or constraints)

### Requesting on Behalf of Another Person

- A requester can create a request for another person.
- The request must identify both:
  - requester (person submitting)
  - beneficiary (person receiving help)

## Data Concepts

- **Job:** A unit of voluntary work offered to volunteers. It includes:
  - **Date range:** start date required; **end date optional** (open-ended jobs allowed).
  - **Scope:** either **hours per week** *or* a **task definition** (natural-language or structured description of the work), according to how the requestor defines the need.
  - Association with the **requestor** who posted it (see Requestor).
- **Volunteer:** A person who may **elect** to do a job **in whole or in part**; may also publish skill offers and accrue activity history.
- **Organisation:** A **charitable or non-profit organisation** that can post jobs and act as a requestor.
- **Requestor:** **Someone or an organisation** that requests volunteer help—i.e. the party responsible for posting or owning a job (not necessarily the beneficiary). A requestor may be an organisation or an individual (for example requesting on behalf of a relative).
- **Service Request:** A persisted need described with requester, beneficiary, service type, weekly hours requested, and status. It powers the legacy **request list**, **request-to-offer matching**, and **hour transparency** views keyed by `serviceRequestId`. Service requests are **not** automatically created when a Job is created.
- **Job-to-ServiceRequest mapping (implemented):** `Jobs` and `ServiceRequests` are **parallel** tables. A job **may** reference at most one service request through nullable `LegacyServiceRequestId` (unique when present). This FK is optional and exists so migrated or linked scenarios can be expressed without merging rows. There is **no** database trigger or job keeping the two entities synchronised beyond what callers write.
- Skill Offer: service type and volunteer hours available (paired with **Request Match** to service requests).
- **Job commitment / election:** `JobCommitment` rows record that a volunteer elected a job **Whole** or **Partial**, including optional committed hours per week and/or committed task scope for partial elections. Elections do **not** create request matches or skill-offer rows.
- Volunteering Activity: delivered service record including hours and location (today populated independently of job commitments; deeper linkage is future work).
- **Request Match:** Explicit relationship between a **service request** and a **skill offer** only (not tied to `Job`/`JobCommitment`).
- **Hour Ledger (implemented reporting surface):** Aggregates requested/offered/delivered hours around **service requests** (globally, per organisation, per volunteer). Separate job-centric hour rollups are **not** implemented as ledger endpoints in Phase 6.

## Implementation status and ambiguity removal (Phase 6)

This section records **what the shipped codebase does** so the Job-centric vision above does not collide with the older Service Request exchange.

### Two exchanges side by side

| Aspect | Service Request flow | Job flow |
|--------|------------------------|---------|
| Primary artefact | `ServiceRequest` | `Job` |
| Volunteer engagement | Publish **SkillOffer**; optional **RequestMatch** to a request | Browse **available jobs**; **elect** via `JobCommitment` |
| Organisation actions | Create/list requests; create matches | Create/update/list **organisation jobs** |
| Hour transparency UI/API | Yes (per matched request) | Not duplicated under `/api/hours/...` in Phase 6 |
| Linking | Optional `Job.LegacyServiceRequestId` | Optional pointer only |

Both flows coexist intentionally so Phase 5 behaviour stays stable while Phase 6 job-board behaviour is added.

### Organisation jobs versus requests

- **Volunteer jobs** (organisation dashboard UI + `/api/organisations/{id}/jobs`) are **Jobs**: dated scope, hours/week *or* task definition, status on the job row.
- **Service requests** (same dashboard + `/api/organisations/{id}/requests`) remain the beneficiary-oriented **ServiceRequest** model from earlier phases.

### Requestor role on jobs

- Jobs created through the organisation API carry requestor contact (and optional display name); storage uses `RequestorType` appropriate for organisation-owned posts.
- The product vision allows **individual** requestors; Phase 6 does **not** add a separate “individual job poster” API or route beyond what an organisation-scoped job already stores as text fields. Expanding that is backlog.

### Jobs-done panel and commitment lifecycle

- `GET /api/volunteers/{volunteerId}/jobs/completed` returns summaries built from **JobCommitments filtered to status `Completed`**.
- Volunteer elections via `POST /api/jobs/{jobId}/elections` create commitments with status **`Active`** (until a future workflow updates them).
- Phase 6 therefore exposes the panel whenever **`Completed`** commitments exist (for example from operational seeding, bootstrap, or future APIs). There is **no** Phase 6 volunteer-facing action that marks a commitment completed.

### Authentication note

- Actor enforcement uses headers (`X-Organisation-Id`, `X-Volunteer-Id`) aligned with prior phases. Full interactive login is outside Phase 6.

### Functional requirements crosswalk (short)

- Requirements **4-7** (jobs discovery, jobs-done, org jobs, elections): implemented per Phase 6 UI/API with the lifecycle caveat above for **Completed**.
- Requirement **8** (service requests / on-behalf-of): implemented via **ServiceRequest** flows (`RequestOnBehalfPage`, organisation requests); jobs may optionally reference a legacy request id only when explicitly supplied.
- Requirement **10**: interpreted as hour transparency for **service requests** in Phase 6; job-level aggregates are not additional ledger endpoints.
- Requirement **13**: **Request Match** remains service-request-based; alignment with job commitments means both can appear in one volunteer/org session without automatic linkage.
- Requirement **14**: hour transparency is implemented at **request** level in API/UI; job-specific transparency would extend reporting in a later phase.

## Non-Functional Goals

- Simple and clear user flows for volunteers and organisations.
- Transparent hour tracking to support trust and accountability.
- Extensible design so new service categories and matching rules can be added later.
- Actor-bound write operations for organisation and volunteer actions.

