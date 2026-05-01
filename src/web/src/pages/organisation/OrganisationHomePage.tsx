import { useState, type FormEvent } from 'react';
import { ApiError, apiClient, extractValidationErrors } from '../../api/client';
import { formatDate, formatHours } from '../../api/format';
import { RequestForm } from '../../components/RequestForm';
import { JobForm } from '../../components/JobForm';
import type {
  CreateOrganisationJobPayload,
  Job,
  OrganisationDashboardView,
  RequestHourReportItem,
} from '../../api/types';

export function OrganisationHomePage() {
  const [organisationId, setOrganisationId] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [dashboard, setDashboard] = useState<OrganisationDashboardView | null>(null);
  const [organisationJobs, setOrganisationJobs] = useState<Job[]>([]);
  const [requestReport, setRequestReport] = useState<RequestHourReportItem[]>([]);
  const [matchDraftByRequest, setMatchDraftByRequest] = useState<Record<string, string>>({});

  const loadDashboard = async (id: string) => {
    setLoading(true);
    setError(null);
    setFormError(null);
    setSuccessMessage(null);
    try {
      const [data, report, jobs] = await Promise.all([
        apiClient.getOrganisationDashboard(id),
        apiClient.getOrganisationRequestHourReport(id),
        apiClient.listOrganisationJobs(id),
      ]);
      setDashboard(data);
      setRequestReport(report);
      setOrganisationJobs(jobs);
    } catch (err: unknown) {
      if (err instanceof ApiError && err.status === 404) {
        setError('Organisation was not found for that id.');
      } else if (err instanceof Error) {
        setError(err.message);
      } else {
        setError('Failed to load organisation.');
      }
      setDashboard(null);
      setRequestReport([]);
      setOrganisationJobs([]);
    } finally {
      setLoading(false);
    }
  };

  const handleCreateJob = async (payload: CreateOrganisationJobPayload) => {
    setFormError(null);
    setSuccessMessage(null);
    if (!dashboard) {
      return;
    }
    try {
      await apiClient.createOrganisationJob(dashboard.organisation.id, payload);
      setSuccessMessage('Volunteer job created.');
      await loadDashboard(dashboard.organisation.id);
    } catch (err: unknown) {
      const validation = extractValidationErrors(err);
      if (validation.length > 0) {
        setFormError(validation.join(' '));
      } else if (err instanceof Error) {
        setFormError(err.message);
      } else {
        setFormError('Unable to create volunteer job.');
      }
    }
  };

  const formatJobScope = (job: Job): string => {
    if (job.hoursPerWeek != null) {
      return `${formatHours(job.hoursPerWeek)} / week`;
    }
    if (job.taskDefinition) {
      return job.taskDefinition.length > 80 ? `${job.taskDefinition.slice(0, 77)}...` : job.taskDefinition;
    }
    return '-';
  };

  const handleLookup = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!organisationId.trim()) {
      return;
    }
    await loadDashboard(organisationId.trim());
  };

  const handleCreateRequest = async (payload: {
    requesterName: string;
    requesterContact: string;
    beneficiaryName: string;
    serviceType: string;
    description: string;
    hoursRequestedPerWeek: number;
  }) => {
    setFormError(null);
    setSuccessMessage(null);
    if (!dashboard) {
      return;
    }
    try {
      await apiClient.createOrganisationRequest(dashboard.organisation.id, payload);
      setSuccessMessage('Service request created.');
      await loadDashboard(dashboard.organisation.id);
    } catch (err: unknown) {
      const validation = extractValidationErrors(err);
      if (validation.length > 0) {
        setFormError(validation.join(' '));
      } else if (err instanceof Error) {
        setFormError(err.message);
      } else {
        setFormError('Unable to create service request.');
      }
    }
  };

  const handleCreateMatch = async (serviceRequestId: string) => {
    if (!dashboard) {
      return;
    }

    const skillOfferId = (matchDraftByRequest[serviceRequestId] ?? '').trim();
    if (!skillOfferId) {
      setFormError('Provide a skill offer id to create a match.');
      return;
    }

    setFormError(null);
    setSuccessMessage(null);
    try {
      await apiClient.createRequestMatch(serviceRequestId, skillOfferId, dashboard.organisation.id);
      setSuccessMessage('Request matched to skill offer.');
      await loadDashboard(dashboard.organisation.id);
    } catch (err: unknown) {
      if (err instanceof Error) {
        setFormError(err.message);
      } else {
        setFormError('Unable to create request match.');
      }
    }
  };

  return (
    <section className="page page-wide">
      <h1>Organisation dashboard</h1>
      <p className="lede">
        Load an organisation account, manage volunteer jobs, review legacy service requests, and match
        offers where applicable.
      </p>

      <div className="panel">
        <h2>Lookup organisation</h2>
        <form onSubmit={handleLookup} className="row">
          <input
            value={organisationId}
            onChange={(event) => setOrganisationId(event.target.value)}
            placeholder="Organisation id (GUID)"
            required
          />
          <button type="submit" disabled={loading}>
            {loading ? 'Loading...' : 'Load dashboard'}
          </button>
        </form>
      </div>

      {error ? (
        <div className="panel">
          <p>
            <span className="badge err">Error</span> {error}
          </p>
        </div>
      ) : null}

      {dashboard ? (
        <>
          <div className="panel">
            <h2>{dashboard.organisation.name}</h2>
            <p className="muted">
              {dashboard.organisation.contactEmail} - {dashboard.organisation.contactPhone}
            </p>
            <p>Service area: {dashboard.organisation.serviceArea}</p>
          </div>

          <div className="panel">
            <h2>Create volunteer job</h2>
            <p className="muted">
              Post a dated role as hours per week <strong>or</strong> a task definition (exactly one).
              Organisation requests still use the form below.
            </p>
            <JobForm submitLabel="Create volunteer job" onSubmit={handleCreateJob} />
          </div>

          <div className="panel">
            <h2>Volunteer jobs</h2>
            {organisationJobs.length === 0 ? (
              <p className="muted">No volunteer jobs yet.</p>
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Title</th>
                      <th>Status</th>
                      <th>Dates</th>
                      <th>Scope</th>
                      <th>Requestor contact</th>
                    </tr>
                  </thead>
                  <tbody>
                    {organisationJobs.map((job) => (
                      <tr key={job.id}>
                        <td>
                          <strong>{job.title}</strong>
                          <div className="muted">{job.description || '-'}</div>
                        </td>
                        <td>{job.status}</td>
                        <td>
                          {formatDate(job.startUtc)}
                          {job.endUtc ? ` – ${formatDate(job.endUtc)}` : ' – Open-ended'}
                        </td>
                        <td>{formatJobScope(job)}</td>
                        <td>{job.requestorContact}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          <div className="panel">
            <h2>Add service request</h2>
            <RequestForm submitLabel="Create request" onSubmit={handleCreateRequest} />
            {successMessage ? (
              <p>
                <span className="badge ok">Saved</span> {successMessage}
              </p>
            ) : null}
          </div>

          <div className="panel">
            <h2>Request hour transparency</h2>
            {requestReport.length === 0 ? (
              <p className="muted">No request hour report available yet.</p>
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Service</th>
                      <th>Beneficiary</th>
                      <th>Requested</th>
                      <th>Offered</th>
                      <th>Delivered</th>
                      <th>Matches</th>
                    </tr>
                  </thead>
                  <tbody>
                    {requestReport.map((item) => (
                      <tr key={item.serviceRequestId}>
                        <td>{item.serviceType}</td>
                        <td>{item.beneficiaryName}</td>
                        <td>{formatHours(item.requestedHours)}</td>
                        <td>{formatHours(item.offeredHours)}</td>
                        <td>{formatHours(item.deliveredHours)}</td>
                        <td>{item.matchCount}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          <div className="panel">
            <h2>Requests</h2>
            {dashboard.requests.length === 0 ? (
              <p className="muted">No requests yet.</p>
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Service</th>
                      <th>Beneficiary</th>
                      <th>Requester</th>
                      <th>Hours/week</th>
                      <th>Status</th>
                      <th>Created</th>
                      <th>Match workflow</th>
                    </tr>
                  </thead>
                  <tbody>
                    {dashboard.requests.map((request) => (
                      <tr key={request.id}>
                        <td>
                          <strong>{request.serviceType}</strong>
                          <div className="muted">{request.description || '-'}</div>
                        </td>
                        <td>{request.beneficiaryName}</td>
                        <td>{request.requesterName}</td>
                        <td>{formatHours(request.hoursRequestedPerWeek)}</td>
                        <td>{request.status}</td>
                        <td>{formatDate(request.createdUtc)}</td>
                        <td>
                          <div className="stack">
                            <input
                              value={matchDraftByRequest[request.id] ?? ''}
                              onChange={(event) =>
                                setMatchDraftByRequest((current) => ({
                                  ...current,
                                  [request.id]: event.target.value,
                                }))
                              }
                              placeholder="Skill offer id"
                            />
                            <button type="button" onClick={() => void handleCreateMatch(request.id)}>
                              Create match
                            </button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </>
      ) : null}

      {formError ? (
        <div className="panel">
          <p>
            <span className="badge err">Validation</span> {formError}
          </p>
        </div>
      ) : null}
    </section>
  );
}
