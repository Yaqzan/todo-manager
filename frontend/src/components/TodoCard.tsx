import { useState } from 'react';
import type { Todo, TodoPriority, TodoStatus } from '../types';

const STATUS_LABELS: Record<TodoStatus, string> = {
  pending: 'Pending',
  inProgress: 'In progress',
  completed: 'Completed',
};

const PRIORITY_LABELS: Record<TodoPriority, string> = {
  low: 'Low',
  medium: 'Medium',
  high: 'High',
};

interface TodoCardProps {
  todo: Todo;
  onToggle: (todo: Todo) => void;
  onEdit: (todo: Todo) => void;
  onDelete: (id: string) => void;
}

export function TodoCard({ todo, onToggle, onEdit, onDelete }: TodoCardProps) {
  // Two-step inline delete instead of window.confirm: keyboard-accessible and testable.
  const [confirmingDelete, setConfirmingDelete] = useState(false);

  const completed = todo.status === 'completed';
  const overdue = !completed && todo.dueDate !== null && todo.dueDate < todayISO();

  return (
    <article className={`todo-card${completed ? ' todo-card--completed' : ''}`}>
      <input
        type="checkbox"
        className="todo-card__check"
        checked={completed}
        aria-label={`Mark "${todo.title}" as ${completed ? 'pending' : 'completed'}`}
        onChange={() => onToggle(todo)}
      />

      <div className="todo-card__body">
        <div className="todo-card__heading">
          <span className="todo-card__title">{todo.title}</span>
          <span className={`badge badge--status-${todo.status}`}>{STATUS_LABELS[todo.status]}</span>
          <span className={`badge badge--priority-${todo.priority}`}>
            {PRIORITY_LABELS[todo.priority]}
          </span>
        </div>

        {todo.description && <p className="todo-card__description">{todo.description}</p>}

        <div className="todo-card__meta">
          {todo.dueDate && (
            <span className={`todo-card__due${overdue ? ' todo-card__due--overdue' : ''}`}>
              {overdue ? 'Overdue · ' : 'Due '}
              {formatDate(todo.dueDate)}
            </span>
          )}
          {completed && todo.completedAt && (
            <span className="todo-card__completed-at">
              Completed {formatDateTime(todo.completedAt)}
            </span>
          )}
        </div>
      </div>

      <div className="todo-card__actions">
        {confirmingDelete ? (
          <>
            <button
              type="button"
              className="btn btn--danger btn--small"
              onClick={() => onDelete(todo.id)}
            >
              Delete?
            </button>
            <button
              type="button"
              className="btn btn--small"
              onClick={() => setConfirmingDelete(false)}
            >
              Keep
            </button>
          </>
        ) : (
          <>
            <button type="button" className="btn btn--small" onClick={() => onEdit(todo)}>
              Edit
            </button>
            <button
              type="button"
              className="btn btn--small"
              aria-label={`Delete "${todo.title}"`}
              onClick={() => setConfirmingDelete(true)}
            >
              Delete
            </button>
          </>
        )}
      </div>
    </article>
  );
}

/** Local calendar date as YYYY-MM-DD — comparable to the API's dueDate strings. */
function todayISO(): string {
  const now = new Date();
  const month = String(now.getMonth() + 1).padStart(2, '0');
  const day = String(now.getDate()).padStart(2, '0');
  return `${now.getFullYear()}-${month}-${day}`;
}

function formatDate(isoDate: string): string {
  // Append T00:00:00 so the bare date is parsed in the local zone, not UTC.
  return new Intl.DateTimeFormat(undefined, { month: 'short', day: 'numeric' }).format(
    new Date(`${isoDate}T00:00:00`),
  );
}

function formatDateTime(iso: string): string {
  return new Intl.DateTimeFormat(undefined, {
    month: 'short',
    day: 'numeric',
    hour: 'numeric',
    minute: '2-digit',
  }).format(new Date(iso));
}
