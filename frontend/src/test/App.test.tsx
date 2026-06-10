import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import App from '../App';
import { listTodos } from '../api/todos';
import { makePage, makeTodo } from './helpers';

vi.mock('../api/todos', () => ({
  listTodos: vi.fn(),
  getTodo: vi.fn(),
  createTodo: vi.fn(),
  updateTodo: vi.fn(),
  deleteTodo: vi.fn(),
}));

const mockedListTodos = vi.mocked(listTodos);

function renderApp() {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });
  return render(
    <QueryClientProvider client={queryClient}>
      <App />
    </QueryClientProvider>,
  );
}

describe('App', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('renders todos returned by the API', async () => {
    mockedListTodos.mockResolvedValue(
      makePage([makeTodo({ title: 'First task' }), makeTodo({ title: 'Second task' })]),
    );

    renderApp();

    expect(await screen.findByText('First task')).toBeInTheDocument();
    expect(screen.getByText('Second task')).toBeInTheDocument();
    expect(screen.getByText('2 tasks')).toBeInTheDocument();
  });

  it('shows the empty state when there are no todos', async () => {
    mockedListTodos.mockResolvedValue(makePage([]));

    renderApp();

    expect(await screen.findByText(/Nothing here yet/)).toBeInTheDocument();
  });

  it('requests a filtered list when a status tab is selected', async () => {
    mockedListTodos.mockResolvedValue(makePage([makeTodo()]));

    renderApp();
    await screen.findByText('Sample task');

    await userEvent.click(screen.getByRole('button', { name: 'Completed' }));

    await waitFor(() =>
      expect(mockedListTodos).toHaveBeenCalledWith(
        expect.objectContaining({ status: 'completed', page: 1 }),
      ),
    );
  });

  it('shows an error banner with retry when the API is unreachable', async () => {
    mockedListTodos.mockRejectedValue(new Error('network down'));

    renderApp();

    expect(await screen.findByText(/Couldn't load tasks/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument();
  });
});
