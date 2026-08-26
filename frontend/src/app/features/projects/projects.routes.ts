import { Routes } from "@angular/router";
import { roleGuard } from "../../core/guards/role.guard";

export const PROJECTS_ROUTES: Routes = [
  {
    path: "",
    loadComponent: () =>
      import("./project-list/project-list.component").then(
        (m) => m.ProjectListComponent,
      ),
  },
  {
    // Must come before ':id' — otherwise 'new' is matched as a project id
    // and ProjectDetailComponent tries to load a non-existent project.
    path: "new",
    canActivate: [roleGuard(["Admin", "ProjectManager"])],
    loadComponent: () =>
      import("./project-form/project-form.component").then(
        (m) => m.ProjectFormComponent,
      ),
  },
  {
    path: ":id",
    loadComponent: () =>
      import("./project-detail/project-detail.component").then(
        (m) => m.ProjectDetailComponent,
      ),
  },
  {
    path: "edit/:id",
    loadComponent: () =>
      import("./project-edit/project-edit.component").then(
        (m) => m.ProjectEditComponent,
      ),
  },
];
