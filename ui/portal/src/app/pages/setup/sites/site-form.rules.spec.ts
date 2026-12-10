import {
  CODE_CHARACTERS_MESSAGE,
  ZIP_DIGITS_MESSAGE,
  cityFor,
  cleanSearchValue,
  cleanZip,
  hasCodeInvalidCharacters,
  isZipLookupCountry,
  normalizeIncidentEmails,
  phoneMaskOf,
  searchError,
  stateFor,
  zipShapeError,
} from './site-form.rules';
import { SITE_SEARCH_OPTIONS, SiteCountryLookup, SiteSearchMode } from './sites.models';

const US: SiteCountryLookup = { countryCode: 'US', countryName: 'UNITED STATES', zipMask: '00000-9999', phoneMask: '(000) 000-0000', usTerritoryInd: 'Y' };
const PR: SiteCountryLookup = { countryCode: 'PR', countryName: 'PUERTO RICO', zipMask: '00000-9999', phoneMask: '(000) 000-0000', usTerritoryInd: 'Y' };
const CA: SiteCountryLookup = { countryCode: 'CA', countryName: 'CANADA', zipMask: 'L0L 0L0', phoneMask: '(000) 000-0000', usTerritoryInd: 'N' };
const GB: SiteCountryLookup = { countryCode: 'GB', countryName: 'UNITED KINGDOM', zipMask: 'CCCCCCCCC', phoneMask: '9999999999999999999', usTerritoryInd: 'N' };

function option(mode: SiteSearchMode) {
  return SITE_SEARCH_OPTIONS.find((o) => o.value === mode)!;
}

describe('site form rules', () => {
  it('looks the zip up for the United States, its territories and Canada only (legacy AddressControl)', () => {
    expect([US, PR, CA, GB].map(isZipLookupCountry)).toEqual([true, true, true, false]);
  });

  it('checks the zip of the country (legacy messages 8032 and 1094)', () => {
    expect(cleanZip(' 92618-1234 ')).toBe('926181234');
    expect(zipShapeError('92618', US)).toBeNull();
    expect(zipShapeError('92618-1234', US)).toBeNull();
    expect(zipShapeError('926181', US)).toBe(ZIP_DIGITS_MESSAGE);
    expect(zipShapeError('00736', PR)).toBeNull();
    expect(zipShapeError('9261', US)).toBe('Enter a valid zip code. The format for this country is 00000-9999.');
    expect(zipShapeError('m5v 3l9', CA)).toBeNull();
    expect(zipShapeError('12345', CA)).toBe('Enter a valid zip code. The format for this country is L0L 0L0.');
    expect(zipShapeError('SW1A 1AA', GB)).toBeNull();
    expect(zipShapeError('1234567890', GB)).toBe('Zip Code can have at most 9 characters.');
    expect(zipShapeError('', US)).toBeNull();
  });

  it('uses the country phone mask or the legacy default', () => {
    expect(phoneMaskOf(US)).toBe('(000) 000-0000');
    expect(phoneMaskOf({ countryCode: 'XX', countryName: 'X' })).toBe('####################');
  });

  it('picks the city and state of a zip lookup', () => {
    const cities = [
      { city: 'EMPIRE STATE', state: 'NY', preferred: false },
      { city: 'NEW YORK', state: 'NY', preferred: true },
    ];
    expect(cityFor(cities, 'new york')?.city).toBe('NEW YORK');
    expect(cityFor(cities, 'BROOKLYN')).toBeUndefined();
    expect(cityFor([{ city: 'IRVINE', state: 'CA', preferred: false }], '')?.city).toBe('IRVINE');
    expect(stateFor(cities)).toBe('NY');
  });

  it('keeps the incident e-mails as the legacy box shows them', () => {
    expect(normalizeIncidentEmails('a@b.com,c@d.com , ,e@f.com g@h.com,')).toBe('a@b.com, c@d.com, e@f.com, g@h.com');
    expect(normalizeIncidentEmails(' , ')).toBeNull();
    expect(normalizeIncidentEmails(null)).toBeNull();
  });

  it('refuses the characters of the legacy Store # and Site Code boxes', () => {
    expect(hasCodeInvalidCharacters('S-12.A_B 7')).toBeFalse();
    expect(hasCodeInvalidCharacters('12/3')).toBeTrue();
    expect(hasCodeInvalidCharacters('A@B')).toBeTrue();
    expect(CODE_CHARACTERS_MESSAGE).toContain('letters, digits');
  });

  it('cleans the search value like the legacy search box', () => {
    expect(cleanSearchValue(option('siteId'), ' 64a5 ')).toBe('645');
    expect(cleanSearchValue(option('sitePhone'), '(949) 55')).toBe('94955');
    expect(cleanSearchValue(option('siteZip'), '926-18')).toBe('92618');
    expect(cleanSearchValue(option('siteName'), ' burl ')).toBe('BURL');
    expect(cleanSearchValue(option('assignedClient'), ' 19-ATTS386-BOP ')).toBe('19-ATTS386-BOP');
  });

  it('keeps the legacy minimum lengths of the search options', () => {
    expect(searchError(option('siteName'), '')).toBe('Enter or select the value to search by.');
    expect(searchError(option('siteName'), 'B')).toBe('Enter at least 2 characters to search by Site Name.');
    expect(searchError(option('locationCode'), 'B')).toBe('Enter at least 2 characters to search by Location Code.');
    expect(searchError(option('storeNumber'), '1')).toBeNull();
    expect(searchError(option('sitePhone'), '9')).toBeNull();
    expect(searchError(option('siteId'), '4294967296')).toBe('Enter a Site ID between 1 and 2147483647.');
    expect(searchError(option('siteId'), '0')).toBe('Enter a Site ID between 1 and 2147483647.');
    expect(searchError(option('storeNumber'), '1234567890123456')).toBe('Use at most 15 characters.');
  });
});
