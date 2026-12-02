import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable, shareReplay } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  PagedResult,
  ProfessionalCard,
  ProfessionalProfile,
  ProfessionalSearchParams,
  Skill,
} from './professionals.models';

@Injectable({ providedIn: 'root' })
export class ProfessionalsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api`;

  /** The skill list never changes at runtime: fetched once and shared. */
  private skills$?: Observable<Skill[]>;

  skills(): Observable<Skill[]> {
    this.skills$ ??= this.http.get<Skill[]>(`${this.baseUrl}/skills`).pipe(shareReplay(1));
    return this.skills$;
  }

  search(filters: ProfessionalSearchParams): Observable<PagedResult<ProfessionalCard>> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) {
      if (value !== null && value !== undefined && value !== '')
        params = params.set(key, String(value));
    }
    return this.http.get<PagedResult<ProfessionalCard>>(`${this.baseUrl}/professionals`, {
      params,
    });
  }

  getById(id: string): Observable<ProfessionalProfile> {
    return this.http.get<ProfessionalProfile>(
      `${this.baseUrl}/professionals/${encodeURIComponent(id)}`,
    );
  }
}
