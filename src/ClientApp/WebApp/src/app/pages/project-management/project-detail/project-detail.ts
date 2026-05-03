import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslateService } from '@ngx-translate/core';
import { Observable, finalize, forkJoin, switchMap } from 'rxjs';
import { I18N_KEYS } from 'src/app/share/i18n-keys';
import { BaseMatModules, CommonFormModules, CommonModules } from 'src/app/share/shared-modules';
import { ProjectDetailDto, ProjectManagementService, WorkflowDefinitionDto } from 'src/app/services/project-management.service';
import { priorityKeys, projectRoleKeys, projectStatusKeys, today } from '../pm-ui';

@Component({
  selector: 'app-project-detail-page',
  imports: [...CommonModules, ...BaseMatModules, ...CommonFormModules, MatCardModule, MatChipsModule],
  templateUrl: './project-detail.html',
  styleUrl: './project-detail.scss',
})
export class ProjectDetailPage {
  private readonly service = inject(ProjectManagementService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  private readonly snackBar = inject(MatSnackBar);
  private readonly translate = inject(TranslateService);

  readonly i18nKeys = I18N_KEYS;
  readonly projectRoleKeys = projectRoleKeys;
  readonly projectStatusKeys = projectStatusKeys;
  readonly priorityKeys = priorityKeys;
  readonly project = signal<ProjectDetailDto | null>(null);
  readonly workflows = signal<WorkflowDefinitionDto[]>([]);
  readonly isSaving = signal(false);

  readonly iterationForm = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(128)]],
    code: ['', [Validators.required, Validators.maxLength(32)]],
    goal: [''],
    startDate: [today(), Validators.required],
    endDate: [today(14), Validators.required],
  });

  readonly memberForm = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    displayName: ['', [Validators.required, Validators.maxLength(64)]],
    role: [6],
    allocationPercent: [100, [Validators.min(1), Validators.max(100)]],
  });

  readonly taskForm = this.fb.nonNullable.group({
    projectIterationId: ['', Validators.required],
    workflowDefinitionId: [''],
    title: ['', [Validators.required, Validators.maxLength(160)]],
    description: [''],
    priority: [1],
    assigneeEmail: ['', Validators.email],
    dueDate: [today(7)],
    estimateHours: [8, [Validators.min(0)]],
  });

  constructor() {
    this.route.paramMap
      .pipe(
        switchMap(params => {
          const id = params.get('id');
          if (!id) {
            void this.router.navigate(['/project-management/projects']);
          }
          return forkJoin({
            project: this.service.getProject(id ?? ''),
            workflows: this.service.listWorkflows(),
          });
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(({ project, workflows }) => {
        this.project.set(project);
        this.workflows.set(workflows);
        this.taskForm.patchValue({
          projectIterationId: project.iterations[0]?.id ?? '',
          workflowDefinitionId: project.defaultWorkflowDefinitionId ?? workflows[0]?.id ?? '',
        });
      });
  }

  createIteration(): void {
    const project = this.project();
    if (!project || this.iterationForm.invalid) {
      this.iterationForm.markAllAsTouched();
      return;
    }

    this.save(() => this.service.createIteration({ projectItemId: project.id, ...this.iterationForm.getRawValue() }), this.i18nKeys.projectManagement.iterationCreated, () => {
      this.iterationForm.reset({ name: '', code: '', goal: '', startDate: today(), endDate: today(14) });
      this.reload(project.id);
    });
  }

  addMember(): void {
    const project = this.project();
    if (!project || this.memberForm.invalid) {
      this.memberForm.markAllAsTouched();
      return;
    }

    this.save(() => this.service.addProjectMember({ projectItemId: project.id, ...this.memberForm.getRawValue() }), this.i18nKeys.projectManagement.memberAdded, () => {
      this.memberForm.reset({ email: '', displayName: '', role: 6, allocationPercent: 100 });
      this.reload(project.id);
    });
  }

  createTask(): void {
    const project = this.project();
    if (!project || this.taskForm.invalid) {
      this.taskForm.markAllAsTouched();
      return;
    }

    const value = this.taskForm.getRawValue();
    this.save(() => this.service.createWorkItem({
      projectItemId: project.id,
      projectIterationId: value.projectIterationId,
      workflowDefinitionId: value.workflowDefinitionId || null,
      title: value.title,
      description: value.description,
      executionContent: value.description,
      priority: value.priority,
      assigneeEmail: value.assigneeEmail || null,
      dueDate: value.dueDate || null,
      estimateHours: value.estimateHours,
    }), this.i18nKeys.projectManagement.taskCreated, created => {
      this.taskForm.patchValue({ title: '', description: '', assigneeEmail: '', dueDate: today(7), estimateHours: 8 });
      void this.router.navigate(['/project-management/tasks', created.id]);
    });
  }

  exportReport(): void {
    const project = this.project();
    if (!project) {
      return;
    }

    this.service.downloadReport(project.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(blob => {
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.download = `${project.key}-report.xlsx`;
        anchor.click();
        URL.revokeObjectURL(url);
      });
  }

  private reload(projectId: string): void {
    this.service.getProject(projectId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(project => this.project.set(project));
  }

  private save<T>(request: () => Observable<T>, successKey: string, onSuccess: (value: T) => void): void {
    const observable = request();
    this.isSaving.set(true);
    observable.pipe(finalize(() => this.isSaving.set(false)), takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: value => {
          this.snackBar.open(this.translate.instant(successKey), this.translate.instant(this.i18nKeys.common.close), { duration: 3000 });
          onSuccess(value);
        },
        error: error => this.showError(error),
      });
  }

  private showError(error: unknown): void {
    this.snackBar.open(String((error as { detail?: string })?.detail ?? error), this.translate.instant(this.i18nKeys.common.close), { duration: 5000 });
  }
}
