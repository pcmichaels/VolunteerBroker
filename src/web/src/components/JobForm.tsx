import { useState, type FormEvent } from 'react';
import type { CreateOrganisationJobPayload } from '../api/types';

type ScopeMode = 'hours' | 'task';

export interface JobFormValue {
  requestorName: string;
  requestorContact: string;
  legacyServiceRequestId: string;
  title: string;
  description: string;
  scopeMode: ScopeMode;
  hoursPerWeek: number;
  taskDefinition: string;
  startLocal: string;
  endLocal: string;
}

const initialValue: JobFormValue = {
  requestorName: '',
  requestorContact: '',
  legacyServiceRequestId: '',
  title: '',
  description: '',
  scopeMode: 'hours',
  hoursPerWeek: 2,
  taskDefinition: '',
  startLocal: '',
  endLocal: '',
};

function toIsoOrNull(datetimeLocal: string): string | null {
  const trimmed = datetimeLocal.trim();
  if (!trimmed) {
    return null;
  }
  const d = new Date(trimmed);
  if (Number.isNaN(d.getTime())) {
    return null;
  }
  return d.toISOString();
}

function jobFormToPayload(form: JobFormValue): CreateOrganisationJobPayload | { error: string } {
  const startUtc = toIsoOrNull(form.startLocal);
  if (!startUtc) {
    return { error: 'Start date and time are required.' };
  }

  const endUtc = toIsoOrNull(form.endLocal);
  if (form.endLocal.trim() && !endUtc) {
    return { error: 'End date and time are invalid.' };
  }

  let legacyServiceRequestId: string | null = null;
  if (form.legacyServiceRequestId.trim()) {
    const g = form.legacyServiceRequestId.trim();
    if (!/^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i.test(g)) {
      return { error: 'Legacy service request id must be a valid GUID.' };
    }
    legacyServiceRequestId = g;
  }

  const hoursPerWeek = form.scopeMode === 'hours' ? form.hoursPerWeek : null;
  const taskDefinition =
    form.scopeMode === 'task' ? (form.taskDefinition.trim() || null) : null;

  return {
    requestorName: form.requestorName.trim(),
    requestorContact: form.requestorContact.trim(),
    legacyServiceRequestId,
    title: form.title.trim(),
    description: form.description.trim(),
    hoursPerWeek,
    taskDefinition,
    startUtc,
    endUtc,
    status: 'Open',
  };
}

interface JobFormProps {
  submitLabel: string;
  onSubmit: (value: CreateOrganisationJobPayload) => Promise<void>;
}

export function JobForm({ submitLabel, onSubmit }: JobFormProps) {
  const [form, setForm] = useState<JobFormValue>(initialValue);
  const [submitting, setSubmitting] = useState(false);
  const [localError, setLocalError] = useState<string | null>(null);

  const updateField = <T extends keyof JobFormValue>(key: T, value: JobFormValue[T]) => {
    setForm((current) => ({ ...current, [key]: value }));
  };

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setLocalError(null);
    const payload = jobFormToPayload(form);
    if ('error' in payload) {
      setLocalError(payload.error);
      return;
    }
    setSubmitting(true);
    try {
      await onSubmit(payload);
      setForm(initialValue);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <form onSubmit={handleSubmit} className="stack">
      {localError ? (
        <p>
          <span className="badge err">Form</span> {localError}
        </p>
      ) : null}

      <label className="field">
        <span>Requestor name (optional)</span>
        <input
          value={form.requestorName}
          onChange={(e) => updateField('requestorName', e.target.value)}
          placeholder="Defaults to organisation name if empty"
        />
      </label>

      <label className="field">
        <span>Requestor contact</span>
        <input
          value={form.requestorContact}
          onChange={(e) => updateField('requestorContact', e.target.value)}
          required
        />
      </label>

      <label className="field">
        <span>Legacy service request id (optional)</span>
        <input
          value={form.legacyServiceRequestId}
          onChange={(e) => updateField('legacyServiceRequestId', e.target.value)}
          placeholder="GUID linking to an existing service request"
        />
      </label>

      <label className="field">
        <span>Job title</span>
        <input value={form.title} onChange={(e) => updateField('title', e.target.value)} required />
      </label>

      <label className="field">
        <span>Job description</span>
        <textarea
          value={form.description}
          onChange={(e) => updateField('description', e.target.value)}
          rows={3}
        />
      </label>

      <fieldset className="stack">
        <legend>Scope</legend>
        <label className="checkbox">
          <input
            type="radio"
            name="scopeMode"
            checked={form.scopeMode === 'hours'}
            onChange={() => updateField('scopeMode', 'hours')}
          />
          <span>Hours per week</span>
        </label>
        <label className="checkbox">
          <input
            type="radio"
            name="scopeMode"
            checked={form.scopeMode === 'task'}
            onChange={() => updateField('scopeMode', 'task')}
          />
          <span>Task definition</span>
        </label>
      </fieldset>

      {form.scopeMode === 'hours' ? (
        <label className="field">
          <span>Weekly hours</span>
          <input
            type="number"
            min={0.5}
            step={0.5}
            value={form.hoursPerWeek}
            onChange={(e) => updateField('hoursPerWeek', Number.parseFloat(e.target.value) || 0)}
            required
          />
        </label>
      ) : (
        <label className="field">
          <span>Task definition</span>
          <textarea
            value={form.taskDefinition}
            onChange={(e) => updateField('taskDefinition', e.target.value)}
            rows={4}
            required
          />
        </label>
      )}

      <label className="field">
        <span>Start (local)</span>
        <input
          type="datetime-local"
          value={form.startLocal}
          onChange={(e) => updateField('startLocal', e.target.value)}
          required
        />
      </label>

      <label className="field">
        <span>End (local, optional)</span>
        <input
          type="datetime-local"
          value={form.endLocal}
          onChange={(e) => updateField('endLocal', e.target.value)}
        />
      </label>

      <button type="submit" disabled={submitting}>
        {submitting ? 'Saving...' : submitLabel}
      </button>
    </form>
  );
}
