import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import {
  AssignmentQuery,
  DispatchZoneLookup,
  EmployeeSearchResult,
  EmployeeTypeLookup,
  PagedAssignments,
  ProficiencyLookup,
  RegionLookup,
  SaveSkillsRequest,
  SaveSkillsResult,
  SkillCandidate,
  SkillFilter,
  SkillLookup,
} from '../models/employee-skill-assignment.models';

function filterParams(filter: SkillFilter, params = new HttpParams()): HttpParams {
  let result = params;
  if (filter.employeeId !== undefined) result = result.set('employeeId', filter.employeeId);
  if (filter.dispatchZone !== undefined) result = result.set('dispatchZone', filter.dispatchZone);
  if (filter.region !== undefined) result = result.set('region', filter.region);
  if (filter.employeeType) result = result.set('employeeType', filter.employeeType);
  if (filter.skillCode) result = result.set('skillCode', filter.skillCode);
  return result;
}

/** HTTP calls of the Employee Skill Assignment screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class EmployeeSkillAssignmentApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/employee-skill-assignment`;

  assignments(query: AssignmentQuery): Observable<PagedAssignments> {
    const params = filterParams(query, new HttpParams().set('page', query.page).set('pageSize', query.pageSize));
    return this.http.get<PagedAssignments>(`${this.url}/assignments`, { params, context: handledErrors() });
  }

  candidates(filter: SkillFilter): Observable<SkillCandidate[]> {
    return this.http.get<SkillCandidate[]>(`${this.url}/candidates`, { params: filterParams(filter), context: handledErrors() });
  }

  save(body: SaveSkillsRequest): Observable<SaveSkillsResult> {
    return this.http.put<SaveSkillsResult>(`${this.url}/assignments`, body, { context: handledErrors() });
  }

  searchByLastName(lastName: string): Observable<EmployeeSearchResult[]> {
    return this.http.get<EmployeeSearchResult[]>(`${this.url}/employees/search`, { params: new HttpParams().set('lastName', lastName.trim()), context: handledErrors() });
  }

  employee(employeeId: number): Observable<EmployeeSearchResult> {
    return this.http.get<EmployeeSearchResult>(`${this.url}/employees/${encodeURIComponent(employeeId)}`, { context: handledErrors() });
  }

  skills(): Observable<SkillLookup[]> {
    return this.http.get<SkillLookup[]>(`${this.url}/lookups/skills`);
  }

  proficiencies(): Observable<ProficiencyLookup[]> {
    return this.http.get<ProficiencyLookup[]>(`${this.url}/lookups/proficiencies`);
  }

  employeeTypes(): Observable<EmployeeTypeLookup[]> {
    return this.http.get<EmployeeTypeLookup[]>(`${this.url}/lookups/employee-types`);
  }

  regions(): Observable<RegionLookup[]> {
    return this.http.get<RegionLookup[]>(`${this.url}/lookups/regions`);
  }

  dispatchZones(): Observable<DispatchZoneLookup[]> {
    return this.http.get<DispatchZoneLookup[]>(`${this.url}/lookups/dispatch-zones`);
  }
}
