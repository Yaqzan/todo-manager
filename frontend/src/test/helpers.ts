import type { Paged, Todo } from '../types';

export function makeTodo(overrides: Partial<Todo> = {}): Todo {
  return {
    id: crypto.randomUUID(),
    title: 'Sample task',
    description: null,
    status: 'pending',
    priority: 'medium',
    dueDate: null,
    completedAt: null,
    createdAt: '2026-06-01T10:00:00Z',
    updatedAt: '2026-06-01T10:00:00Z',
    ...overrides,
  };
}

export function makePage(items: Todo[], overrides: Partial<Paged<Todo>> = {}): Paged<Todo> {
  return {
    items,
    page: 1,
    pageSize: 10,
    totalCount: items.length,
    totalPages: Math.max(1, Math.ceil(items.length / 10)),
    ...overrides,
  };
}
