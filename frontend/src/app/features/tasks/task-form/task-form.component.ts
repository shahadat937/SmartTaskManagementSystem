import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TaskService } from '../../../core/services/task.service';
import { ProjectService } from '../../../core/services/project.service';
import { Project } from '../../../core/models/project.models';

@Component({
  selector: 'app-task-form',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './task-form.component.html',
  styleUrl: './task-form.component.css'
})
export class TaskFormComponent implements OnInit {
  private fb = inject(FormBuilder);
  private taskService = inject(TaskService);
  private projectService = inject(ProjectService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  saving = false;
  improving = false;
  loadingProjects = true;
  errorMessage = '';
  projects: Project[] = [];

  form = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.maxLength(4000)]],
    projectId: [0, [Validators.required, Validators.min(1)]],
    priority: ['Medium', [Validators.required]],
    dueDate: ['']
  });

  ngOnInit(): void {
    // Pull enough projects to populate the dropdown in one page; a real app
    // with hundreds of projects would want a searchable/typeahead select instead.
    this.projectService.getAll({ pageSize: 100, sortBy: 'name' }).subscribe({
      next: (res) => {
        this.projects = res.data.items;
        this.loadingProjects = false;

        // Pre-select a project if navigated here with ?projectId=123 (e.g. from a project's detail page)
        const preselected = Number(this.route.snapshot.queryParamMap.get('projectId'));
        if (preselected && this.projects.some(p => p.id === preselected)) {
          this.form.controls.projectId.setValue(preselected);
        }
      },
      error: () => { this.loadingProjects = false; }
    });
  }

  // Calls the AI endpoint to rewrite the current description, then replaces
  // the form value with the improved text. The user can still edit it further
  // before saving — the AI suggestion is never submitted silently.
  improveWithAi(): void {
    const raw = this.form.controls.description.value;
    if (!raw?.trim()) return;

    this.improving = true;
    this.taskService.improveDescription(raw).subscribe({
      next: (res) => {
        this.form.controls.description.setValue(res.data.improvedDescription);
        this.improving = false;
      },
      error: () => { this.improving = false; }
    });
  }

  submit(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.saving = true;
    const value = this.form.getRawValue();
    this.taskService.create({
      title: value.title,
      description: value.description,
      projectId: value.projectId,
      priority: value.priority as any,
      dueDate: value.dueDate || null
    }).subscribe({
      next: () => this.router.navigate(['/tasks']),
      error: (err) => { this.saving = false; this.errorMessage = err?.error?.message ?? 'Could not create task.'; }
    });
  }
}
