import type { SortDirection, TodoSortField, TodoStatus } from '../types';

export interface SortOption {
  value: string;
  label: string;
  sortBy: TodoSortField;
  sortDir: SortDirection;
}

// One combined control beats separate field/direction dropdowns for four options.
export const SORT_OPTIONS: SortOption[] = [
  { value: 'createdAt:desc', label: 'Newest first', sortBy: 'createdAt', sortDir: 'desc' },
  { value: 'dueDate:asc', label: 'Due soonest', sortBy: 'dueDate', sortDir: 'asc' },
  { value: 'priority:desc', label: 'Highest priority', sortBy: 'priority', sortDir: 'desc' },
  { value: 'title:asc', label: 'Title A–Z', sortBy: 'title', sortDir: 'asc' },
];

const STATUS_TABS: { value: TodoStatus | 'all'; label: string }[] = [
  { value: 'all', label: 'All' },
  { value: 'pending', label: 'Pending' },
  { value: 'inProgress', label: 'In progress' },
  { value: 'completed', label: 'Completed' },
];

interface FilterBarProps {
  status: TodoStatus | 'all';
  onStatusChange: (status: TodoStatus | 'all') => void;
  search: string;
  onSearchChange: (search: string) => void;
  sort: string;
  onSortChange: (sort: string) => void;
}

export function FilterBar({
  status,
  onStatusChange,
  search,
  onSearchChange,
  sort,
  onSortChange,
}: FilterBarProps) {
  return (
    <div className="filter-bar">
      <div className="filter-tabs" role="group" aria-label="Filter by status">
        {STATUS_TABS.map((tab) => (
          <button
            key={tab.value}
            type="button"
            className={`filter-tab${status === tab.value ? ' filter-tab--active' : ''}`}
            aria-pressed={status === tab.value}
            onClick={() => onStatusChange(tab.value)}
          >
            {tab.label}
          </button>
        ))}
      </div>

      <div className="filter-controls">
        <input
          type="search"
          className="filter-search"
          placeholder="Search tasks…"
          aria-label="Search tasks"
          value={search}
          onChange={(e) => onSearchChange(e.target.value)}
        />
        <select
          className="filter-sort"
          aria-label="Sort tasks"
          value={sort}
          onChange={(e) => onSortChange(e.target.value)}
        >
          {SORT_OPTIONS.map((option) => (
            <option key={option.value} value={option.value}>
              {option.label}
            </option>
          ))}
        </select>
      </div>
    </div>
  );
}
