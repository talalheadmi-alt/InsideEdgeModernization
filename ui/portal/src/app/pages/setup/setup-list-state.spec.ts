import { convertToParamMap } from '@angular/router';
import { makeSchema } from '../../testing/setup-testing';
import { SetupListState, readListState, toApiQuery, toQueryParams } from './setup-list-state';

describe('setup list state', () => {
  const schema = makeSchema();
  const defaults: SetupListState = { page: 1, pageSize: 25, search: '', sortBy: null, desc: false, showInactive: false };

  it('reads the URL', () => {
    expect(readListState(convertToParamMap({ page: '3', size: '50', q: 'uni', sort: '-countryDesc', inactive: '1' }), schema)).toEqual({
      page: 3,
      pageSize: 50,
      search: 'uni',
      sortBy: 'countryDesc',
      desc: true,
      showInactive: true,
    });
  });

  it('ignores invalid values', () => {
    expect(readListState(convertToParamMap({ page: '-1', size: '7', sort: '-unknown', inactive: 'yes' }), schema)).toEqual(defaults);
    expect(readListState(convertToParamMap({ page: '2.5' }), schema).page).toBe(1);
    expect(readListState(convertToParamMap({ q: 'x'.repeat(300) }), schema).search.length).toBe(200);
  });

  it('shows inactive rows only for tables with an active flag', () => {
    expect(readListState(convertToParamMap({ inactive: '1' }), makeSchema({ hasActiveFlag: false })).showInactive).toBeFalse();
  });

  it('leaves the defaults out of the URL', () => {
    expect(toQueryParams(defaults)).toEqual({ page: null, size: null, q: null, sort: null, inactive: null });
    expect(toQueryParams({ page: 2, pageSize: 10, search: 'x', sortBy: 'countryDesc', desc: true, showInactive: true })).toEqual({
      page: 2,
      size: 10,
      q: 'x',
      sort: '-countryDesc',
      inactive: '1',
    });
  });

  it('hides inactive rows in the API query unless asked', () => {
    expect(toApiQuery(defaults, schema)).toEqual({
      page: 1,
      pageSize: 25,
      search: undefined,
      sortBy: undefined,
      desc: undefined,
      activeOnly: true,
    });
    expect(toApiQuery({ ...defaults, showInactive: true }, schema).activeOnly).toBeUndefined();
    expect(toApiQuery(defaults, makeSchema({ hasActiveFlag: false })).activeOnly).toBeUndefined();
    expect(toApiQuery({ ...defaults, sortBy: 'countryDesc', desc: true }, schema)).toEqual(jasmine.objectContaining({ sortBy: 'countryDesc', desc: true }));
  });
});
