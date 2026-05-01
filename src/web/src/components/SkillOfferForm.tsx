import { useState, type FormEvent } from 'react';
import type { SkillOfferPayload } from '../api/types';

const initialValue: SkillOfferPayload = {
  serviceType: '',
  hoursAvailablePerWeek: 1,
  notes: '',
  isActive: true,
};

interface SkillOfferFormProps {
  initial?: SkillOfferPayload;
  submitLabel: string;
  onSubmit: (value: SkillOfferPayload) => Promise<void>;
}

export function SkillOfferForm({ initial, submitLabel, onSubmit }: SkillOfferFormProps) {
  const [form, setForm] = useState<SkillOfferPayload>(initial ?? initialValue);
  const [submitting, setSubmitting] = useState(false);

  const updateField = <T extends keyof SkillOfferPayload>(key: T, value: SkillOfferPayload[T]) => {
    setForm((current) => ({ ...current, [key]: value }));
  };

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setSubmitting(true);
    try {
      await onSubmit(form);
      if (!initial) {
        setForm(initialValue);
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <form onSubmit={handleSubmit} className="stack">
      <label className="field">
        <span>Service type</span>
        <input
          value={form.serviceType}
          onChange={(e) => updateField('serviceType', e.target.value)}
          required
        />
      </label>

      <label className="field">
        <span>Hours available/week</span>
        <input
          type="number"
          min={0.5}
          step={0.5}
          value={form.hoursAvailablePerWeek}
          onChange={(e) =>
            updateField('hoursAvailablePerWeek', Number.parseFloat(e.target.value) || 0)
          }
          required
        />
      </label>

      <label className="field">
        <span>Notes</span>
        <textarea
          value={form.notes}
          onChange={(e) => updateField('notes', e.target.value)}
          rows={3}
        />
      </label>

      <label className="checkbox">
        <input
          type="checkbox"
          checked={form.isActive}
          onChange={(e) => updateField('isActive', e.target.checked)}
        />
        <span>Offer is active</span>
      </label>

      <button type="submit" disabled={submitting}>
        {submitting ? 'Saving...' : submitLabel}
      </button>
    </form>
  );
}
