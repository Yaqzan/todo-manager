import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ApiError } from '../api/client';
import { TodoForm } from '../components/TodoForm';

describe('TodoForm', () => {
  it('rejects an empty title client-side without calling onSubmit', async () => {
    const onSubmit = vi.fn();
    render(<TodoForm submitLabel="Add task" onSubmit={onSubmit} />);

    await userEvent.click(screen.getByRole('button', { name: 'Add task' }));

    expect(screen.getByText('Title is required.')).toBeInTheDocument();
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it('submits trimmed values and resets the fields', async () => {
    const onSubmit = vi.fn().mockResolvedValue(undefined);
    render(<TodoForm submitLabel="Add task" onSubmit={onSubmit} />);

    const titleInput = screen.getByLabelText('Title');
    await userEvent.type(titleInput, '  Buy milk  ');
    await userEvent.selectOptions(screen.getByLabelText('Priority'), 'high');
    await userEvent.click(screen.getByRole('button', { name: 'Add task' }));

    expect(onSubmit).toHaveBeenCalledWith({
      title: 'Buy milk',
      description: null,
      status: 'pending',
      priority: 'high',
      dueDate: null,
    });
    expect(titleInput).toHaveValue('');
  });

  it('surfaces server-side validation errors under the field', async () => {
    const onSubmit = vi
      .fn()
      .mockRejectedValue(
        new ApiError(400, 'One or more validation errors occurred.', {
          title: ['The Title field is required.'],
        }),
      );
    render(<TodoForm submitLabel="Add task" onSubmit={onSubmit} />);

    await userEvent.type(screen.getByLabelText('Title'), 'anything');
    await userEvent.click(screen.getByRole('button', { name: 'Add task' }));

    expect(await screen.findByText('The Title field is required.')).toBeInTheDocument();
  });
});
