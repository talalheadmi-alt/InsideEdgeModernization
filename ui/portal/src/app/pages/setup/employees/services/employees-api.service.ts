import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { PagedResult } from '../../../../core/setup/setup.models';
import {
  CarrierLookup,
  EmployeePhone,
  EmployeePhoneRequest,
  EmployeePhones,
  PhoneTypeLookup,
  UpdateEmployeePhoneRequest,
} from '../../employee-phone-numbers/models/employee-phone-numbers.models';
import {
  CreateEmployeeCreditCardRequest,
  CreateEmployeeRequest,
  EmployeeCodeOption,
  EmployeeCountryLookup,
  EmployeeCreated,
  EmployeeCreditCard,
  EmployeeDispatchZoneOption,
  EmployeeDto,
  EmployeeHistoryEntry,
  EmployeeListItem,
  EmployeeListQuery,
  EmployeeOptions,
  EmployeeReasonOption,
  EmployeeRegionOption,
  EmployeeReportsToOption,
  EmployeeResetPasswordResult,
  EmployeeSkill,
  EmployeeSkillOption,
  EmployeeStateLookup,
  EmployeeTypeLookup,
  EmploymentTypeLookup,
  SaveEmployeeSkillRequest,
  SkillProficiencyOption,
  UpdateEmployeeCreditCardRequest,
  UpdateEmployeeRequest,
} from '../models/employees.models';

