import { CommonModule } from "@angular/common";
import { Component, inject, OnInit } from "@angular/core";
import { FormsModule } from "@angular/forms";
import { RouterLink } from "@angular/router";
import { debounceTime, Subject } from "rxjs";
import { TaskItem, TaskStatus } from "../../../core/models/task.models";
import { UserSummary } from "../../../core/models/user.models";
import { AuthService } from "../../../core/services/auth.service";
import { TaskService } from "../../../core/services/task.service";
import { UserService } from "../../../core/services/user.service";

@Component({
  selector: "app-task-list",
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: "./task-list.component.html",
  styleUrl: "./task-list.component.css",
})
export class TaskListComponent implements OnInit {
  private taskService = inject(TaskService);
  private userService = inject(UserService);
  authService = inject(AuthService);

  tasks: TaskItem[] = [];
  users: UserSummary[] = [];
  totalCount = 0;
  pageNumber = 1;
  pageSize = 10;
  searchTerm = "";
  loading = true;
  statuses: TaskStatus[] = ["ToDo", "InProgress", "Completed", "Cancelled"];

  private search$ = new Subject<string>();

  ngOnInit(): void {
    this.load();
    this.search$.pipe(debounceTime(350)).subscribe((term) => {
      this.searchTerm = term;
      this.pageNumber = 1;
      this.load();
    });

    // Only Admin/ProjectManager can actually assign tasks (enforced by the
    // backend too), so skip the extra request for Team Members.
    if (this.authService.hasRole(["Admin", "ProjectManager"])) {
      this.userService.getAll().subscribe({
        next: (res) => {
          this.users = res.data;
        },
        error: (err) =>
          console.error("Failed to load users for assignment:", err),
      });
    }
  }

  onSearchChange(term: string): void {
    this.search$.next(term);
  }

  load(): void {
    this.loading = true;
    this.taskService
      .getAll({
        pageNumber: this.pageNumber,
        pageSize: this.pageSize,
        searchTerm: this.searchTerm,
      })
      .subscribe({
        next: (res) => {
          this.tasks = res.data.items;
          this.totalCount = res.data.totalCount;
          this.loading = false;
        },
        error: () => {
          this.loading = false;
        },
      });
  }

  changeStatus(task: TaskItem, status: TaskStatus): void {
    const previousStatus = task.status;
    this.taskService.updateStatus(task.id, status).subscribe({
      next: (res) => {
        task.status = res.data.status;
      },
      error: (err) => {
        console.error(`Failed to update task ${task.id} status:`, err);
        task.status = previousStatus; // revert the dropdown since the change didn't actually save
        alert(err?.error?.message ?? "Could not update task status.");
      },
    });
  }

  assignTask(task: TaskItem, userId: number): void {
    const previousAssignee = task.assignedToId;
    this.taskService.assign(task.id, userId).subscribe({
      next: (res) => {
        task.assignedToId = res.data.assignedToId;
        task.assignedToName = res.data.assignedToName;
      },
      error: (err) => {
        console.error(`Failed to assign task ${task.id}:`, err);
        task.assignedToId = previousAssignee; // revert the dropdown since the change didn't actually save
        alert(err?.error?.message ?? "Could not assign task.");
      },
    });
  }

  get totalPages(): number {
    return Math.ceil(this.totalCount / this.pageSize);
  }
  goToPage(page: number): void {
    this.pageNumber = page;
    this.load();
  }
  isOverdue(dueDate: string | undefined): boolean {
    if (!dueDate) return false;
    return new Date(dueDate) < new Date();
  }
  deleteTask(id: number): void {
    if (!confirm("Delete this task?")) return;
    this.taskService.delete(id).subscribe({
      next: () => {
        // Reload the list after successful deletion
        this.load();
      },
      error: (err) => {
        console.error("Failed to delete task:", err);
        // Optionally show a user-friendly error message
      },
    });
  }
}
