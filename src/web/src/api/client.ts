import { getApiBaseUrl } from '../config/env';
import type {
  CreateOrganisationJobPayload,
  CreateServiceRequestPayload,
  Job,
  JobCommitment,
  OrganisationDashboardView,
  RequestHourReportItem,
  RequestMatch,
  ServiceRequest,
  SkillOffer,
  SkillOfferPayload,
  ValidationProblem,
  VolunteerAccountView,
  VolunteerCompletedJobSummary,
} from './types';

export class ApiError extends Error {
  readonly status: number;
  readonly details: unknown;

  constructor(message: string, status: number, details: unknown) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.details = details;
  }
}

function join(path: string): string {
  return `${getApiBaseUrl()}${path}`;
}

async function parseErrorBody(res: Response): Promise<unknown> {
  const contentType = res.headers.get('content-type') ?? '';
  if (contentType.includes('application/json')) {
    return res.json();
  }

  return res.text();
}

async function requestJson<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(join(path), init);
  if (!response.ok) {
    const details = await parseErrorBody(response);
    let message =
      typeof details === 'string'
        ? details
        : `Request failed with status ${response.status}`;
    if (
      details &&
      typeof details === 'object' &&
      'error' in details &&
      typeof (details as { error?: unknown }).error === 'string'
    ) {
      message = (details as { error: string }).error;
    }
    throw new ApiError(message, response.status, details);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

function asJsonBody(value: unknown, actorHeaders?: Record<string, string>): RequestInit {
  return {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      ...(actorHeaders ?? {}),
    },
    body: JSON.stringify(value),
  };
}

export const apiClient = {
  getVolunteerAccount(volunteerId: string): Promise<VolunteerAccountView> {
    return requestJson(`/api/volunteers/${volunteerId}/account`);
  },

  getOrganisationDashboard(organisationId: string): Promise<OrganisationDashboardView> {
    return requestJson(`/api/organisations/${organisationId}`);
  },

  createOrganisationRequest(
    organisationId: string,
    payload: Omit<CreateServiceRequestPayload, 'organisationId'>,
  ): Promise<ServiceRequest> {
    return requestJson(
      `/api/organisations/${organisationId}/requests`,
      asJsonBody(
        {
          ...payload,
          organisationId,
        },
        { 'X-Organisation-Id': organisationId },
      ),
    );
  },

  createRequest(payload: CreateServiceRequestPayload): Promise<ServiceRequest> {
    return requestJson('/api/requests', asJsonBody(payload));
  },

  createSkillOffer(volunteerId: string, payload: SkillOfferPayload): Promise<SkillOffer> {
    return requestJson(
      `/api/volunteers/${volunteerId}/offers`,
      asJsonBody(payload, { 'X-Volunteer-Id': volunteerId }),
    );
  },

  updateSkillOffer(offerId: string, volunteerId: string, payload: SkillOfferPayload): Promise<SkillOffer> {
    return requestJson(`/api/offers/${offerId}`, {
      method: 'PUT',
      headers: {
        'Content-Type': 'application/json',
        'X-Volunteer-Id': volunteerId,
      },
      body: JSON.stringify(payload),
    });
  },

  listVolunteerOffers(volunteerId: string): Promise<SkillOffer[]> {
    return requestJson(`/api/volunteers/${volunteerId}/offers`);
  },

  createRequestMatch(serviceRequestId: string, skillOfferId: string, organisationId: string): Promise<RequestMatch> {
    return requestJson(
      `/api/requests/${serviceRequestId}/matches`,
      asJsonBody(
        { serviceRequestId, skillOfferId },
        { 'X-Organisation-Id': organisationId },
      ),
    );
  },

  listRequestMatches(serviceRequestId: string): Promise<RequestMatch[]> {
    return requestJson(`/api/requests/${serviceRequestId}/matches`);
  },

  listVolunteerMatches(volunteerId: string): Promise<RequestMatch[]> {
    return requestJson(`/api/volunteers/${volunteerId}/matches`);
  },

  getOrganisationRequestHourReport(organisationId: string): Promise<RequestHourReportItem[]> {
    return requestJson(`/api/hours/organisations/${organisationId}/requests`);
  },

  getVolunteerRequestHourReport(volunteerId: string): Promise<RequestHourReportItem[]> {
    return requestJson(`/api/hours/volunteers/${volunteerId}/requests`);
  },

  listAvailableJobs(): Promise<Job[]> {
    return requestJson('/api/jobs/available');
  },

  listOrganisationJobs(organisationId: string): Promise<Job[]> {
    return requestJson(`/api/organisations/${organisationId}/jobs`, {
      headers: { 'X-Organisation-Id': organisationId },
    });
  },

  createOrganisationJob(organisationId: string, payload: CreateOrganisationJobPayload): Promise<Job> {
    return requestJson(
      `/api/organisations/${organisationId}/jobs`,
      asJsonBody(payload, { 'X-Organisation-Id': organisationId }),
    );
  },

  createJobElection(
    jobId: string,
    volunteerId: string,
    payload: {
      electionType: 'Whole' | 'Partial';
      committedHoursPerWeek: number | null;
      committedTaskScope: string | null;
    },
  ): Promise<JobCommitment> {
    return requestJson(
      `/api/jobs/${jobId}/elections`,
      asJsonBody(
        {
          volunteerId,
          electionType: payload.electionType,
          committedHoursPerWeek: payload.committedHoursPerWeek,
          committedTaskScope: payload.committedTaskScope,
        },
        { 'X-Volunteer-Id': volunteerId },
      ),
    );
  },

  listVolunteerCompletedJobs(volunteerId: string): Promise<VolunteerCompletedJobSummary[]> {
    return requestJson(`/api/volunteers/${volunteerId}/jobs/completed`, {
      headers: { 'X-Volunteer-Id': volunteerId },
    });
  },
};

export function extractValidationErrors(error: unknown): string[] {
  if (!(error instanceof ApiError)) {
    return [];
  }

  const details = error.details as ValidationProblem;
  if (!details?.errors) {
    return [];
  }

  return Object.entries(details.errors).flatMap(([field, messages]) =>
    messages.map((message) => `${field}: ${message}`),
  );
}
