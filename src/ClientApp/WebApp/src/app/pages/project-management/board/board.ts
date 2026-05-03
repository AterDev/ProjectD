import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatSnackBar } from '@angular/material/snack-bar';
import { forkJoin } from 'rxjs';
import { I18N_KEYS } from 'src/app/share/i18n-keys';
import { BaseMatModules, CommonFormModules, CommonModules } from 'src/app/share/shared-modules';
import { ProjectListItemDto, ProjectManagementService, WorkItemDto, WorkItemStatus } from 'src/app/services/project-management.service';
import { priorityKeys, workItemStatusKeys } from '../pm-ui';

@Component({
  selector: 'app-project-board-page',
  imports: [...CommonModules, ...BaseMatModules, ...CommonFormModules, MatCardModule, MatChipsModule],
  templateUrl: './board.html',
  styleUrl: './board.scss',
})
export class ProjectBoardPage {
  private readonly service = inject(ProjectManagementService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);

  readonly i18nKeys = I18N_KEYS;
  readonly priorityKeys = priorityKeys;
  readonly workItemStatusKeys = workItemStatusKeys;
  readonly WorkItemStatus = WorkItemStatus;
  readonly projects = signal<ProjectListItemDto[]>([]);
  readonly selectedProjectId = signal<string | null>(null);
  readonly tasks = signal<WorkItemDto[]>([]);
  readonly selectedProject = computed(() => this.projects().find(project => project.id === this.selectedProjectId()) ?? null);
  readonly columns = [
    WorkItemStatus.Todo,
    WorkItemStatus.InProgress,
    WorkItemStatus.InReview,
    WorkItemStatus.Blocked,
    WorkItemStatus.Done,
  ];

  constructor() {
    this.load();
  }

  tasksByStatus(status: WorkItemStatus): WorkItemDto[] {
    return this.tasks().filter(task => task.status === status);
  }

  changeProject(projectId: string): void {
    this.selectedProjectId.set(projectId);
    void this.router.navigate(['/project-management/projects', projectId, 'board']);
    this.loadTasks(projectId);
  }

  moveTask(task: WorkItemDto, status: WorkItemStatus): void {
    this.service.moveWorkItem(task.id, status)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.loadTasks(task.projectItemId),
        error: error => this.showError(error),
      });
  }

  private load(): void {
    forkJoin({ projects: this.service.listProjects('', 1, 100) })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(({ projects }) => {
        const routeProjectId = this.route.snapshot.paramMap.get('id');
        const selectedId = routeProjectId ?? projects.data[0]?.id ?? null;
        this.projects.set(projects.data);
        this.selectedProjectId.set(selectedId);
        if (selectedId) {
          this.loadTasks(selectedId);
        }
      });
  }

  private loadTasks(projectId: string): void {
    this.service.listWorkItems({ projectItemId: projectId, pageIndex: 1, pageSize: 200 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(res => this.tasks.set(res.data));
  }

  private showError(error: unknown): void {
    this.snackBar.open(String((error as { detail?: string })?.detail ?? error), 'Close', { duration: 5000 });
  }
}
