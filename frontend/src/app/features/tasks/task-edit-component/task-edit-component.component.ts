import { CommonModule } from "@angular/common";
import { Component, inject, OnInit } from "@angular/core";
import { FormBuilder, ReactiveFormsModule, Validators } from "@angular/forms";
import { ActivatedRoute, Router, RouterLink } from "@angular/router";
import {
  TaskItem,
  TaskPriority,
  TaskStatus,
} from "../../../core/models/task.models";
import { TaskService } from "../../../core/services/task.service";

@Component({
  selector: "app-task-edit-component",
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: "./task-edit-component.component.html",
  styleUrl: "./task-edit-component.component.css",
})
export class TaskEditComponentComponent implements OnInit {
  private fb = inject(FormBuilder);
  private taskService = inject(TaskService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  taskForm = this.fb.group({
    title: ["", Validators.required],
    description: [""],
    status: ["", Validators.required],
    priority: ["", Validators.required],
    dueDate: [""],
    assignedToId: [null as number | null],
  });

  statuses: TaskStatus[] = ["ToDo", "InProgress", "Completed", "Cancelled"];
  priorities: TaskPriority[] = ["Low", "Medium", "High", "Critical"];
  loading = false;

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get("id"));
    if (id) {
      this.taskService.getById(id).subscribe({
        next: (res) => {
          const task = res.data;
          this.taskForm.patchValue({
            title: task.title,
            description: task.description,
            status: task.status,
            priority: task.priority,
            dueDate: task.dueDate ? task.dueDate.substring(0, 10) : "",
            assignedToId: task.assignedToId ?? null,
          });
        },
        error: () => alert("Failed to load task"),
      });
    }
  }

  save(): void {
    if (this.taskForm.invalid) return;
    this.loading = true;
    const id = Number(this.route.snapshot.paramMap.get("id"));
    const raw = this.taskForm.value;

    // Build a properly typed payload
    const payload: Partial<TaskItem> = {};

    // Required fields (ensure they are strings)
    if (raw.title) {
      payload.title = raw.title;
    }
    // description is optional, but if it's null, we skip it
    if (raw.description) {
      payload.description = raw.description;
    }
    if (raw.status) {
      payload.status = raw.status as TaskStatus;
    }
    if (raw.priority) {
      payload.priority = raw.priority as TaskPriority;
    }

    // Optional fields – only include if they have a valid value
    if (raw.dueDate) {
      payload.dueDate = raw.dueDate;
    }
    if (raw.assignedToId !== null && raw.assignedToId !== undefined) {
      payload.assignedToId = raw.assignedToId;
    }

    this.taskService.update(id, payload).subscribe({
      next: () => {
        this.loading = false;
        this.router.navigate(["/tasks"]);
      },
      error: (err) => {
        this.loading = false;
        alert("Update failed");
        console.error(err);
      },
    });
  }
}
