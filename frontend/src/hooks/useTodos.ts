import {
  keepPreviousData,
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query';
import { createTodo, deleteTodo, listTodos, updateTodo } from '../api/todos';
import type { Paged, Todo, TodoInput, TodoListParams, TodoStatus } from '../types';

/** Hierarchical query keys: invalidating `all` refreshes every cached page/filter combination. */
export const todoKeys = {
  all: ['todos'] as const,
  list: (params: TodoListParams) => [...todoKeys.all, 'list', params] as const,
};

export function useTodoList(params: TodoListParams) {
  return useQuery({
    queryKey: todoKeys.list(params),
    queryFn: () => listTodos(params),
    // Keep showing the previous page while the next one loads — no layout flash
    // when paginating or changing filters.
    placeholderData: keepPreviousData,
  });
}

export function useCreateTodo() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (input: TodoInput) => createTodo(input),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: todoKeys.all }),
  });
}

export function useUpdateTodo() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, input }: { id: string; input: TodoInput }) => updateTodo(id, input),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: todoKeys.all }),
  });
}

export function useDeleteTodo() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => deleteTodo(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: todoKeys.all }),
  });
}

/**
 * Optimistic status toggle: the checkbox flips instantly, the PUT happens in the
 * background, and the change is rolled back if the server rejects it.
 */
export function useToggleTodo(params: TodoListParams) {
  const queryClient = useQueryClient();
  const listKey = todoKeys.list(params);

  return useMutation({
    mutationFn: ({ todo, status }: { todo: Todo; status: TodoStatus }) =>
      updateTodo(todo.id, {
        title: todo.title,
        description: todo.description,
        status,
        priority: todo.priority,
        dueDate: todo.dueDate,
      }),
    onMutate: async ({ todo, status }) => {
      // Cancel in-flight refetches so they don't overwrite our optimistic write.
      await queryClient.cancelQueries({ queryKey: listKey });
      const previous = queryClient.getQueryData<Paged<Todo>>(listKey);

      queryClient.setQueryData<Paged<Todo>>(listKey, (old) =>
        old === undefined
          ? old
          : {
              ...old,
              items: old.items.map((t) =>
                t.id === todo.id
                  ? {
                      ...t,
                      status,
                      completedAt: status === 'completed' ? new Date().toISOString() : null,
                    }
                  : t,
              ),
            },
      );

      return { previous };
    },
    onError: (_error, _variables, context) => {
      if (context?.previous !== undefined) {
        queryClient.setQueryData(listKey, context.previous);
      }
    },
    // Success or failure, reconcile with the server's view of the world.
    onSettled: () => queryClient.invalidateQueries({ queryKey: todoKeys.all }),
  });
}
