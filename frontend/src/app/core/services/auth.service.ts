import { HttpClient } from "@angular/common/http";
import { Injectable, inject } from "@angular/core";
import { Observable, tap } from "rxjs";
import { environment } from "../../../environments/environment";
import {
  ApiResponse,
  AuthResponse,
  LoginRequest,
  RegisterRequest,
} from "../models/auth.models";
import { TokenStorageService } from "./token-storage.service";

@Injectable({ providedIn: "root" })
export class AuthService {
  private http = inject(HttpClient);
  private tokenStorage = inject(TokenStorageService);
  private baseUrl = `${environment.apiUrl}/auth`;

  login(request: LoginRequest): Observable<ApiResponse<AuthResponse>> {
    return this.http
      .post<ApiResponse<AuthResponse>>(`${this.baseUrl}/login`, request)
      .pipe(tap((res) => this.tokenStorage.saveAuth(res.data)));
  }

  register(request: RegisterRequest): Observable<ApiResponse<AuthResponse>> {
    return this.http
      .post<ApiResponse<AuthResponse>>(`${this.baseUrl}/register`, request)
      .pipe(tap((res) => this.tokenStorage.saveAuth(res.data)));
  }

  refreshToken(): Observable<ApiResponse<AuthResponse>> {
    const refreshToken = this.tokenStorage.getRefreshToken();
    return this.http
      .post<
        ApiResponse<AuthResponse>
      >(`${this.baseUrl}/refresh-token`, { refreshToken })
      .pipe(tap((res) => this.tokenStorage.saveAuth(res.data)));
  }

  logout(): Observable<ApiResponse<object>> {
    const refreshToken = this.tokenStorage.getRefreshToken();
    const result = this.http.post<ApiResponse<object>>(
      `${this.baseUrl}/logout`,
      { refreshToken },
    );
    this.tokenStorage.clear();
    return result;
  }

  isAuthenticated(): boolean {
    return !!this.tokenStorage.getAccessToken();
  }
  currentUser() {
    return this.tokenStorage.getUser();
  }
  hasRole(roles: string[]): boolean {
    const user = this.tokenStorage.getUser();
    console.log("User role:", user);
    return !!user && roles.includes(user.role);
  }
}
