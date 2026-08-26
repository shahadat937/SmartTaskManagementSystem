import { CommonModule } from "@angular/common";
import { Component, OnInit, inject } from "@angular/core";
import { AuthService } from "../../core/services/auth.service";
import {
  DashboardService,
  DashboardStats,
} from "../../core/services/dashboard.service";

@Component({
  selector: "app-dashboard",
  standalone: true,
  imports: [CommonModule],
  templateUrl: "./dashboard.component.html",
  styleUrl: "./dashboard.component.css",
})
export class DashboardComponent implements OnInit {
  private dashboardService = inject(DashboardService);
  authService = inject(AuthService);

  stats?: DashboardStats;
  loading = true;

  ngOnInit(): void {
    this.dashboardService.getStats().subscribe({
      next: (res) => {
        this.stats = res.data;
        this.loading = false;
      },
      error: () => {
        this.loading = false;
      },
    });
  }
  // Add these for trackBy (improves performance)
  trackByKey(index: number, item: any): string {
    return item.key;
  }

  trackByTask(index: number, task: any): number {
    return task.id; // assuming each task has a unique id
  }

  // If you want the refresh button to actually work:
  refresh(): void {
    if (!this.loading) {
      this.loading = true;
      this.dashboardService.getStats().subscribe({
        next: (res) => {
          this.stats = res.data;
          this.loading = false;
        },
        error: () => {
          this.loading = false;
        },
      });
    }
  }
}
