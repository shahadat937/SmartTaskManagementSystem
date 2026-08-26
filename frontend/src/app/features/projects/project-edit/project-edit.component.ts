import { CommonModule } from "@angular/common";
import { Component, inject, OnInit } from "@angular/core";
import { FormBuilder, ReactiveFormsModule, Validators } from "@angular/forms";
import { ActivatedRoute, Router } from "@angular/router";
import { ProjectService } from "../../../core/services/project.service";

@Component({
  selector: "app-project-edit",
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: "./project-edit.component.html",
  styleUrls: ["./project-edit.component.css"],
})
export class ProjectEditComponent implements OnInit {
  private fb = inject(FormBuilder);
  private projectService = inject(ProjectService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  projectForm = this.fb.group({
    name: ["", Validators.required],
    description: [""],
    dueDate: [""],
  });

  loading = false;

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get("id"));
    if (id) {
      this.projectService.getById(id).subscribe({
        next: (res) => {
          const project = res.data;
          this.projectForm.patchValue({
            name: project.name,
            description: project.description,
            dueDate: project.dueDate ? project.dueDate.substring(0, 10) : "",
          });
        },
        error: () => alert("Failed to load project"),
      });
    }
  }

  save(): void {
    if (this.projectForm.invalid) return;
    this.loading = true;
    const id = Number(this.route.snapshot.paramMap.get("id"));
    const raw = this.projectForm.value;

    // Build a proper payload that matches CreateProjectRequest
    // Assuming CreateProjectRequest expects at least { name: string }
    const payload: any = {
      name: raw.name || "", // ensure string
    };

    // Add optional fields only if they have a value
    if (raw.description) {
      payload.description = raw.description;
    }
    if (raw.dueDate) {
      payload.dueDate = raw.dueDate;
    }

    this.projectService.update(id, payload).subscribe({
      next: () => {
        this.loading = false;
        this.router.navigate(["/projects"]);
      },
      error: (err) => {
        this.loading = false;
        alert("Update failed");
        console.error(err);
      },
    });
  }
}
