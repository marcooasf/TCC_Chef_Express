import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { DayPeriod } from './day-periods';
import { AgendaDay, MyProfile, UpdateMyProfileRequest } from './my-profile.models';

/** "Meu perfil e agenda" of the logged-in professional (tasks 6 and 7). */
@Injectable({ providedIn: 'root' })
export class MyProfileApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/professionals/me`;

  get(): Observable<MyProfile> {
    return this.http.get<MyProfile>(this.baseUrl);
  }

  update(request: UpdateMyProfileRequest): Observable<MyProfile> {
    return this.http.put<MyProfile>(this.baseUrl, request);
  }

  /** Days from today on, in date order, booked ones included. */
  agenda(): Observable<AgendaDay[]> {
    return this.http.get<AgendaDay[]>(`${this.baseUrl}/available-dates`);
  }

  /** Puts the day in the agenda or changes its periods. `date` is yyyy-MM-dd. */
  setDay(date: string, periods: DayPeriod[]): Observable<AgendaDay> {
    return this.http.put<AgendaDay>(`${this.baseUrl}/available-dates/${date}`, { periods });
  }

  removeDay(date: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/available-dates/${date}`);
  }
}
