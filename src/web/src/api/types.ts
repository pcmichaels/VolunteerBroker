export interface Volunteer {
  id: string;
  displayName: string;
  email: string;
  phone: string;
  homeLocation: string;
  createdUtc: string;
}

export interface Organisation {
  id: string;
  name: string;
  contactEmail: string;
  contactPhone: string;
  serviceArea: string;
  createdUtc: string;
}

export interface VolunteeringActivity {
  id: string;
  volunteerId: string;
  serviceRequestId: string | null;
  skillOfferId: string | null;
  location: string;
  hoursDelivered: number;
  activityDateUtc: string;
  notes: string;
}

export interface SkillOffer {
  id: string;
  volunteerId: string;
  serviceType: string;
  hoursAvailablePerWeek: number;
  notes: string;
  isActive: boolean;
  createdUtc: string;
  updatedUtc: string;
}

export interface ServiceRequest {
  id: string;
  organisationId: string | null;
  requesterName: string;
  requesterContact: string;
  beneficiaryName: string;
  serviceType: string;
  description: string;
  hoursRequestedPerWeek: number;
  status: string;
  createdUtc: string;
}

export interface RequestMatch {
  id: string;
  serviceRequestId: string;
  skillOfferId: string;
  matchedUtc: string;
}

export interface RequestHourReportItem {
  serviceRequestId: string;
  serviceType: string;
  beneficiaryName: string;
  requestedHours: number;
  offeredHours: number;
  deliveredHours: number;
  matchCount: number;
}

export interface VolunteerAccountView {
  volunteer: Volunteer;
  activityHistory: VolunteeringActivity[];
  activeOffers: SkillOffer[];
  totalContributedHours: number;
  activityLocations: string[];
}

export interface OrganisationDashboardView {
  organisation: Organisation;
  requests: ServiceRequest[];
}

export interface ValidationProblem {
  errors?: Record<string, string[]>;
  [key: string]: unknown;
}

export interface CreateServiceRequestPayload {
  organisationId: string | null;
  requesterName: string;
  requesterContact: string;
  beneficiaryName: string;
  serviceType: string;
  description: string;
  hoursRequestedPerWeek: number;
}

export interface SkillOfferPayload {
  serviceType: string;
  hoursAvailablePerWeek: number;
  notes: string;
  isActive: boolean;
}

export interface Job {
  id: string;
  requestorType: string;
  requestorName: string;
  requestorContact: string;
  organisationId: string | null;
  legacyServiceRequestId: string | null;
  title: string;
  description: string;
  hoursPerWeek: number | null;
  taskDefinition: string | null;
  startUtc: string;
  endUtc: string | null;
  status: string;
  createdUtc: string;
}

export interface JobCommitment {
  id: string;
  jobId: string;
  volunteerId: string;
  electionType: string;
  committedHoursPerWeek: number | null;
  committedTaskScope: string | null;
  status: string;
  createdUtc: string;
}

export interface VolunteerCompletedJobSummary {
  jobId: string;
  title: string;
  requestorName: string;
  electionType: string;
  committedHoursPerWeek: number | null;
  committedTaskScope: string | null;
  completedUtc: string;
}

export interface CreateOrganisationJobPayload {
  requestorName: string;
  requestorContact: string;
  legacyServiceRequestId: string | null;
  title: string;
  description: string;
  hoursPerWeek: number | null;
  taskDefinition: string | null;
  startUtc: string;
  endUtc: string | null;
  status: string;
}
