export interface LoginRequest { email: string; password: string; }
export interface RegisterRequest { fullName: string; email: string; password: string; }

export interface AuthResponse {
  userId: number;
  fullName: string;
  email: string;
  role: 'Admin' | 'ProjectManager' | 'TeamMember';
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAtUtc: string;
}

export interface ApiResponse<T> {
  success: boolean;
  message?: string;
  data: T;
  errors?: string[];
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPrevious: boolean;
  hasNext: boolean;
}
