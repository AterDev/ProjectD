import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslateService } from '@ngx-translate/core';
import { finalize, forkJoin, switchMap } from 'rxjs';
import { I18N_KEYS } from 'src/app/share/i18n-keys';
import { BaseMatModules, CommonFormModules, CommonModules } from 'src/app/share/shared-modules';
import { ProjectManagementService, WorkItemActivityDto, WorkItemActivityType, WorkItemDto, WorkItemStatus } from 'src/app/services/project-management.service';
import { activityTypeKeys, priorityKeys, today, workItemStatusKeys } from '../pm-ui';

@Component({
  selector: 'app-task-detail-page',
  imports: [...CommonModules, ...BaseMatModules, ...CommonFormModules, MatCardModule, MatChipsModule],
  templateUrl: './task-detail.html',
  styleUrl: './task-detail.scss',
})
export class TaskDetailPage {
  private readonly service = inject(ProjectManagementService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  private readonly snackBar = inject(MatSnackBar);
  private readonly translate = inject(TranslateService);

  readonly i18nKeys = I18N_KEYS;
  readonly priorityKeys = priorityKeys;
  readonly workItemStatusKeys = workItemStatusKeys;
  readonly activityTypeKeys = activityTypeKeys;
  readonly WorkItemStatus = WorkItemStatus;
  readonly task = signal<WorkItemDto | null>(null);
  readonly activities = signal<WorkItemActivityDto[]>([]);
  readonly isSaving = signal(false);

  readonly executionForm = this.fb.nonNullable.group({
    executionContent: ['', Validators.required],
  });
  readonly commentForm = this.fb.nonNullable.group({
    content: ['', Validators.required],
  });
  readonly timeForm = this.fb.nonNullable.group({
    workDate: [today(), Validators.required],
    hours: [1, [Validators.required, Validators.min(0.25)]],
    description: [''],
  });

  constructor() {
    this.route.paramMap
      .pipe(
        switchMap(params => this.loadData(params.get('taskId') ?? '')),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(({ task, activities }) => {
        this.task.set(task);
        this.activities.set(activities);
        this.executionForm.patchValue({ executionContent: task.executionContent ?? '' });
      });
  }

  move(status: WorkItemStatus): void {
    const task = this.task();
    if (!task) {
      return;
    }

    this.service.moveWorkItem(task.id, status)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: () => this.reload(task.id), error: error => this.showError(error) });
  }

  saveExecution(): void {
    const task = this.task();
    if (!task || this.executionForm.invalid) {
      this.executionForm.markAllAsTouched();
      return;
    }

    this.isSaving.set(true);
    this.service.updateExecution(task.id, this.executionForm.getRawValue())
      .pipe(finalize(() => this.isSaving.set(false)), takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.snackBar.open(this.translate.instant(this.i18nKeys.projectManagement.executionSaved), this.translate.instant(this.i18nKeys.common.close), { duration: 3000 });
          this.reload(task.id);
        },
        error: error => this.showError(error),
      });
  }

  addComment(): void {
    const task = this.task();
    if (!task || this.commentForm.invalid) {
      this.commentForm.markAllAsTouched();
      return;
    }

    this.service.addActivity(task.id, { type: WorkItemActivityType.Comment, content: this.commentForm.controls.content.value })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.snackBar.open(this.translate.instant(this.i18nKeys.projectManagement.commentAdded), this.translate.instant(this.i18nKeys.common.close), { duration: 3000 });
          this.commentForm.reset({ content: '' });
          this.reload(task.id);
        },
        error: error => this.showError(error),
      });
  }

  logTime(): void {
    const task = this.task();
    if (!task || this.timeForm.invalid) {
      this.timeForm.markAllAsTouched();
      return;
    }

    this.service.logTime({
      workItemId: task.id,
      userEmail: localStorage.getItem('email') ?? localStorage.getItem('username') ?? null,
      ...this.timeForm.getRawValue(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.snackBar.open(this.translate.instant(this.i18nKeys.projectManagement.timeLogged), this.translate.instant(this.i18nKeys.common.close), { duration: 3000 });
          this.timeForm.reset({ workDate: today(), hours: 1, description: '' });
          this.reload(task.id);
        },
        error: error => this.showError(error),
      });
  }

  uploadImage(event: Event): void {
    const task = this.task();
    const input = event.target as HTMLInputElement;
    const file = input.files?.item(0);
    if (!task || !file) {
      return;
    }

    this.service.uploadImage(file, task.id)
      .pipe(
        switchMap(result => this.service.addActivity(task.id, {
          type: WorkItemActivityType.Attachment,
          content: file.name,
          attachmentPath: result.filePath,
          attachmentUrl: result.url,
        })),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.snackBar.open(this.translate.instant(this.i18nKeys.projectManagement.imageUploaded), this.translate.instant(this.i18nKeys.common.close), { duration: 3000 });
          input.value = '';
          this.reload(task.id);
        },
        error: error => this.showError(error),
      });
  }

  backToProject(): void {
    const task = this.task();
    void this.router.navigate(task ? ['/project-management/projects', task.projectItemId] : ['/project-management/projects']);
  }

  private reload(taskId: string): void {
    this.loadData(taskId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(({ task, activities }) => {
        this.task.set(task);
        this.activities.set(activities);
        this.executionForm.patchValue({ executionContent: task.executionContent ?? '' });
      });
  }

  private loadData(taskId: string) {
    return forkJoin({
      task: this.service.getWorkItem(taskId),
      activities: this.service.listActivities(taskId),
    });
  }

  private showError(error: unknown): void {
    this.snackBar.open(String((error as { detail?: string })?.detail ?? error), this.translate.instant(this.i18nKeys.common.close), { duration: 5000 });
  }
}
