import { CommonModule } from "@angular/common";
import { Component, OnInit, inject } from "@angular/core";
import { FormsModule } from "@angular/forms";
import { ActivatedRoute, RouterLink } from "@angular/router";
import { Project } from "../../../core/models/project.models";
import { TaskItem, TaskStatus } from "../../../core/models/task.models";
import { ProjectService } from "../../../core/services/project.service";
import { TaskService } from "../../../core/services/task.service";

@Component({
  selector: "app-project-detail",
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: "./project-detail.component.html",
  styleUrl: "./project-detail.component.css",
})
export class ProjectDetailComponent implements OnInit {
  isOverdue(arg0: string | undefined) {
    throw new Error("Method not implemented.");
  }
  private route = inject(ActivatedRoute);
  private projectService = inject(ProjectService);
  private taskService = inject(TaskService);

  project?: Project;
  tasks: TaskItem[] = [];
  loading = true;
  statuses: TaskStatus[] = ["ToDo", "InProgress", "Completed", "Cancelled"];

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get("id"));
    this.projectService.getById(id).subscribe((res) => {
      this.project = res.data;
      this.loading = false;
    });
    this.taskService
      .getAll({ projectId: id, pageSize: 50 })
      .subscribe((res) => {
        this.tasks = res.data.items;
      });
  }

  changeStatus(task: TaskItem, status: TaskStatus): void {
    const previousStatus = task.status;
    this.taskService.updateStatus(task.id, status).subscribe({
      next: (res) => {
        task.status = res.data.status;
        if (this.project) {
          this.project.completedTasks = this.tasks.filter(
            (t) => t.status === "Completed",
          ).length;
        }
      },
      error: (err) => {
        console.error(`Failed to update task ${task.id} status:`, err);
        task.status = previousStatus;
        alert(err?.error?.message ?? "Could not update task status.");
      },
    });
  }
}
