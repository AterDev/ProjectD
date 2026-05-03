import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { FormArray, FormBuilder, Validators } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslateService } from '@ngx-translate/core';
import { finalize } from 'rxjs';
import { I18N_KEYS } from 'src/app/share/i18n-keys';
import { BaseMatModules, CommonFormModules, CommonModules } from 'src/app/share/shared-modules';
import { ProjectManagementService, WorkflowDefinitionDto } from 'src/app/services/project-management.service';
import { projectRoleKeys } from '../pm-ui';

@Component({
  selector: 'app-workflows-page',
  imports: [...CommonModules, ...BaseMatModules, ...CommonFormModules, MatCardModule, MatCheckboxModule],
  templateUrl: './workflows.html',
  styleUrl: './workflows.scss',
})
export class WorkflowsPage {
  private readonly service = inject(ProjectManagementService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);
  private readonly snackBar = inject(MatSnackBar);
  private readonly translate = inject(TranslateService);

  readonly i18nKeys = I18N_KEYS;
  readonly projectRoleKeys = projectRoleKeys;
  readonly workflows = signal<WorkflowDefinitionDto[]>([]);
  readonly isSaving = signal(false);

  readonly workflowForm = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(128)]],
    description: [''],
    isDefault: [false],
    steps: this.fb.array([
      this.createStep(this.translate.instant(I18N_KEYS.projectManagement.defaultStepRequirement), 1),
      this.createStep(this.translate.instant(I18N_KEYS.projectManagement.defaultStepDevelopment), 2),
      this.createStep(this.translate.instant(I18N_KEYS.projectManagement.defaultStepTesting), 3),
    ]),
  });

  get steps(): FormArray {
    return this.workflowForm.controls.steps;
  }

  constructor() {
    this.load();
  }

  load(): void {
    this.service.listWorkflows()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(res => this.workflows.set(res));
  }

  addStep(): void {
    this.steps.push(this.createStep('', this.steps.length + 1));
  }

  removeStep(index: number): void {
    if (this.steps.length > 1) {
      this.steps.removeAt(index);
    }
  }

  createWorkflow(): void {
    if (this.workflowForm.invalid) {
      this.workflowForm.markAllAsTouched();
      this.snackBar.open(this.translate.instant(this.i18nKeys.common.formInvalid), this.translate.instant(this.i18nKeys.common.close), { duration: 4000 });
      return;
    }

    const value = this.workflowForm.getRawValue();
    this.isSaving.set(true);
    this.service.createWorkflow({
      name: value.name,
      description: value.description,
      isDefault: value.isDefault,
      steps: value.steps.map((step, index) => ({ ...step, sort: index + 1 })),
    })
      .pipe(finalize(() => this.isSaving.set(false)), takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.snackBar.open(this.translate.instant(this.i18nKeys.projectManagement.workflowCreated), this.translate.instant(this.i18nKeys.common.close), { duration: 3000 });
          this.workflowForm.reset({ name: '', description: '', isDefault: false });
          this.steps.clear();
          this.addStep();
          this.load();
        },
        error: error => this.showError(error),
      });
  }

  private createStep(name: string, sortOrder: number) {
    return this.fb.nonNullable.group({
      name: [name, [Validators.required, Validators.maxLength(64)]],
      sortOrder: [sortOrder],
      role: [0],
      autoAssignToRole: [true],
    });
  }

  private showError(error: unknown): void {
    this.snackBar.open(String((error as { detail?: string })?.detail ?? error), this.translate.instant(this.i18nKeys.common.close), { duration: 5000 });
  }
}
