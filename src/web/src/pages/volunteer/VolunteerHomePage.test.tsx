import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { VolunteerHomePage } from './VolunteerHomePage';

const getVolunteerAccount = vi.fn();
const getVolunteerRequestHourReport = vi.fn();
const listVolunteerMatches = vi.fn();
const listAvailableJobs = vi.fn();
const listVolunteerCompletedJobs = vi.fn();
const createJobElection = vi.fn();
const createSkillOffer = vi.fn();

vi.mock('../../api/client', () => ({
  ApiError: class extends Error {
    readonly status: number;

    constructor(
      message: string,
      status = 500,
    ) {
      super(message);
      this.status = status;
    }
  },
  apiClient: {
    getVolunteerAccount: (...args: unknown[]) => getVolunteerAccount(...args),
    getVolunteerRequestHourReport: (...args: unknown[]) => getVolunteerRequestHourReport(...args),
    listVolunteerMatches: (...args: unknown[]) => listVolunteerMatches(...args),
    listAvailableJobs: (...args: unknown[]) => listAvailableJobs(...args),
    listVolunteerCompletedJobs: (...args: unknown[]) => listVolunteerCompletedJobs(...args),
    createJobElection: (...args: unknown[]) => createJobElection(...args),
    createSkillOffer: (...args: unknown[]) => createSkillOffer(...args),
    updateSkillOffer: vi.fn(),
  },
  extractValidationErrors: () => [],
}));

describe('VolunteerHomePage', () => {
  beforeEach(() => {
    getVolunteerAccount.mockReset();
    getVolunteerRequestHourReport.mockReset();
    listVolunteerMatches.mockReset();
    listAvailableJobs.mockReset();
    listVolunteerCompletedJobs.mockReset();
    createJobElection.mockReset();
    createSkillOffer.mockReset();
  });

  it('loads account and creates an offer', async () => {
    getVolunteerAccount
      .mockResolvedValueOnce({
        volunteer: {
          id: 'vol-1',
          displayName: 'Alex Volunteer',
          email: 'alex@example.test',
          phone: '555-100',
          homeLocation: 'Leeds',
          createdUtc: '2026-01-01T00:00:00Z',
        },
        activityHistory: [],
        activeOffers: [],
        totalContributedHours: 12,
        activityLocations: [],
      })
      .mockResolvedValueOnce({
        volunteer: {
          id: 'vol-1',
          displayName: 'Alex Volunteer',
          email: 'alex@example.test',
          phone: '555-100',
          homeLocation: 'Leeds',
          createdUtc: '2026-01-01T00:00:00Z',
        },
        activityHistory: [],
        activeOffers: [],
        totalContributedHours: 12,
        activityLocations: [],
      });
    getVolunteerRequestHourReport.mockResolvedValue([]);
    listVolunteerMatches.mockResolvedValue([]);
    listAvailableJobs.mockResolvedValue([]);
    listVolunteerCompletedJobs.mockResolvedValue([]);

    createSkillOffer.mockResolvedValueOnce({ id: 'offer-1' });

    render(<VolunteerHomePage />);
    fireEvent.change(screen.getByPlaceholderText('Volunteer id (GUID)'), {
      target: { value: 'vol-1' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Load account' }));
    await waitFor(() => expect(getVolunteerAccount).toHaveBeenCalledWith('vol-1'));

    fireEvent.change(screen.getByLabelText('Service type'), {
      target: { value: 'Plumbing' },
    });
    fireEvent.change(screen.getByLabelText('Hours available/week'), {
      target: { value: '3' },
    });
    fireEvent.change(screen.getByLabelText('Notes'), {
      target: { value: 'Weekends preferred' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Create offer' }));

    await waitFor(() => expect(createSkillOffer).toHaveBeenCalledTimes(1));
    expect(createSkillOffer).toHaveBeenCalledWith('vol-1', {
      serviceType: 'Plumbing',
      hoursAvailablePerWeek: 3,
      notes: 'Weekends preferred',
      isActive: true,
    });
  });

  it('lists available jobs and records a whole election', async () => {
    getVolunteerAccount.mockResolvedValue({
      volunteer: {
        id: 'vol-1',
        displayName: 'Alex Volunteer',
        email: 'alex@example.test',
        phone: '555-100',
        homeLocation: 'Leeds',
        createdUtc: '2026-01-01T00:00:00Z',
      },
      activityHistory: [],
      activeOffers: [],
      totalContributedHours: 12,
      activityLocations: [],
    });
    getVolunteerRequestHourReport.mockResolvedValue([]);
    listVolunteerMatches.mockResolvedValue([]);
    listVolunteerCompletedJobs.mockResolvedValue([]);
    listAvailableJobs
      .mockResolvedValueOnce([
        {
          id: 'job-1',
          requestorType: 'Organisation',
          requestorName: 'Helping Hands',
          requestorContact: 'jobs@help.test',
          organisationId: 'org-1',
          legacyServiceRequestId: null,
          title: 'Garden tidy-up',
          description: 'Weekly gardening support.',
          hoursPerWeek: 3,
          taskDefinition: null,
          startUtc: '2026-01-01T00:00:00Z',
          endUtc: null,
          status: 'Open',
          createdUtc: '2026-01-01T00:00:00Z',
        },
      ])
      .mockResolvedValueOnce([]);
    createJobElection.mockResolvedValueOnce({
      id: 'commit-1',
      jobId: 'job-1',
      volunteerId: 'vol-1',
      electionType: 'Whole',
      committedHoursPerWeek: null,
      committedTaskScope: null,
      status: 'Active',
      createdUtc: '2026-01-02T00:00:00Z',
    });

    render(<VolunteerHomePage />);
    fireEvent.change(screen.getByPlaceholderText('Volunteer id (GUID)'), {
      target: { value: 'vol-1' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Load account' }));

    await waitFor(() => expect(screen.getByText('Garden tidy-up')).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: 'Elect whole' }));

    await waitFor(() => expect(createJobElection).toHaveBeenCalledTimes(1));
    expect(createJobElection).toHaveBeenCalledWith('job-1', 'vol-1', {
      electionType: 'Whole',
      committedHoursPerWeek: null,
      committedTaskScope: null,
    });
  });
});
