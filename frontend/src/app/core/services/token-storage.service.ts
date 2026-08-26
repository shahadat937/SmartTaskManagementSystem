import { Injectable } from '@angular/core';
import { AuthResponse } from '../models/auth.models';

const ACCESS_TOKEN_KEY = 'stms_access_token';
const REFRESH_TOKEN_KEY = 'stms_refresh_token';
const USER_KEY = 'stms_user';

// NOTE: stored in memory-backed sessionStorage for this scaffold. For a
// production deployment, prefer an httpOnly cookie for the refresh token
// to reduce XSS exposure.
@Injectable({ providedIn: 'root' })
export class TokenStorageService {
  saveAuth(auth: AuthResponse): void {
    sessionStorage.setItem(ACCESS_TOKEN_KEY, auth.accessToken);
    sessionStorage.setItem(REFRESH_TOKEN_KEY, auth.refreshToken);
    sessionStorage.setItem(USER_KEY, JSON.stringify({ userId: auth.userId, fullName: auth.fullName, email: auth.email, role: auth.role }));
  }

  getAccessToken(): string | null { return sessionStorage.getItem(ACCESS_TOKEN_KEY); }
  getRefreshToken(): string | null { return sessionStorage.getItem(REFRESH_TOKEN_KEY); }
  getUser(): { userId: number; fullName: string; email: string; role: string } | null {
    const raw = sessionStorage.getItem(USER_KEY);
    return raw ? JSON.parse(raw) : null;
  }

  updateAccessToken(accessToken: string): void { sessionStorage.setItem(ACCESS_TOKEN_KEY, accessToken); }

  clear(): void {
    sessionStorage.removeItem(ACCESS_TOKEN_KEY);
    sessionStorage.removeItem(REFRESH_TOKEN_KEY);
    sessionStorage.removeItem(USER_KEY);
  }
}
