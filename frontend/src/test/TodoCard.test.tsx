import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { TodoCard } from '../components/TodoCard';
import { makeTodo } from './helpers';

const noop = { onToggle: vi.fn(), onEdit: vi.fn(), onDelete: vi.fn() };

describe('TodoCard', () => {
  it('renders title, status and priority badges', () => {
    const todo = makeTodo({ title: 'Review PR', status: 'inProgress', priority: 'high' });
    render(<TodoCard todo={todo} {...noop} />);

    expect(screen.getByText('Review PR')).toBeInTheDocument();
    expect(screen.getByText('In progress')).toBeInTheDocument();
    expect(screen.getByText('High')).toBeInTheDocument();
    expect(screen.getByRole('checkbox')).not.toBeChecked();
  });

  it('marks overdue tasks', () => {
    const todo = makeTodo({ dueDate: '2020-01-01' });
    render(<TodoCard todo={todo} {...noop} />);

    expect(screen.getByText(/Overdue/)).toBeInTheDocument();
  });

  it('checks the checkbox for completed todos and calls onToggle on click', async () => {
    const onToggle = vi.fn();
    const todo = makeTodo({ status: 'completed', completedAt: '2026-06-05T12:00:00Z' });
    render(<TodoCard todo={todo} {...noop} onToggle={onToggle} />);

    const checkbox = screen.getByRole('checkbox');
    expect(checkbox).toBeChecked();

    await userEvent.click(checkbox);
    expect(onToggle).toHaveBeenCalledWith(todo);
  });

  it('requires a second click to confirm deletion', async () => {
    const onDelete = vi.fn();
    const todo = makeTodo({ title: 'Risky delete' });
    render(<TodoCard todo={todo} {...noop} onDelete={onDelete} />);

    await userEvent.click(screen.getByRole('button', { name: 'Delete "Risky delete"' }));
    expect(onDelete).not.toHaveBeenCalled();

    await userEvent.click(screen.getByRole('button', { name: 'Delete?' }));
    expect(onDelete).toHaveBeenCalledWith(todo.id);
  });
});
