import { useMemo, useState, type FormEvent } from 'react';
import { ApiError, apiClient, extractValidationErrors } from '../../api/client';
import { formatDate, formatHours } from '../../api/format';
import { SkillOfferForm } from '../../components/SkillOfferForm';
import type {
  Job,
  RequestHourReportItem,
  SkillOffer,
  SkillOfferPayload,
  VolunteerAccountView,
  VolunteerCompletedJobSummary,
} from '../../api/types';

function jobScopeSummary(job: Job): string {
  if (job.hoursPerWeek != null) {
    return `${formatHours(job.hoursPerWeek)} / week`;
  }
  if (job.taskDefinition) {
    const snippet =
      job.taskDefinition.length > 120 ? `${job.taskDefinition.slice(0, 117)}...` : job.taskDefinition;
    return snippet;
  }
  return '-';
}

export function VolunteerHomePage() {
  const [volunteerId, setVolunteerId] = useState('');
  const [account, setAccount] = useState<VolunteerAccountView | null>(null);
  const [requestReport, setRequestReport] = useState<RequestHourReportItem[]>([]);
  const [matchCount, setMatchCount] = useState(0);
  const [availableJobs, setAvailableJobs] = useState<Job[]>([]);
  const [completedJobs, setCompletedJobs] = useState<VolunteerCompletedJobSummary[]>([]);
  const [electedJobIds, setElectedJobIds] = useState<Record<string, true>>({});
  const [partialJobId, setPartialJobId] = useState<string | null>(null);
  const [partialHours, setPartialHours] = useState('');
  const [partialScope, setPartialScope] = useState('');
  const [jobActionError, setJobActionError] = useState<string | null>(null);
  const [jobSuccess, setJobSuccess] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [editingOfferId, setEditingOfferId] = useState<string | null>(null);

  const editingOffer = useMemo(
    () => account?.activeOffers.find((offer) => offer.id === editingOfferId) ?? null,
    [account?.activeOffers, editingOfferId],
  );

  const loadAccount = async (id: string) => {
    setLoading(true);
    setError(null);
    setFormError(null);
    setJobActionError(null);
    setJobSuccess(null);
    setPartialJobId(null);
    setElectedJobIds({});
    try {
      const [data, report, matches, jobs, done] = await Promise.all([
        apiClient.getVolunteerAccount(id),
        apiClient.getVolunteerRequestHourReport(id),
        apiClient.listVolunteerMatches(id),
        apiClient.listAvailableJobs(),
        apiClient.listVolunteerCompletedJobs(id),
      ]);
      setAccount(data);
      setRequestReport(report);
      setMatchCount(matches.length);
      setAvailableJobs(jobs);
      setCompletedJobs(done);
    } catch (err: unknown) {
      if (err instanceof ApiError && err.status === 404) {
        setError('Volunteer account was not found for that id.');
      } else if (err instanceof Error) {
        setError(err.message);
      } else {
        setError('Failed to load volunteer account.');
      }
      setAccount(null);
      setRequestReport([]);
      setMatchCount(0);
      setAvailableJobs([]);
      setCompletedJobs([]);
    } finally {
      setLoading(false);
    }
  };

  const refreshJobLists = async (volunteerIdForCompleted: string) => {
    try {
      const [jobs, done] = await Promise.all([
        apiClient.listAvailableJobs(),
        apiClient.listVolunteerCompletedJobs(volunteerIdForCompleted),
      ]);
      setAvailableJobs(jobs);
      setCompletedJobs(done);
    } catch (err: unknown) {
      setJobActionError(err instanceof Error ? err.message : 'Unable to refresh job lists.');
    }
  };

  const handleElectWhole = async (jobId: string) => {
    if (!account) {
      return;
    }
    setJobActionError(null);
    setJobSuccess(null);
    try {
      await apiClient.createJobElection(jobId, account.volunteer.id, {
        electionType: 'Whole',
        committedHoursPerWeek: null,
        committedTaskScope: null,
      });
      setElectedJobIds((current) => ({ ...current, [jobId]: true }));
      setJobSuccess('You elected this job (whole).');
      await refreshJobLists(account.volunteer.id);
    } catch (err: unknown) {
      const validation = extractValidationErrors(err);
      if (validation.length > 0) {
        setJobActionError(validation.join(' '));
      } else if (err instanceof Error) {
        setJobActionError(err.message);
      } else {
        setJobActionError('Unable to record election.');
      }
    }
  };

  const handleElectPartial = async (jobId: string) => {
    if (!account) {
      return;
    }
    const hours =
      partialHours.trim() === '' ? null : Number.parseFloat(partialHours);
    const scope = partialScope.trim();
    if (
      (hours === null || Number.isNaN(hours) || hours <= 0) &&
      scope === ''
    ) {
      setJobActionError('Partial election needs committed hours and/or task scope.');
      return;
    }

    setJobActionError(null);
    setJobSuccess(null);
    try {
      await apiClient.createJobElection(jobId, account.volunteer.id, {
        electionType: 'Partial',
        committedHoursPerWeek:
          hours !== null && !Number.isNaN(hours) && hours > 0 ? hours : null,
        committedTaskScope: scope === '' ? null : scope,
      });
      setElectedJobIds((current) => ({ ...current, [jobId]: true }));
      setPartialJobId(null);
      setPartialHours('');
      setPartialScope('');
      setJobSuccess('You elected this job (partial).');
      await refreshJobLists(account.volunteer.id);
    } catch (err: unknown) {
      const validation = extractValidationErrors(err);
      if (validation.length > 0) {
        setJobActionError(validation.join(' '));
      } else if (err instanceof Error) {
        setJobActionError(err.message);
      } else {
        setJobActionError('Unable to record election.');
      }
    }
  };

  const handleLookup = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!volunteerId.trim()) {
      return;
    }
    await loadAccount(volunteerId.trim());
  };

  const handleCreateOffer = async (payload: SkillOfferPayload) => {
    setFormError(null);
    if (!account) {
      return;
    }
    try {
      await apiClient.createSkillOffer(account.volunteer.id, payload);
      await loadAccount(account.volunteer.id);
    } catch (err: unknown) {
      const validation = extractValidationErrors(err);
      if (validation.length > 0) {
        setFormError(validation.join(' '));
      } else if (err instanceof Error) {
        setFormError(err.message);
      } else {
        setFormError('Unable to create skill offer.');
      }
    }
  };

  const handleUpdateOffer = async (offer: SkillOffer, payload: SkillOfferPayload) => {
    setFormError(null);
    try {
      await apiClient.updateSkillOffer(offer.id, offer.volunteerId, payload);
      setEditingOfferId(null);
      await loadAccount(offer.volunteerId);
    } catch (err: unknown) {
      const validation = extractValidationErrors(err);
      if (validation.length > 0) {
        setFormError(validation.join(' '));
      } else if (err instanceof Error) {
        setFormError(err.message);
      } else {
        setFormError('Unable to update skill offer.');
      }
    }
  };

  return (
    <section className="page page-wide">
      <h1>Volunteer account</h1>
      <p className="lede">
        Load a volunteer account to browse open jobs, see jobs completed to date, review matching and
        hours transparency, and manage skill offers.
      </p>

      <div className="panel">
        <h2>Lookup account</h2>
        <form onSubmit={handleLookup} className="row">
          <input
            value={volunteerId}
            onChange={(event) => setVolunteerId(event.target.value)}
            placeholder="Volunteer id (GUID)"
            required
          />
          <button type="submit" disabled={loading}>
            {loading ? 'Loading...' : 'Load account'}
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

      {account ? (
        <>
          <div className="panel">
            <h2>{account.volunteer.displayName}</h2>
            <p className="muted">
              {account.volunteer.email} - {account.volunteer.phone}
            </p>
            <p>Home location: {account.volunteer.homeLocation}</p>
            <p>Total contributed: {formatHours(account.totalContributedHours)}</p>
            <p>Total matches: {matchCount}</p>
          </div>

          <div className="panel">
            <h2>Jobs completed</h2>
            <p className="muted">
              Voluntary jobs marked completed for your commitments (cross-organisation).
            </p>
            {completedJobs.length === 0 ? (
              <p className="muted">No completed jobs recorded yet.</p>
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Job</th>
                      <th>Requestor</th>
                      <th>Election</th>
                      <th>Commitment</th>
                      <th>Completed</th>
                    </tr>
                  </thead>
                  <tbody>
                    {completedJobs.map((row) => (
                      <tr key={`${row.jobId}-${row.completedUtc}`}>
                        <td>{row.title}</td>
                        <td>{row.requestorName}</td>
                        <td>{row.electionType}</td>
                        <td>
                          {[
                            row.committedHoursPerWeek != null
                              ? formatHours(row.committedHoursPerWeek)
                              : null,
                            row.committedTaskScope?.trim() ? row.committedTaskScope.trim() : null,
                          ]
                            .filter(Boolean)
                            .join(' · ') || '-'}
                        </td>
                        <td>{formatDate(row.completedUtc)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          <div className="panel">
            <h2>Available jobs</h2>
            <p className="muted">
              Open roles from organisations. Elect whole or partial; partial requires hours and/or a
              scope note.
            </p>
            {jobSuccess ? (
              <p>
                <span className="badge ok">Jobs</span> {jobSuccess}
              </p>
            ) : null}
            {jobActionError ? (
              <p>
                <span className="badge err">Jobs</span> {jobActionError}
              </p>
            ) : null}
            {availableJobs.length === 0 ? (
              <p className="muted">No open jobs right now.</p>
            ) : (
              <div className="stack">
                {availableJobs.map((job) => (
                  <article className="card" key={job.id}>
                    <div className="row row-space">
                      <strong>{job.title}</strong>
                      <span className="badge">{job.status}</span>
                    </div>
                    <p className="muted">
                      Requestor: {job.requestorName} · {job.requestorContact}
                    </p>
                    <p>{jobScopeSummary(job)}</p>
                    <p className="muted">
                      {formatDate(job.startUtc)}
                      {job.endUtc ? ` – ${formatDate(job.endUtc)}` : ' – Open-ended'}
                    </p>
                    {job.description ? <p>{job.description}</p> : null}
                    <div className="row">
                      <button
                        type="button"
                        disabled={Boolean(electedJobIds[job.id])}
                        onClick={() => void handleElectWhole(job.id)}
                      >
                        Elect whole
                      </button>
                      <button
                        type="button"
                        disabled={Boolean(electedJobIds[job.id])}
                        onClick={() =>
                          setPartialJobId((current) => (current === job.id ? null : job.id))
                        }
                      >
                        {partialJobId === job.id ? 'Hide partial form' : 'Elect partial'}
                      </button>
                    </div>
                    {partialJobId === job.id ? (
                      <div className="stack">
                        <label className="field">
                          <span>Committed hours/week (optional)</span>
                          <input
                            type="number"
                            min={0.5}
                            step={0.5}
                            value={partialHours}
                            onChange={(e) => setPartialHours(e.target.value)}
                          />
                        </label>
                        <label className="field">
                          <span>Task scope (optional)</span>
                          <textarea
                            rows={2}
                            value={partialScope}
                            onChange={(e) => setPartialScope(e.target.value)}
                          />
                        </label>
                        <button
                          type="button"
                          disabled={Boolean(electedJobIds[job.id])}
                          onClick={() => void handleElectPartial(job.id)}
                        >
                          Submit partial election
                        </button>
                      </div>
                    ) : null}
                  </article>
                ))}
              </div>
            )}
          </div>

          <div className="panel">
            <h2>Hour transparency by matched request</h2>
            {requestReport.length === 0 ? (
              <p className="muted">No matched request hour report yet.</p>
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
            <h2>Activity locations</h2>
            {account.activityLocations.length === 0 ? (
              <p className="muted">No tracked locations yet.</p>
            ) : (
              <ul>
                {account.activityLocations.map((location) => (
                  <li key={location}>{location}</li>
                ))}
              </ul>
            )}
          </div>

          <div className="panel">
            <h2>Volunteering history</h2>
            {account.activityHistory.length === 0 ? (
              <p className="muted">No delivered activity recorded.</p>
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Date</th>
                      <th>Location</th>
                      <th>Hours</th>
                      <th>Notes</th>
                    </tr>
                  </thead>
                  <tbody>
                    {account.activityHistory.map((activity) => (
                      <tr key={activity.id}>
                        <td>{formatDate(activity.activityDateUtc)}</td>
                        <td>{activity.location}</td>
                        <td>{formatHours(activity.hoursDelivered)}</td>
                        <td>{activity.notes || '-'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          <div className="panel">
            <h2>Create skill offer</h2>
            <SkillOfferForm submitLabel="Create offer" onSubmit={handleCreateOffer} />
          </div>

          <div className="panel">
            <h2>Active skill offers</h2>
            {account.activeOffers.length === 0 ? (
              <p className="muted">No active offers found.</p>
            ) : (
              <div className="stack">
                {account.activeOffers.map((offer) => (
                  <article className="card" key={offer.id}>
                    <div className="row row-space">
                      <strong>{offer.serviceType}</strong>
                      <button type="button" onClick={() => setEditingOfferId(offer.id)}>
                        Edit
                      </button>
                    </div>
                    <p>
                      {formatHours(offer.hoursAvailablePerWeek)} / week -{' '}
                      {offer.isActive ? 'Active' : 'Inactive'}
                    </p>
                    <p className="muted">Updated {formatDate(offer.updatedUtc)}</p>
                    <p>{offer.notes || 'No notes'}</p>
                  </article>
                ))}
              </div>
            )}
          </div>

          {editingOffer ? (
            <div className="panel">
              <h2>Edit offer</h2>
              <SkillOfferForm
                initial={{
                  serviceType: editingOffer.serviceType,
                  hoursAvailablePerWeek: editingOffer.hoursAvailablePerWeek,
                  notes: editingOffer.notes,
                  isActive: editingOffer.isActive,
                }}
                submitLabel="Update offer"
                onSubmit={(payload) => handleUpdateOffer(editingOffer, payload)}
              />
            </div>
          ) : null}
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
