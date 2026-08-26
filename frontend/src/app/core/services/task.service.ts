import { HttpClient, HttpParams } from "@angular/common/http";
import { Injectable, inject } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "../../../environments/environment";
import { ApiResponse, PagedResult } from "../models/auth.models";
import { CreateTaskRequest, TaskItem, TaskStatus } from "../models/task.models";

export interface TaskQuery {
  projectId?: number;
  pageNumber?: number;
  pageSize?: number;
  searchTerm?: string;
  sortBy?: string;
  sortDescending?: boolean;
}

@Injectable({ providedIn: "root" })
export class TaskService {
  private http = inject(HttpClient);
  private baseUrl = `${environment.apiUrl}/tasks`;

  getAll(
    query: TaskQuery = {},
  ): Observable<ApiResponse<PagedResult<TaskItem>>> {
    let params = new HttpParams();
    Object.entries(query).forEach(([key, value]) => {
      if (value !== undefined && value !== null && value !== "")
        params = params.set(key, String(value));
    });
    return this.http.get<ApiResponse<PagedResult<TaskItem>>>(this.baseUrl, {
      params,
    });
  }

  create(request: CreateTaskRequest): Observable<ApiResponse<TaskItem>> {
    return this.http.post<ApiResponse<TaskItem>>(this.baseUrl, request);
  }

  updateStatus(
    id: number,
    status: TaskStatus,
  ): Observable<ApiResponse<TaskItem>> {
    return this.http.patch<ApiResponse<TaskItem>>(
      `${this.baseUrl}/${id}/status`,
      { status },
    );
  }

  assign(id: number, userId: number): Observable<ApiResponse<TaskItem>> {
    return this.http.patch<ApiResponse<TaskItem>>(
      `${this.baseUrl}/${id}/assign`,
      { userId },
    );
  }

  delete(id: number): Observable<ApiResponse<object>> {
    return this.http.delete<ApiResponse<object>>(`${this.baseUrl}/${id}`);
  }
  update(
    id: number,
    task: Partial<TaskItem>,
  ): Observable<ApiResponse<TaskItem>> {
    return this.http.put<ApiResponse<TaskItem>>(`${this.baseUrl}/${id}`, task);
  }
  getById(id: number): Observable<ApiResponse<TaskItem>> {
    return this.http.get<ApiResponse<TaskItem>>(`${this.baseUrl}/${id}`);
  }
  // Calls the AI-powered endpoint to improve a raw task description.
  improveDescription(
    rawDescription: string,
  ): Observable<
    ApiResponse<{ originalDescription: string; improvedDescription: string }>
  > {
    return this.http.post<
      ApiResponse<{ originalDescription: string; improvedDescription: string }>
    >(`${this.baseUrl}/improve-description`, { rawDescription });
  }
}
