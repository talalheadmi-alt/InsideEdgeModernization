import { ParamMap, Params } from '@angular/router';
import { SetupListQuery, SetupTableSchema } from '../../../core/setup/setup.models';

export const PAGE_SIZE_OPTIONS = [10, 25, 50, 100];
export const DEFAULT_PAGE_SIZE = 25;

/**
 * What the list shows, kept in the page URL (?page=2&size=50&q=abc&sort=-name&inactive=0). Like the legacy grids, the
 * list shows active and inactive rows; inactive=0 hides the inactive ones.
 */
export interface SetupListState {
  page: number;
  pageSize: number;
  search: string;
  sortBy: string | null;
  desc: boolean;
  showInactive: boolean;
}

export function readListState(params: ParamMap, schema: SetupTableSchema): SetupListState {
  const page = Number(params.get('page'));
  const size = Number(params.get('size'));
  const sort = params.get('sort') ?? '';
  const desc = sort.startsWith('-');
  const sortName = desc ? sort.substring(1) : sort;
  const sortable = schema.fields.some((field) => field.name === sortName && field.sortable);

  return {
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZE_OPTIONS.includes(size) ? size : DEFAULT_PAGE_SIZE,
    search: (params.get('q') ?? '').slice(0, 200),
    sortBy: sortable ? sortName : null,
    desc: sortable && desc,
    showInactive: !schema.hasActiveFlag || params.get('inactive') !== '0',
  };
}

/** Query parameters for the page URL; defaults are left out so URLs stay short. */
export function toQueryParams(state: SetupListState): Params {
  return {
    page: state.page > 1 ? state.page : null,
    size: state.pageSize !== DEFAULT_PAGE_SIZE ? state.pageSize : null,
    q: state.search || null,
    sort: state.sortBy ? (state.desc ? '-' : '') + state.sortBy : null,
    inactive: state.showInactive ? null : '0',
  };
}

/** The API query. Inactive rows are hidden unless asked for. */
export function toApiQuery(state: SetupListState, schema: SetupTableSchema): SetupListQuery {
  return {
    page: state.page,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sortBy ?? undefined,
    desc: state.sortBy ? state.desc : undefined,
    activeOnly: schema.hasActiveFlag && !state.showInactive ? true : undefined,
  };
}
