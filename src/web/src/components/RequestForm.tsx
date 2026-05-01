import { useState, type FormEvent } from 'react';
import type { CreateServiceRequestPayload } from '../api/types';

type RequestFormValue = Omit<CreateServiceRequestPayload, 'organisationId'>;

const initialValue: RequestFormValue = {
  requesterName: '',
  requesterContact: '',
  beneficiaryName: '',
  serviceType: '',
  description: '',
  hoursRequestedPerWeek: 1,
};

interface RequestFormProps {
  submitLabel: string;
  onSubmit: (value: RequestFormValue) => Promise<void>;
}

export function RequestForm({ submitLabel, onSubmit }: RequestFormProps) {
  const [form, setForm] = useState<RequestFormValue>(initialValue);
  const [submitting, setSubmitting] = useState(false);

  const updateField = <T extends keyof RequestFormValue>(key: T, value: RequestFormValue[T]) => {
    setForm((current) => ({ ...current, [key]: value }));
  };

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setSubmitting(true);
    try {
      await onSubmit(form);
      setForm(initialValue);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <form onSubmit={handleSubmit} className="stack">
      <label className="field">
        <span>Requester name</span>
        <input
          value={form.requesterName}
          onChange={(e) => updateField('requesterName', e.target.value)}
          required
        />
      </label>

      <label className="field">
        <span>Requester contact</span>
        <input
          value={form.requesterContact}
          onChange={(e) => updateField('requesterContact', e.target.value)}
          required
        />
      </label>

      <label className="field">
        <span>Beneficiary name</span>
        <input
          value={form.beneficiaryName}
          onChange={(e) => updateField('beneficiaryName', e.target.value)}
          required
        />
      </label>

      <label className="field">
        <span>Service type</span>
        <input
          value={form.serviceType}
          onChange={(e) => updateField('serviceType', e.target.value)}
          required
        />
      </label>

      <label className="field">
        <span>Description</span>
        <textarea
          value={form.description}
          onChange={(e) => updateField('description', e.target.value)}
          rows={3}
        />
      </label>

      <label className="field">
        <span>Hours requested/week</span>
        <input
          type="number"
          min={0.5}
          step={0.5}
          value={form.hoursRequestedPerWeek}
          onChange={(e) =>
            updateField('hoursRequestedPerWeek', Number.parseFloat(e.target.value) || 0)
          }
          required
        />
      </label>

      <button type="submit" disabled={submitting}>
        {submitting ? 'Saving...' : submitLabel}
      </button>
    </form>
  );
}
