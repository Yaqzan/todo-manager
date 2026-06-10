import { useState } from 'react';
import { FilterBar, SORT_OPTIONS } from './components/FilterBar';
import { Pagination } from './components/Pagination';
import { TodoCard } from './components/TodoCard';
import { TodoForm } from './components/TodoForm';
import { useDebounce } from './hooks/useDebounce';
import {
  useCreateTodo,
  useDeleteTodo,
  useTodoList,
  useToggleTodo,
  useUpdateTodo,
} from './hooks/useTodos';
import type { Todo, TodoListParams, TodoStatus } from './types';

const PAGE_SIZE = 10;

export default function App() {
  const [statusFilter, setStatusFilter] = useState<TodoStatus | 'all'>('all');
  const [search, setSearch] = useState('');
  const [sort, setSort] = useState(SORT_OPTIONS[0].value);
  const [page, setPage] = useState(1);
  const [editingId, setEditingId] = useState<string | null>(null);

  const debouncedSearch = useDebounce(search.trim());
  const sortOption = SORT_OPTIONS.find((o) => o.value === sort) ?? SORT_OPTIONS[0];

  const params: TodoListParams = {
    status: statusFilter === 'all' ? undefined : statusFilter,
    search: debouncedSearch === '' ? undefined : debouncedSearch,
    sortBy: sortOption.sortBy,
    sortDir: sortOption.sortDir,
    page,
    pageSize: PAGE_SIZE,
  };

  const list = useTodoList(params);
  const create = useCreateTodo();
  const update = useUpdateTodo();
  const remove = useDeleteTodo();
  const toggle = useToggleTodo(params);

  const filtersActive = statusFilter !== 'all' || debouncedSearch !== '';

  function changeFilter<T>(setter: (value: T) => void) {
    return (value: T) => {
      setter(value);
      setPage(1); // every filter change restarts from the first page
    };
  }

  function handleToggle(todo: Todo) {
    toggle.mutate({
      todo,
      status: todo.status === 'completed' ? 'pending' : 'completed',
    });
  }

  return (
    <div className="app">
      <header className="app__header">
        <h1>Tasks</h1>
        <p className="app__subtitle">A small to-do manager — .NET API + React frontend.</p>
      </header>

      <section className="app__create" aria-label="Add a task">
        <TodoForm
          submitLabel="Add task"
          onSubmit={(input) => create.mutateAsync(input)}
        />
      </section>

      <FilterBar
        status={statusFilter}
        onStatusChange={changeFilter(setStatusFilter)}
        search={search}
        onSearchChange={changeFilter(setSearch)}
        sort={sort}
        onSortChange={changeFilter(setSort)}
      />

      <main aria-label="Task list">
        {list.isPending ? (
          <div className="todo-list" aria-busy="true">
            {[0, 1, 2].map((i) => (
              <div key={i} className="skeleton-card" />
            ))}
          </div>
        ) : list.isError ? (
          <div className="error-banner" role="alert">
            <p>Couldn't load tasks: {list.error.message}</p>
            <button type="button" className="btn btn--small" onClick={() => list.refetch()}>
              Try again
            </button>
          </div>
        ) : list.data.items.length === 0 ? (
          <div className="empty-state">
            {filtersActive ? (
              <p>No tasks match your filters.</p>
            ) : (
              <p>Nothing here yet — add your first task above.</p>
            )}
          </div>
        ) : (
          <>
            {remove.isError && (
              <p className="error-banner" role="alert">
                Couldn't delete the task — please try again.
              </p>
            )}
            <div className={`todo-list${list.isFetching ? ' todo-list--refreshing' : ''}`}>
              {list.data.items.map((todo) =>
                editingId === todo.id ? (
                  <TodoForm
                    key={todo.id}
                    initial={todo}
                    submitLabel="Save"
                    onCancel={() => setEditingId(null)}
                    onSubmit={async (input) => {
                      await update.mutateAsync({ id: todo.id, input });
                      setEditingId(null);
                    }}
                  />
                ) : (
                  <TodoCard
                    key={todo.id}
                    todo={todo}
                    onToggle={handleToggle}
                    onEdit={(t) => setEditingId(t.id)}
                    onDelete={(id) => remove.mutate(id)}
                  />
                ),
              )}
            </div>
            <div className="app__footer">
              <span className="app__count">
                {list.data.totalCount} task{list.data.totalCount === 1 ? '' : 's'}
              </span>
              <Pagination
                page={list.data.page}
                totalPages={list.data.totalPages}
                onPageChange={setPage}
              />
            </div>
          </>
        )}
      </main>
    </div>
  );
}
