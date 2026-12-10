import {
  assignOptionsFor,
  buildFilter,
  cleanZipInput,
  exportFileName,
  formatZip,
  normalizeZip,
  selectedCaption,
  selectionError,
  selectionKey,
  technicianIdOf,
  toCsv,
  unassignedColumnsFor,
  unassignedFilterError,
  valueCaption,
} from './zip-code-assignment.rules';

describe('zip code assignment rules', () => {
  it('lists the legacy assignment options of each country', () => {
    expect(assignOptionsFor('US').map((o) => o.label)).toEqual(['By State', 'By Area Code', 'By County', 'By City', 'By ZipCode Block']);
    expect(assignOptionsFor('CA').map((o) => o.label)).toEqual(['By Province', 'By Area Code', 'By Municipality', 'By ZipCode Block']);
  });

  it('uses the legacy captions of the lists', () => {
    expect(valueCaption('city', 'US')).toBe('City');
    expect(valueCaption('city', 'CA')).toBe('Municipality');
    expect(selectedCaption('state', 'US')).toBe('Selected States');
    expect(selectedCaption('state', 'CA')).toBe('Selected Province');
    expect(selectedCaption('areaCode', 'US')).toBe('Selected Area Code');
  });

  it('asks for the legacy selection of each option (8030)', () => {
    expect(selectionError({ country: 'US', option: 'state', states: [] })).toBe('Please select State.');
    expect(selectionError({ country: 'CA', option: 'state' })).toBe('Please select Province.');
    expect(selectionError({ country: 'US', option: 'areaCode', states: ['TX'], areaCodes: [] })).toBe('Please select Area Code.');
    expect(selectionError({ country: 'US', option: 'county', states: ['TX'] })).toBe('Please select County.');
    expect(selectionError({ country: 'CA', option: 'city', states: ['ON'], cities: [] })).toBe('Please select Municipality.');
    expect(selectionError({ country: 'US', option: 'city', states: ['TX'], cities: ['DALLAS'] })).toBeNull();
  });

  it('checks a zip code block: required (837), the mask and From not after Thru for USA only (838)', () => {
    expect(selectionError({ country: 'US', option: 'zipCodeBlock', zipFrom: '', zipThru: '75099' })).toBe('Zipcode From is required.');
    expect(selectionError({ country: 'US', option: 'zipCodeBlock', zipFrom: '75001', zipThru: ' ' })).toBe('Zipcode Thru is required.');
    expect(selectionError({ country: 'US', option: 'zipCodeBlock', zipFrom: '7500', zipThru: '75099' })).toBe('Zipcode From must match the zip code format 00000-9999.');
    expect(selectionError({ country: 'US', option: 'zipCodeBlock', zipFrom: '75099', zipThru: '75001' })).toBe('Zipcode From cannot be greater than Zipcode Thru.');
    expect(selectionError({ country: 'CA', option: 'zipCodeBlock', zipFrom: 'M5V 3L9', zipThru: 'A0A 1A0' })).toBeNull();
    expect(selectionError({ country: 'CA', option: 'zipCodeBlock', zipFrom: 'M5V 3L', zipThru: 'A0A 1A0' })).toBe('Zipcode From must match the zip code format L0L 0L0.');
  });

  it('builds the filter of the option only, with zip codes without separators', () => {
    expect(buildFilter('US', 'areaCode', ['TX'], ['214', '972'], 'x', 'y')).toEqual({ country: 'US', option: 'areaCode', states: ['TX'], areaCodes: ['214', '972'] });
    expect(buildFilter('CA', 'zipCodeBlock', ['ON'], ['TORONTO'], 'm5v 3l9', 'M5V-3L9')).toEqual({ country: 'CA', option: 'zipCodeBlock', zipFrom: 'M5V3L9', zipThru: 'M5V3L9' });
    expect(buildFilter('US', 'state', ['TX', 'OK'], [], '', '')).toEqual({ country: 'US', option: 'state', states: ['TX', 'OK'] });
  });

  it('cleans and formats the zip code boxes like the legacy masked boxes', () => {
    expect(cleanZipInput('75a00-1x2345', 'US')).toBe('7500-12345');
    expect(cleanZipInput('m5v-3l9!', 'CA')).toBe('M5V3L9');
    expect(formatZip('750011234', 'US')).toBe('75001-1234');
    expect(formatZip('M5V3L9', 'CA')).toBe('M5V 3L9');
    expect(formatZip('M5V', 'CA')).toBe('M5V');
    expect(normalizeZip(' 75001-1234 ')).toBe('750011234');
  });

  it('keys a ticked row by zip code, state, fips and employee', () => {
    expect(selectionKey({ zip: '75001 ', state: 'TX', fips: '48113', employeeId: 9 })).toBe('75001|TX|48113|9');
    expect(selectionKey({ zip: 'M5V3L9', state: 'ON' })).toBe('M5V3L9|ON||');
  });

  it('reads the employee id of a technician label', () => {
    expect(technicianIdOf('10154 - DOE, JOHN')).toBe(10154);
    expect(technicianIdOf(' 77 ')).toBe(77);
    expect(technicianIdOf('DOE')).toBeNull();
  });

  it('checks the Unassigned Zip Code filter', () => {
    expect(unassignedColumnsFor('US').map((o) => o.label)).toEqual(['All Column', 'ZipCode', 'Zone', 'Fips', 'State', 'Area Code']);
    expect(unassignedColumnsFor('CA').map((o) => o.label)).toEqual(['All Column', 'ZipCode', 'Province', 'City', 'Area Code']);
    expect(unassignedFilterError('', '', '')).toBe('Column is required.');
    expect(unassignedFilterError('all', '', '')).toBeNull();
    expect(unassignedFilterError('state', '', 'TX')).toBe('Operator is required.');
    expect(unassignedFilterError('state', 'eq', ' ')).toBe('Value is required.');
    expect(unassignedFilterError('zone', 'eq', '1a')).toBe('Zone must be a whole number.');
    expect(unassignedFilterError('zone', 'ge', '4')).toBeNull();
  });

  it('writes the export as CSV with the legacy file name', () => {
    expect(toCsv(['Zip Code', 'State'], [['75001', 'TX'], ['7"5', null]])).toBe('Zip Code,State\r\n75001,TX\r\n"7""5",');
    expect(exportFileName(new Date(2026, 11, 9, 14, 5, 7))).toBe('Unassign_ZipCode_12-09-2026-02-05-07.csv');
  });
});
