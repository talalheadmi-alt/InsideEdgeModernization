import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { matchesMask } from '../../../../shared/utils/input-mask';
import { SiteCityOption, SiteCountryLookup, SiteSearchOption } from '../models/sites.models';

/**
 * Rules of the Sites screen shared by the list, the site form and the site contact form (legacy SitesMaint.cs,
 * AddressControl and ContactScreen). The API checks the same rules.
 */

/** Phone mask of a country without one (legacy mskTxtPhNo default). */
export const DEFAULT_PHONE_MASK = '####################';

/** Characters the legacy Store # and Site Code text boxes refuse (TAlphanumericTextBox.InvalidChars). */
export const CODE_INVALID_CHARACTERS = '!"#$%&\'()*+,/:;<=>?@[\\]^`{|}~';

export const CODE_CHARACTERS_MESSAGE = 'Use only letters, digits, spaces and the characters - . _';
export const LOCATION_SPACES_MESSAGE = 'The Location Code cannot contain spaces.';
export const ZIP_DIGITS_MESSAGE = 'A zip code of this country has 5 or 9 digits.';
export const CITY_IN_ZIP_MESSAGE = 'Select one of the cities of the zip code.';
export const ZIP_MAX_LENGTH = 9;

export function siteCountryOf(countries: readonly SiteCountryLookup[], code: string | null | undefined): SiteCountryLookup | undefined {
  const wanted = (code ?? '').trim().toUpperCase();
  return countries.find((country) => country.countryCode.trim().toUpperCase() === wanted);
}

export function isCanada(country: SiteCountryLookup | undefined): boolean {
  return (country?.countryCode ?? '').trim().toUpperCase() === 'CA';
}

/** United States and US territory zips: 5 or 9 digits, looked up in zipcode_us. */
export function isUnitedStatesZip(country: SiteCountryLookup | undefined): boolean {
  if (!country || isCanada(country)) return false;
  return country.countryCode.trim().toUpperCase() === 'US' || (country.usTerritoryInd ?? '').trim().toUpperCase() === 'Y';
}

/** Legacy AddressControl: the zip of the United States, its territories and Canada gives the city and the state. */
export function isZipLookupCountry(country: SiteCountryLookup | undefined): boolean {
  return isCanada(country) || isUnitedStatesZip(country);
}

/** The legacy zip box keeps letters and digits only, upper case ("92618-1234" gives "926181234"). */
export function cleanZip(value: string | null | undefined): string {
  return (value ?? '').replace(/[^A-Za-z0-9]/g, '').toUpperCase();
}

/** Why the zip does not fit the country (legacy messages 8032 and 1094), or null. A blank zip is not checked here. */
export function zipShapeError(value: string | null | undefined, country: SiteCountryLookup | undefined): string | null {
  const zip = cleanZip(value);
  if (!zip || !country) return null;
  if (zip.length > ZIP_MAX_LENGTH) return `Zip Code can have at most ${ZIP_MAX_LENGTH} characters.`;
  if (!matchesMask(zip, country.zipMask)) return `Enter a valid zip code. The format for this country is ${(country.zipMask ?? '').trim()}.`;
  if (isUnitedStatesZip(country) && zip.length !== 5 && zip.length !== 9) return ZIP_DIGITS_MESSAGE;
  return null;
}

export function phoneMaskOf(country: SiteCountryLookup | undefined): string {
  return country?.phoneMask?.trim() || DEFAULT_PHONE_MASK;
}

/** The city a zip lookup gives: its only city, else the entered city when it is one of them, else none. */
export function cityFor(cities: readonly SiteCityOption[], entered: string | null | undefined): SiteCityOption | undefined {
  if (cities.length === 1) return cities[0];
  const wanted = (entered ?? '').trim().toUpperCase();
  return cities.find((option) => option.city.trim().toUpperCase() === wanted);
}

/** The state of a zip with several cities (legacy: the USPS last-line city, else the first one). */
export function stateFor(cities: readonly SiteCityOption[]): string {
  return (cities.find((option) => option.preferred) ?? cities[0])?.state ?? '';
}

/**
 * Legacy TAutoCompleteBox of the incident e-mails (delimiter ",", no spaces): a space separates addresses, empty items
 * are dropped and the addresses are shown joined with ", ".
 */
export function normalizeIncidentEmails(value: string | null | undefined): string | null {
  const items = (value ?? '')
    .split(/[\s,]+/)
    .map((item) => item.trim())
    .filter(Boolean);
  return items.length ? items.join(', ') : null;
}

export function hasCodeInvalidCharacters(value: string | null | undefined): boolean {
  return Array.from(value ?? '').some((char) => CODE_INVALID_CHARACTERS.includes(char));
}

/** Validator of Store # and Site Code. */
export function siteCodeValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => (hasCodeInvalidCharacters(String(control.value ?? '')) ? { codeCharacters: true } : null);
}

/** Validator of Location Code (legacy InvalidChars: a space). */
export function locationCodeValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => (/\s/.test(String(control.value ?? '').trim()) ? { locationSpaces: true } : null);
}

/** The search value as the legacy search box keeps it. */
export function cleanSearchValue(option: SiteSearchOption, value: string | null | undefined): string {
  const text = (value ?? '').trim();
  if (option.digitsOnly) return text.replace(/\D/g, '');
  if (option.value === 'siteZip') return cleanZip(text);
  if (option.picker === 'client') return text;
  return text.toUpperCase();
}

/** Why the search cannot run (legacy SearchDetails and LoadValueForSiteId), or null. */
export function searchError(option: SiteSearchOption, value: string): string | null {
  if (!value) return 'Enter or select the value to search by.';
  if (value.length > option.maxLength) return `Use at most ${option.maxLength} characters.`;
  if (option.value === 'siteId' && (!/^\d+$/.test(value) || Number(value) < 1 || Number(value) > 2147483647)) {
    return 'Enter a Site ID between 1 and 2147483647.';
  }
  if (value.length < option.minLength) return `Enter at least ${option.minLength} characters to search by ${option.label}.`;
  return null;
}

export function trimmedOrNull(value: string | null | undefined): string | null {
  const text = (value ?? '').trim();
  return text ? text : null;
}
