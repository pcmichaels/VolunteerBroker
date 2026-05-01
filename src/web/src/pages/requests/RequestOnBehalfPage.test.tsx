import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { RequestOnBehalfPage } from './RequestOnBehalfPage';

const createRequest = vi.fn();

vi.mock('../../api/client', () => ({
  apiClient: {
    createRequest: (...args: unknown[]) => createRequest(...args),
  },
  extractValidationErrors: () => [],
}));

describe('RequestOnBehalfPage', () => {
  beforeEach(() => {
    createRequest.mockReset();
  });

  it('submits requester and beneficiary details', async () => {
    createRequest.mockResolvedValueOnce({ id: 'req-1' });
    render(<RequestOnBehalfPage />);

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
      target: { value: 'Shopping support' },
    });
    fireEvent.change(screen.getByLabelText('Description'), {
      target: { value: 'Weekly groceries help' },
    });
    fireEvent.change(screen.getByLabelText('Hours requested/week'), {
      target: { value: '2.5' },
    });

    fireEvent.click(screen.getByRole('button', { name: 'Submit request' }));

    await waitFor(() => expect(createRequest).toHaveBeenCalledTimes(1));
    expect(createRequest).toHaveBeenCalledWith({
      organisationId: null,
      requesterName: 'Sam Carter',
      requesterContact: 'sam@example.test',
      beneficiaryName: 'Eva Carter',
      serviceType: 'Shopping support',
      description: 'Weekly groceries help',
      hoursRequestedPerWeek: 2.5,
    });
    expect(screen.getByText(/On-behalf-of request submitted/i)).toBeInTheDocument();
  });
});
