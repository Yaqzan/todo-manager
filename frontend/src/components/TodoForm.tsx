import { useState, type FormEvent } from 'react';
import { ApiError } from '../api/client';
import type { Todo, TodoInput, TodoPriority, TodoStatus } from '../types';

interface TodoFormProps {
  /** When set, the form edits this todo (status field appears); otherwise it creates. */
  initial?: Todo;
  submitLabel: string;
  onSubmit: (input: TodoInput) => Promise<unknown>;
  onCancel?: () => void;
}

export function TodoForm({ initial, submitLabel, onSubmit, onCancel }: TodoFormProps) {
  const isEdit = initial !== undefined;

  const [title, setTitle] = useState(initial?.title ?? '');
  const [description, setDescription] = useState(initial?.description ?? '');
  const [priority, setPriority] = useState<TodoPriority>(initial?.priority ?? 'medium');
  const [status, setStatus] = useState<TodoStatus>(initial?.status ?? 'pending');
  const [dueDate, setDueDate] = useState(initial?.dueDate ?? '');

  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();

    const trimmedTitle = title.trim();
    if (!trimmedTitle) {
      // Client-side mirror of the server's [Required] rule for instant feedback;
      // the server remains the authority.
      setFieldErrors({ title: ['Title is required.'] });
      return;
    }

    setFieldErrors({});
    setFormError(null);
    setBusy(true);

    try {
      await onSubmit({
        title: trimmedTitle,
        description: description.trim() === '' ? null : description.trim(),
        status,
        priority,
        dueDate: dueDate === '' ? null : dueDate,
      });

      if (!isEdit) {
        setTitle('');
        setDescription('');
        setPriority('medium');
        setDueDate('');
      }
    } catch (error) {
      if (error instanceof ApiError) {
        setFieldErrors(error.fieldErrors);
        if (Object.keys(error.fieldErrors).length === 0) {
          setFormError(error.message);
        }
      } else {
        setFormError('Something went wrong. Please try again.');
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className={`todo-form${isEdit ? ' todo-form--edit' : ''}`} onSubmit={handleSubmit}>
      <div className="todo-form__row">
        <div className="todo-form__field todo-form__field--grow">
          <label htmlFor={fieldId('title')}>Title</label>
          <input
            id={fieldId('title')}
            type="text"
            value={title}
            maxLength={200}
            placeholder="What needs doing?"
            onChange={(e) => setTitle(e.target.value)}
          />
          <FieldError messages={fieldErrors.title} />
        </div>
      </div>

      <div className="todo-form__row">
        <div className="todo-form__field todo-form__field--grow">
          <label htmlFor={fieldId('description')}>Description (optional)</label>
          <textarea
            id={fieldId('description')}
            value={description}
            maxLength={2000}
            rows={2}
            placeholder="Any details worth remembering"
            onChange={(e) => setDescription(e.target.value)}
          />
          <FieldError messages={fieldErrors.description} />
        </div>
      </div>

      <div className="todo-form__row">
        <div className="todo-form__field">
          <label htmlFor={fieldId('priority')}>Priority</label>
          <select
            id={fieldId('priority')}
            value={priority}
            onChange={(e) => setPriority(e.target.value as TodoPriority)}
          >
            <option value="low">Low</option>
            <option value="medium">Medium</option>
            <option value="high">High</option>
          </select>
        </div>

        {isEdit && (
          <div className="todo-form__field">
            <label htmlFor={fieldId('status')}>Status</label>
            <select
              id={fieldId('status')}
              value={status}
              onChange={(e) => setStatus(e.target.value as TodoStatus)}
            >
              <option value="pending">Pending</option>
              <option value="inProgress">In progress</option>
              <option value="completed">Completed</option>
            </select>
          </div>
        )}

        <div className="todo-form__field">
          <label htmlFor={fieldId('dueDate')}>Due date</label>
          <input
            id={fieldId('dueDate')}
            type="date"
            value={dueDate}
            onChange={(e) => setDueDate(e.target.value)}
          />
          <FieldError messages={fieldErrors.dueDate} />
        </div>

        <div className="todo-form__actions">
          {onCancel && (
            <button type="button" className="btn" onClick={onCancel}>
              Cancel
            </button>
          )}
          <button type="submit" className="btn btn--primary" disabled={busy}>
            {busy ? 'Saving…' : submitLabel}
          </button>
        </div>
      </div>

      {formError && (
        <p className="todo-form__error" role="alert">
          {formError}
        </p>
      )}
    </form>
  );

  // Unique ids let one create form and several edit forms coexist on the page.
  function fieldId(name: string) {
    return `${isEdit ? `edit-${initial.id}` : 'create'}-${name}`;
  }
}

function FieldError({ messages }: { messages?: string[] }) {
  if (!messages || messages.length === 0) {
    return null;
  }
  return (
    <p className="todo-form__field-error" role="alert">
      {messages[0]}
    </p>
  );
}
