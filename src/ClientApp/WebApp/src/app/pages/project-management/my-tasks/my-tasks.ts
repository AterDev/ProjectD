import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslateService } from '@ngx-translate/core';
import { finalize, forkJoin, map, of, switchMap } from 'rxjs';
import { I18N_KEYS } from 'src/app/share/i18n-keys';
import { CommonModules, BaseMatModules } from 'src/app/share/shared-modules';
import { ProjectManagementService, WorkItemDto, WorkItemStatus } from 'src/app/services/project-management.service';
import { priorityKeys, workItemStatusKeys } from '../pm-ui';

@Component({
  selector: 'app-my-tasks-page',
  imports: [...CommonModules, ...BaseMatModules, MatCardModule, MatChipsModule],
  templateUrl: './my-tasks.html',
  styleUrl: './my-tasks.scss',
})
export class MyTasksPage {
  private readonly service = inject(ProjectManagementService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snackBar = inject(MatSnackBar);
  private readonly translate = inject(TranslateService);

  readonly i18nKeys = I18N_KEYS;
  readonly priorityKeys = priorityKeys;
  readonly workItemStatusKeys = workItemStatusKeys;
  readonly WorkItemStatus = WorkItemStatus;
  readonly isLoading = signal(false);
  readonly tasks = signal<WorkItemDto[]>([]);
  readonly openTasks = computed(() => this.tasks().filter(task => task.status !== WorkItemStatus.Done));
  readonly doneTasks = computed(() => this.tasks().filter(task => task.status === WorkItemStatus.Done));

  constructor() {
    this.load();
  }

  load(): void {
    const assigneeEmail = (localStorage.getItem('email') ?? localStorage.getItem('username') ?? '').toLowerCase();
    if (!assigneeEmail) {
      this.tasks.set([]);
      return;
    }

    const pageSize = 100;
    this.isLoading.set(true);
    this.service.listWorkItems({ assigneeEmail, pageIndex: 1, pageSize })
      .pipe(
        switchMap(firstPage => {
          const pageCount = Math.ceil(firstPage.count / pageSize);
          if (pageCount <= 1) {
            return of(firstPage.data);
          }

          const requests = Array.from({ length: pageCount - 1 }, (_, index) =>
            this.service.listWorkItems({ assigneeEmail, pageIndex: index + 2, pageSize })
          );
          return forkJoin(requests).pipe(map(pages => [firstPage.data, ...pages.map(page => page.data)].flat()));
        }),
        finalize(() => this.isLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: tasks => this.tasks.set(tasks),
        error: error => this.showError(error),
      });
  }

  moveTask(task: WorkItemDto, status: WorkItemStatus): void {
    this.service.moveWorkItem(task.id, status)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.load(),
        error: error => this.showError(error),
      });
  }

  private showError(error: unknown): void {
    this.snackBar.open(String((error as { detail?: string })?.detail ?? error), this.translate.instant(this.i18nKeys.common.close), { duration: 5000 });
  }
}
