export interface Project {
  id: number;
  name: string;
  description: string;
  dueDate?: string;
  ownerId: number;
  ownerName: string;
  totalTasks: number;
  completedTasks: number;
  createdAtUtc: string;
}

export interface CreateProjectRequest { name: string; description: string; dueDate?: string | null; }
export type UpdateProjectRequest = CreateProjectRequest;
