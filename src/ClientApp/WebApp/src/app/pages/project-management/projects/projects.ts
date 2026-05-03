import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslateService } from '@ngx-translate/core';
import { finalize } from 'rxjs';
import { I18N_KEYS } from 'src/app/share/i18n-keys';
import { CommonModules, BaseMatModules, CommonFormModules } from 'src/app/share/shared-modules';
import { ProjectListItemDto, ProjectManagementService } from 'src/app/services/project-management.service';
import { progress, projectStatusKeys, today } from '../pm-ui';

@Component({
  selector: 'app-projects-page',
  imports: [...CommonModules, ...BaseMatModules, ...CommonFormModules, MatCardModule],
  templateUrl: './projects.html',
  styleUrl: './projects.scss',
})
export class ProjectsPage {
  private readonly service = inject(ProjectManagementService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);
  private readonly snackBar = inject(MatSnackBar);
  private readonly translate = inject(TranslateService);

  readonly i18nKeys = I18N_KEYS;
  readonly projectStatusKeys = projectStatusKeys;
  readonly projects = signal<ProjectListItemDto[]>([]);
  readonly keyword = signal('');
  readonly isSaving = signal(false);
  readonly visibleProjects = computed(() => {
    const keyword = this.keyword().trim().toLowerCase();
    return keyword
      ? this.projects().filter(project => [project.name, project.key, project.ownerEmail].some(value => value?.toLowerCase().includes(keyword)))
      : this.projects();
  });

  readonly projectForm = this.fb.nonNullable.group({
    key: ['', [Validators.required, Validators.maxLength(32)]],
    name: ['', [Validators.required, Validators.maxLength(128)]],
    ownerEmail: ['', [Validators.required, Validators.email]],
    plannedStartDate: [today(), Validators.required],
    plannedEndDate: [today(30), Validators.required],
    budget: [0, [Validators.min(0)]],
    estimatedDays: [30, [Validators.min(1)]],
    description: [''],
  });

  constructor() {
    this.load();
  }

  load(): void {
    this.service.listProjects('', 1, 100)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(res => this.projects.set(res.data));
  }

  projectProgress(project: ProjectListItemDto): number {
    return progress(project.doneWorkItemCount, project.workItemCount);
  }

  createProject(): void {
    if (this.projectForm.invalid) {
      this.projectForm.markAllAsTouched();
      this.snackBar.open(this.translate.instant(this.i18nKeys.common.formInvalid), this.translate.instant(this.i18nKeys.common.close), { duration: 4000 });
      return;
    }

    this.isSaving.set(true);
    this.service.createProject({ ...this.projectForm.getRawValue(), defaultWorkflowDefinitionId: null })
      .pipe(finalize(() => this.isSaving.set(false)), takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.snackBar.open(this.translate.instant(this.i18nKeys.projectManagement.projectCreated), this.translate.instant(this.i18nKeys.common.close), { duration: 3000 });
          this.projectForm.reset({ key: '', name: '', ownerEmail: '', plannedStartDate: today(), plannedEndDate: today(30), budget: 0, estimatedDays: 30, description: '' });
          this.load();
        },
        error: error => this.showError(error),
      });
  }

  private showError(error: unknown): void {
    this.snackBar.open(String((error as { detail?: string })?.detail ?? error), this.translate.instant(this.i18nKeys.common.close), { duration: 5000 });
  }
}
