// Wire types mirroring the API contracts (backend/TodoApi/Contracts).
// Enums arrive as camelCase strings — see AddJsonOptions in Program.cs.

export type TodoStatus = 'pending' | 'inProgress' | 'completed';
export type TodoPriority = 'low' | 'medium' | 'high';
export type TodoSortField = 'createdAt' | 'dueDate' | 'priority' | 'title';
export type SortDirection = 'asc' | 'desc';

export interface Todo {
  id: string;
  title: string;
  description: string | null;
  status: TodoStatus;
  priority: TodoPriority;
  /** ISO calendar date ("2026-06-15") — no time component. */
  dueDate: string | null;
  completedAt: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

/** Shared body shape for POST (create) and PUT (full update). */
export interface TodoInput {
  title: string;
  description: string | null;
  status: TodoStatus;
  priority: TodoPriority;
  dueDate: string | null;
}

export interface TodoListParams {
  status?: TodoStatus;
  search?: string;
  sortBy?: TodoSortField;
  sortDir?: SortDirection;
  page?: number;
  pageSize?: number;
}
