import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/auth/auth.guards';
import { APP_NAME, APP_TAGLINE } from './core/config/brand';
import { PlaceholderData } from './shared/placeholder-page/placeholder-page';

const title = (page: string) => `${page} · ${APP_NAME}`;
const placeholder = (data: PlaceholderData) => ({
  loadComponent: () =>
    import('./shared/placeholder-page/placeholder-page').then((m) => m.PlaceholderPage),
  data,
});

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
    ...placeholder({
      icon: 'calendar_month',
      heading: 'Meu perfil e agenda',
      description:
        'Edite sua descrição, habilidades, local de atendimento, preço base e os dias livres.',
      tasks: 'Tarefas 6, 7 e 8',
    }),
  },
  {
    // Opened from a professional's profile with ?profissional=<id>&data=<yyyy-MM-dd>.
    path: 'pedidos/novo',
    title: title('Novo pedido'),
    canActivate: [authGuard, roleGuard('Client')],
    ...placeholder({
      icon: 'edit_note',
      heading: 'Novo pedido',
      description:
        'Mensagem inicial para o profissional na data escolhida. O pedido abre a conversa e a proposta de valor.',
      tasks: 'Tarefas 12 a 14',
    }),
  },
  {
    path: 'pedidos',
    title: title('Meus pedidos'),
    canActivate: [authGuard],
    ...placeholder({
      icon: 'forum',
      heading: 'Meus pedidos',
      description: 'Conversas de cada pedido, propostas de valor, pagamento simulado e avaliação.',
      tasks: 'Tarefas 12 a 17',
    }),
  },
  {
    path: '**',
    title: title('Página não encontrada'),
    loadComponent: () => import('./features/not-found/not-found').then((m) => m.NotFound),
  },
];
