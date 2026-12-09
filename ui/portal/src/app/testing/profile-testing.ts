import { Profile, ProfilePhone } from '../pages/profile/models/profile.models';

/** Test-only builders for GET /api/me/profile. */

export function makePhone(overrides: Partial<ProfilePhone> = {}): ProfilePhone {
  return {
    phoneId: 1,
    typeCode: 'WRK',
    typeName: 'Work',
    number: '555-0100',
    extension: null,
    rowVersion: 'AAAAAAAAB9E=',
    ...overrides,
  };
}

export function makeProfile(overrides: Partial<Profile> = {}): Profile {
  return {
    employeeId: 12345,
    firstName: 'John',
    lastName: 'Doe',
    fullName: 'Doe, John',
    displayName: 'John Doe',
    lanId: 'TELSOURCE\\jdoe',
    email: 'jdoe@acuative.com',
    titleCode: 'MGR',
    titleName: 'Manager',
    departmentCode: 'IT0001',
    departmentName: 'Information Technology',
    address: { line1: '100 Main St', line2: null, city: 'Springfield', state: 'IL', zip: '62701', country: 'USA' },
    phones: [
      makePhone(),
      makePhone({ phoneId: 2, typeCode: 'MOB', typeName: 'Mobile', number: '555-0199', extension: '12', rowVersion: 'AAAAAAAAB9I=' }),
    ],
    authenticationMode: 'InsidEdge',
    previousLoginAt: '2026-12-07T08:30:00',
    previousLoginIpAddress: '10.0.0.5',
    ...overrides,
  };
}
