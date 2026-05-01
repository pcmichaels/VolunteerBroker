import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { OrganisationHomePage } from './OrganisationHomePage';

const getOrganisationDashboard = vi.fn();
const getOrganisationRequestHourReport = vi.fn();
const listOrganisationJobs = vi.fn();
const createOrganisationJob = vi.fn();
const createOrganisationRequest = vi.fn();
const createRequestMatch = vi.fn();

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
    getOrganisationDashboard: (...args: unknown[]) => getOrganisationDashboard(...args),
    getOrganisationRequestHourReport: (...args: unknown[]) => getOrganisationRequestHourReport(...args),
    listOrganisationJobs: (...args: unknown[]) => listOrganisationJobs(...args),
    createOrganisationJob: (...args: unknown[]) => createOrganisationJob(...args),
    createOrganisationRequest: (...args: unknown[]) => createOrganisationRequest(...args),
    createRequestMatch: (...args: unknown[]) => createRequestMatch(...args),
  },
  extractValidationErrors: () => [],
}));

describe('OrganisationHomePage', () => {
  beforeEach(() => {
    getOrganisationDashboard.mockReset();
    getOrganisationRequestHourReport.mockReset();
    listOrganisationJobs.mockReset();
    createOrganisationJob.mockReset();
    createOrganisationRequest.mockReset();
    createRequestMatch.mockReset();
  });

  it('loads dashboard and creates a new request', async () => {
    getOrganisationDashboard
      .mockResolvedValueOnce({
        organisation: {
          id: 'org-1',
          name: 'Helping Hands',
          contactEmail: 'contact@help.org',
          contactPhone: '123',
          serviceArea: 'North',
          createdUtc: '2026-01-01T00:00:00Z',
        },
        requests: [],
      })
      .mockResolvedValueOnce({
        organisation: {
          id: 'org-1',
          name: 'Helping Hands',
          contactEmail: 'contact@help.org',
          contactPhone: '123',
          serviceArea: 'North',
          createdUtc: '2026-01-01T00:00:00Z',
        },
        requests: [],
      });
    getOrganisationRequestHourReport.mockResolvedValue([]);
    listOrganisationJobs.mockResolvedValue([]);
    createOrganisationRequest.mockResolvedValueOnce({ id: 'req-1' });

    render(<OrganisationHomePage />);
    fireEvent.change(screen.getByPlaceholderText('Organisation id (GUID)'), {
      target: { value: 'org-1' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Load dashboard' }));

    await waitFor(() => expect(getOrganisationDashboard).toHaveBeenCalledWith('org-1'));

    fireEvent.change(screen.getByLabelText('Requester name'), {
      target: { value: 'Sam Carter' },
    });
    fireEvent.change(screen.getByLabelText('Requester contact'), {
      target: { value: 'sam@example.test' },
    });
    fireEvent.change(screen.getByLabelText('Beneficiary name'), {
      target: { value: 'Eva Carter' },
    });
    fireEvent.change(screen.getByLabelText('Service type'), {
      target: { value: 'Transport support' },
    });
    fireEvent.change(screen.getByLabelText('Description'), {
      target: { value: 'Weekly hospital transport' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Create request' }));

    await waitFor(() => expect(createOrganisationRequest).toHaveBeenCalledTimes(1));
    expect(createOrganisationRequest).toHaveBeenCalledWith('org-1', {
      requesterName: 'Sam Carter',
      requesterContact: 'sam@example.test',
      beneficiaryName: 'Eva Carter',
      serviceType: 'Transport support',
      description: 'Weekly hospital transport',
      hoursRequestedPerWeek: 1,
    });
  });

  it('creates a volunteer job with hours scope', async () => {
    getOrganisationDashboard.mockResolvedValue({
      organisation: {
        id: 'org-1',
        name: 'Helping Hands',
        contactEmail: 'contact@help.org',
        contactPhone: '123',
        serviceArea: 'North',
        createdUtc: '2026-01-01T00:00:00Z',
      },
      requests: [],
    });
    getOrganisationRequestHourReport.mockResolvedValue([]);
    listOrganisationJobs.mockResolvedValueOnce([]).mockResolvedValueOnce([
      {
        id: 'job-new',
        requestorType: 'Organisation',
        requestorName: 'Helping Hands',
        requestorContact: 'poster@help.org',
        organisationId: 'org-1',
        legacyServiceRequestId: null,
        title: 'Weekend meals',
        description: '',
        hoursPerWeek: 2.5,
        taskDefinition: null,
        startUtc: '2026-06-15T09:00:00Z',
        endUtc: null,
        status: 'Open',
        createdUtc: '2026-01-01T00:00:00Z',
      },
    ]);
    createOrganisationJob.mockResolvedValueOnce({ id: 'job-new' });

    render(<OrganisationHomePage />);
    fireEvent.change(screen.getByPlaceholderText('Organisation id (GUID)'), {
      target: { value: 'org-1' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Load dashboard' }));
    await waitFor(() => expect(getOrganisationDashboard).toHaveBeenCalledWith('org-1'));

    fireEvent.change(screen.getByLabelText('Requestor contact'), {
      target: { value: 'poster@help.org' },
    });
    fireEvent.change(screen.getByLabelText('Job title'), {
      target: { value: 'Weekend meals' },
    });
    fireEvent.change(screen.getByLabelText('Start (local)'), {
      target: { value: '2026-06-15T10:00' },
    });
    fireEvent.change(screen.getByLabelText('Weekly hours'), {
      target: { value: '2.5' },
    });

    fireEvent.click(screen.getByRole('button', { name: 'Create volunteer job' }));

    await waitFor(() => expect(createOrganisationJob).toHaveBeenCalledTimes(1));
    const [, payload] = createOrganisationJob.mock.calls[0];
    expect(payload).toMatchObject({
      requestorContact: 'poster@help.org',
      title: 'Weekend meals',
      hoursPerWeek: 2.5,
      taskDefinition: null,
      endUtc: null,
      status: 'Open',
    });
    expect(typeof payload.startUtc).toBe('string');
    expect(payload.startUtc.length).toBeGreaterThan(10);
  });
});