/** HTTP calls of the Employees screen (legacy menu "Employee") and its popups. The only place that builds their URLs. */
@Injectable({ providedIn: 'root' })
export class EmployeesApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/employees`;

  /** The legacy Employee_Search: one employee by id, or the start of the last name, first name or LAN ID; paged. */
  list(query: EmployeeListQuery): Observable<PagedResult<EmployeeListItem>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.employeeId !== undefined) params = params.set('employeeId', query.employeeId);
    if (query.lastName?.trim()) params = params.set('lastName', query.lastName.trim());
    if (query.firstName?.trim()) params = params.set('firstName', query.firstName.trim());
    if (query.lanId?.trim()) params = params.set('lanId', query.lanId.trim());
    if (query.activeOnly) params = params.set('activeOnly', true);
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    return this.http.get<PagedResult<EmployeeListItem>>(this.url, { params, context: handledErrors() });
  }

  get(employeeId: number): Observable<EmployeeDto> {
    return this.http.get<EmployeeDto>(this.item(employeeId), { context: handledErrors() });
  }

  create(body: CreateEmployeeRequest): Observable<EmployeeCreated> {
    return this.http.post<EmployeeCreated>(this.url, body, { context: handledErrors() });
  }

  update(employeeId: number, body: UpdateEmployeeRequest): Observable<EmployeeDto> {
    return this.http.put<EmployeeDto>(this.item(employeeId), body, { context: handledErrors() });
  }

  history(employeeId: number): Observable<EmployeeHistoryEntry[]> {
    return this.http.get<EmployeeHistoryEntry[]>(`${this.item(employeeId)}/history`, { context: handledErrors() });
  }

  /** Mails a new temporary password to the employee (the password is never returned). */
  resetPassword(employeeId: number): Observable<EmployeeResetPasswordResult> {
    return this.http.post<EmployeeResetPasswordResult>(`${this.item(employeeId)}/reset-password`, null, { context: handledErrors() });
  }

  options(): Observable<EmployeeOptions> {
    return this.http.get<EmployeeOptions>(`${this.url}/options`);
  }

  // ---- Lookups ----

  employeeTypes(): Observable<EmployeeTypeLookup[]> {
    return this.lookup<EmployeeTypeLookup[]>('employee-types');
  }

  employmentTypes(): Observable<EmploymentTypeLookup[]> {
    return this.lookup<EmploymentTypeLookup[]>('employment-types');
  }

  titles(): Observable<EmployeeCodeOption[]> {
    return this.lookup<EmployeeCodeOption[]>('titles');
  }

  departments(): Observable<EmployeeCodeOption[]> {
    return this.lookup<EmployeeCodeOption[]>('departments');
  }

  offices(): Observable<EmployeeCodeOption[]> {
    return this.lookup<EmployeeCodeOption[]>('offices');
  }

  regions(): Observable<EmployeeRegionOption[]> {
    return this.lookup<EmployeeRegionOption[]>('regions');
  }

  dispatchZones(): Observable<EmployeeDispatchZoneOption[]> {
    return this.lookup<EmployeeDispatchZoneOption[]>('dispatch-zones');
  }

  gpsSources(): Observable<EmployeeCodeOption[]> {
    return this.lookup<EmployeeCodeOption[]>('gps-sources');
  }

  reasonCodes(): Observable<EmployeeReasonOption[]> {
    return this.lookup<EmployeeReasonOption[]>('reason-codes');
  }

  /** Active employees by id or by the start of "Last" or "Last, First"; at most 50. */
  reportsTo(search: string): Observable<EmployeeReportsToOption[]> {
    const text = search.trim();
    const params = text ? new HttpParams().set('search', text) : new HttpParams();
    return this.http.get<EmployeeReportsToOption[]>(`${this.url}/lookups/reports-to`, { params });
  }

  countries(): Observable<EmployeeCountryLookup[]> {
    return this.lookup<EmployeeCountryLookup[]>('countries');
  }

  states(country: string): Observable<EmployeeStateLookup[]> {
    return this.http.get<EmployeeStateLookup[]>(`${this.url}/lookups/states`, { params: new HttpParams().set('country', country) });
  }

  phoneTypes(): Observable<PhoneTypeLookup[]> {
    return this.lookup<PhoneTypeLookup[]>('phone-types');
  }

  carriers(): Observable<CarrierLookup[]> {
    return this.lookup<CarrierLookup[]>('carriers');
  }

  skills(): Observable<EmployeeSkillOption[]> {
    return this.lookup<EmployeeSkillOption[]>('skills');
  }

  proficiencies(): Observable<SkillProficiencyOption[]> {
    return this.lookup<SkillProficiencyOption[]>('proficiencies');
  }

  creditCardTypes(): Observable<EmployeeCodeOption[]> {
    return this.lookup<EmployeeCodeOption[]>('credit-card-types');
  }

  // ---- Phone Numbers tab ----

  phones(employeeId: number): Observable<EmployeePhones> {
    return this.http.get<EmployeePhones>(`${this.item(employeeId)}/phones`, { context: handledErrors() });
  }

  createPhone(employeeId: number, body: EmployeePhoneRequest): Observable<EmployeePhone> {
    return this.http.post<EmployeePhone>(`${this.item(employeeId)}/phones`, body, { context: handledErrors() });
  }

  updatePhone(employeeId: number, phoneId: number, body: UpdateEmployeePhoneRequest): Observable<EmployeePhone> {
    return this.http.put<EmployeePhone>(`${this.item(employeeId)}/phones/${encodeURIComponent(phoneId)}`, body, { context: handledErrors() });
  }

  deletePhone(employeeId: number, phoneId: number): Observable<void> {
    return this.http.delete<void>(`${this.item(employeeId)}/phones/${encodeURIComponent(phoneId)}`, { context: handledErrors() });
  }

  // ---- Skill Codes tab ----

  skillsOf(employeeId: number): Observable<EmployeeSkill[]> {
    return this.http.get<EmployeeSkill[]>(`${this.item(employeeId)}/skills`, { context: handledErrors() });
  }

  addSkill(employeeId: number, body: SaveEmployeeSkillRequest): Observable<EmployeeSkill> {
    return this.http.post<EmployeeSkill>(`${this.item(employeeId)}/skills`, body, { context: handledErrors() });
  }

  updateSkill(employeeId: number, skillCode: string, body: SaveEmployeeSkillRequest): Observable<EmployeeSkill> {
    return this.http.put<EmployeeSkill>(`${this.item(employeeId)}/skills/${encodeURIComponent(skillCode)}`, body, { context: handledErrors() });
  }

  removeSkill(employeeId: number, skillCode: string, rowVersion: string): Observable<void> {
    return this.http.delete<void>(`${this.item(employeeId)}/skills/${encodeURIComponent(skillCode)}`, {
      headers: new HttpHeaders({ 'If-Match': rowVersion }),
      context: handledErrors(),
    });
  }

  // ---- Credit Cards tab ----

  creditCards(employeeId: number): Observable<EmployeeCreditCard[]> {
    return this.http.get<EmployeeCreditCard[]>(`${this.item(employeeId)}/credit-cards`, { context: handledErrors() });
  }

  addCreditCard(employeeId: number, body: CreateEmployeeCreditCardRequest): Observable<EmployeeCreditCard> {
    return this.http.post<EmployeeCreditCard>(`${this.item(employeeId)}/credit-cards`, body, { context: handledErrors() });
  }

  updateCreditCard(employeeId: number, typeCode: string, body: UpdateEmployeeCreditCardRequest): Observable<EmployeeCreditCard> {
    return this.http.put<EmployeeCreditCard>(`${this.item(employeeId)}/credit-cards/${encodeURIComponent(typeCode)}`, body, {
      context: handledErrors(),
    });
  }

  removeCreditCard(employeeId: number, typeCode: string, rowVersion: string): Observable<void> {
    return this.http.delete<void>(`${this.item(employeeId)}/credit-cards/${encodeURIComponent(typeCode)}`, {
      headers: new HttpHeaders({ 'If-Match': rowVersion }),
      context: handledErrors(),
    });
  }

  private item(employeeId: number): string {
    return `${this.url}/${encodeURIComponent(employeeId)}`;
  }

  private lookup<T>(name: string): Observable<T> {
    return this.http.get<T>(`${this.url}/lookups/${name}`);
  }
}
