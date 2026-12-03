import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/auth/auth.guards';
import { APP_NAME, APP_TAGLINE } from './core/config/brand';

const title = (page: string) => `${page} · ${APP_NAME}`;

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: `${APP_NAME} · ${APP_TAGLINE}`,
    loadComponent: () => import('./features/home/home').then((m) => m.Home),
  },
  {
    path: 'entrar',
    title: title('Entrar'),
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login/login').then((m) => m.Login),
  },
  {
    path: 'cadastro',
    title: title('Criar conta'),
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/register/register').then((m) => m.Register),
  },
  {
    path: 'buscar',
    title: title('Buscar profissionais'),
    loadComponent: () => import('./features/professionals/search/search').then((m) => m.Search),
  },
  {
    path: 'profissionais/:id',
    title: title('Perfil do profissional'),
    loadComponent: () =>
      import('./features/professionals/profile/professional-profile').then(
        (m) => m.ProfessionalProfile,
      ),
  },
  {
    path: 'meu-perfil',
    title: title('Meu perfil e agenda'),
    canActivate: [authGuard, roleGuard('Professional')],
    loadComponent: () =>
      import('./features/professionals/my-profile/my-profile').then((m) => m.MyProfile),
  },
  {
    // Opened from a professional's profile with ?profissional=<id>&data=<yyyy-MM-dd>.
    path: 'pedidos/novo',
    title: title('Novo pedido'),
    canActivate: [authGuard, roleGuard('Client')],
    loadComponent: () => import('./features/orders/new-order/new-order').then((m) => m.NewOrder),
  },
  {
    path: 'pedidos/:id',
    title: title('Pedido'),
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/orders/order-detail/order-detail').then((m) => m.OrderDetail),
  },
  {
    path: 'pedidos',
    title: title('Meus pedidos'),
    canActivate: [authGuard],
    loadComponent: () => import('./features/orders/my-orders/my-orders').then((m) => m.MyOrders),
  },
  {
    path: '**',
    title: title('Página não encontrada'),
    loadComponent: () => import('./features/not-found/not-found').then((m) => m.NotFound),
  },
];
