export type TaskStatus = 'ToDo' | 'InProgress' | 'Completed' | 'Cancelled';
export type TaskPriority = 'Low' | 'Medium' | 'High' | 'Critical';

export interface TaskItem {
  id: number;
  title: string;
  description: string;
  status: TaskStatus;
  priority: TaskPriority;
  dueDate?: string;
  projectId: number;
  projectName: string;
  assignedToId?: number;
  assignedToName?: string;
  createdAtUtc: string;
}

export interface CreateTaskRequest {
  title: string;
  description: string;
  projectId: number;
  priority: TaskPriority;
  dueDate?: string | null;
  assignedToId?: number | null;
}
