export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  role: string;
  expiresInMinutes: number;
}

export interface MeResponse {
  username: string;
  role: string;
}

export interface UserInfo {
  username: string;
  role: UserRole;
}

export type UserRole = 'Admin' | 'Editor' | 'Reader';
