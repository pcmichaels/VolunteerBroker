import { useState } from 'react';
import { apiClient, extractValidationErrors } from '../../api/client';
import { RequestForm } from '../../components/RequestForm';

export function RequestOnBehalfPage() {
  const [error, setError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const handleSubmit = async (payload: {
    requesterName: string;
    requesterContact: string;
    beneficiaryName: string;
    serviceType: string;
    description: string;
    hoursRequestedPerWeek: number;
  }) => {
    setError(null);
    setSuccessMessage(null);
    try {
      await apiClient.createRequest({
        organisationId: null,
        ...payload,
      });
      setSuccessMessage('On-behalf-of request submitted.');
    } catch (err: unknown) {
      const validation = extractValidationErrors(err);
      if (validation.length > 0) {
        setError(validation.join(' '));
      } else if (err instanceof Error) {
        setError(err.message);
      } else {
        setError('Unable to submit request.');
      }
    }
  };

  return (
    <section className="page">
      <h1>Request on behalf of someone</h1>
      <p className="lede">
        Submit a service request where requester and beneficiary are tracked separately.
      </p>
      <div className="panel">
        <RequestForm submitLabel="Submit request" onSubmit={handleSubmit} />
      </div>
      {successMessage ? (
        <div className="panel">
          <p>
            <span className="badge ok">Saved</span> {successMessage}
          </p>
        </div>
      ) : null}
      {error ? (
        <div className="panel">
          <p>
            <span className="badge err">Validation</span> {error}
          </p>
        </div>
      ) : null}
    </section>
  );
}
