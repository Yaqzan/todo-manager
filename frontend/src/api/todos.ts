import type { Paged, Todo, TodoInput, TodoListParams } from '../types';
import { http } from './client';

export function listTodos(params: TodoListParams = {}): Promise<Paged<Todo>> {
  const query = new URLSearchParams();
  if (params.status) query.set('status', params.status);
  if (params.search) query.set('search', params.search);
  if (params.sortBy) query.set('sortBy', params.sortBy);
  if (params.sortDir) query.set('sortDir', params.sortDir);
  if (params.page) query.set('page', String(params.page));
  if (params.pageSize) query.set('pageSize', String(params.pageSize));

  const qs = query.toString();
  return http.get(`/api/todos${qs ? `?${qs}` : ''}`);
}

export function getTodo(id: string): Promise<Todo> {
  return http.get(`/api/todos/${id}`);
}

export function createTodo(input: TodoInput): Promise<Todo> {
  return http.post('/api/todos', input);
}

export function updateTodo(id: string, input: TodoInput): Promise<Todo> {
  return http.put(`/api/todos/${id}`, input);
}

export function deleteTodo(id: string): Promise<void> {
  return http.delete(`/api/todos/${id}`);
}
