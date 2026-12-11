import { HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../core/http/entity-api.service';
import { SetupListQuery } from '../../../../core/setup/setup.models';
import { handledErrors } from '../../../../core/http/http-context';
import { OperationCreateRequest, OperationDto, OperationMenuOption, OperationUpdateRequest } from '../models/operations.models';

export interface OperationListQuery extends SetupListQuery {
  /** Include the operations named like their menu (the "Show menu operations" check box). */
  menuOperations?: boolean;
}

/** HTTP calls of the Operations Master screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class OperationsApiService extends PagedEntityApiService<{
  dto: OperationDto;
  key: number;
  create: OperationCreateRequest;
  update: OperationUpdateRequest;
  query: OperationListQuery;
}> {
  constructor() {
    super('operations');
  }

  /** The menus' own operations (oper_name = menu_name) come only with menuOperations. */
  protected override listParams(query: OperationListQuery): HttpParams {
    const params = super.listParams(query);
    return query.menuOperations ? params.set('menuOperations', true) : params;
  }

  delete(operId: number): Observable<void> {
    return this.http.delete<void>(this.itemUrl(operId), { context: handledErrors() });
  }

  menus(): Observable<OperationMenuOption[]> {
    return this.http.get<OperationMenuOption[]>(`${this.url}/lookups/menus`);
  }
}
