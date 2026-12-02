export type UserRole = 'Client' | 'Professional';

export const ROLE_LABELS: Record<UserRole, string> = {
  Client: 'Cliente',
  Professional: 'Profissional',
};

export interface User {
  id: string;
  name: string;
  email: string;
  role: UserRole;
  createdAt: string;
}

export interface AuthResponse {
  accessToken: string;
  /** ISO date (UTC). */
  expiresAt: string;
  user: User;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  name: string;
  email: string;
  password: string;
  role: UserRole;
}
