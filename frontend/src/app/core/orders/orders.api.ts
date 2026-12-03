import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateOrderRequest,
  Order,
  OrderMessage,
  OrderSummary,
  SendProposalRequest,
  ServiceFee,
} from './orders.models';

/** Orders, conversation and proposals (task 13) and the simulated payment (task 15). */
@Injectable({ providedIn: 'root' })
export class OrdersApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/orders`;

  create(request: CreateOrderRequest): Observable<Order> {
    return this.http.post<Order>(this.baseUrl, request);
  }

  list(): Observable<OrderSummary[]> {
    return this.http.get<OrderSummary[]>(this.baseUrl);
  }

  get(id: string): Observable<Order> {
    return this.http.get<Order>(this.url(id));
  }

  messages(id: string): Observable<OrderMessage[]> {
    return this.http.get<OrderMessage[]>(this.url(id, 'messages'));
  }

  sendMessage(id: string, text: string): Observable<OrderMessage> {
    return this.http.post<OrderMessage>(this.url(id, 'messages'), { text });
  }

  sendProposal(id: string, request: SendProposalRequest): Observable<Order> {
    return this.http.post<Order>(this.url(id, 'proposals'), request);
  }

  acceptProposal(id: string): Observable<Order> {
    return this.http.post<Order>(this.url(id, 'proposal/accept'), {});
  }

  rejectProposal(id: string): Observable<Order> {
    return this.http.post<Order>(this.url(id, 'proposal/reject'), {});
  }

  /** Simulated payment of the accepted proposal: books the order's period (nothing is really charged). */
  pay(id: string): Observable<Order> {
    return this.http.post<Order>(this.url(id, 'pay'), {});
  }

  /** Task 16: the professional says the service was done. */
  markDelivered(id: string): Observable<Order> {
    return this.http.post<Order>(this.url(id, 'deliver'), {});
  }

  /** Task 16: the client confirms it was done; the review opens. */
  complete(id: string): Observable<Order> {
    return this.http.post<Order>(this.url(id, 'complete'), {});
  }

  /** Task 16: the client rates the completed order (1 to 5), once. */
  review(id: string, rating: number, comment: string | null): Observable<Order> {
    return this.http.post<Order>(this.url(id, 'review'), { rating, comment });
  }

  decline(id: string, reason: string | null): Observable<Order> {
    return this.http.post<Order>(this.url(id, 'decline'), { reason });
  }

  cancel(id: string, reason: string | null): Observable<Order> {
    return this.http.post<Order>(this.url(id, 'cancel'), { reason });
  }

  /** The fee of my side (client or professional). */
  serviceFee(): Observable<ServiceFee> {
    return this.http.get<ServiceFee>(`${this.baseUrl}/service-fee`);
  }

  private url(id: string, path = ''): string {
    return `${this.baseUrl}/${encodeURIComponent(id)}${path ? '/' + path : ''}`;
  }
}
