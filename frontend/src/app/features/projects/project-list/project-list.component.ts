import { CommonModule } from "@angular/common";
import { Component, inject, OnInit } from "@angular/core";
import { FormsModule } from "@angular/forms";
import { RouterLink } from "@angular/router";
import { debounceTime, Subject } from "rxjs";
import { Project } from "../../../core/models/project.models";
import { AuthService } from "../../../core/services/auth.service";
import { ProjectService } from "../../../core/services/project.service";

@Component({
  selector: "app-project-list",
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: "./project-list.component.html",
  styleUrl: "./project-list.component.css",
})
export class ProjectListComponent implements OnInit {
  private projectService = inject(ProjectService);
  authService = inject(AuthService);

  projects: Project[] = [];
  totalCount = 0;
  pageNumber = 1;
  pageSize = 10;
  searchTerm = "";
  loading = true;

  private search$ = new Subject<string>();

  ngOnInit(): void {
    console.log("User role:", this.authService.currentUser()?.role);
    console.log(
      "Is Admin or PM?",
      this.authService.hasRole(["Admin", "ProjectManager"]),
    );
    this.load();
    this.search$.pipe(debounceTime(350)).subscribe((term) => {
      this.searchTerm = term;
      this.pageNumber = 1;
      this.load();
    });
  }

  onSearchChange(term: string): void {
    this.search$.next(term);
  }
  // ✅ Fixed methods
  isOverdue(dueDate: string | undefined): boolean {
    if (!dueDate) return false;
    return new Date(dueDate) < new Date();
  }

  clearSearch(): void {
    this.searchTerm = "";
    this.pageNumber = 1;
    this.load(); // reload without search filter
  }
  load(): void {
    this.loading = true;
    this.projectService
      .getAll({
        pageNumber: this.pageNumber,
        pageSize: this.pageSize,
        searchTerm: this.searchTerm,
      })
      .subscribe({
        next: (res) => {
          this.projects = res.data.items;
          this.totalCount = res.data.totalCount;
          this.loading = false;
        },
        error: () => {
          this.loading = false;
        },
      });
  }

  goToPage(page: number): void {
    this.pageNumber = page;
    this.load();
  }

  get totalPages(): number {
    return Math.ceil(this.totalCount / this.pageSize);
  }

  delete(id: number): void {
    if (!confirm("Delete this project?")) return;
    this.projectService.delete(id).subscribe(() => this.load());
  }
  get canManage(): boolean {
    const result = this.authService.hasRole(["Admin", "ProjectManager"]);
    return result;
  }
}
