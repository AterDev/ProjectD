import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Component, computed, DestroyRef, inject, SecurityContext, signal } from '@angular/core';
import { DomSanitizer } from '@angular/platform-browser';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatChipsModule } from '@angular/material/chips';
import { MatDividerModule } from '@angular/material/divider';
import { MatMenuModule } from '@angular/material/menu';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTabsModule } from '@angular/material/tabs';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { finalize, startWith } from 'rxjs';
import { I18N_KEYS } from 'src/app/share/i18n-keys';
import { CommonFormModules, CommonListModules } from 'src/app/share/shared-modules';
import {
  DashboardDto,
  ProjectCreateDto,
  ProjectDetailDto,
  ProjectListItemDto,
  ProjectManagementService,
  ProjectRole,
  ProjectStatus,
  TimeEntryCreateDto,
  WorkItemActivityCreateDto,
  WorkItemActivityDto,
  WorkItemActivityType,
  WorkItemCreateDto,
  WorkItemDto,
  WorkItemExecutionUpdateDto,
  WorkItemPriority,
  WorkItemStatus,
  WorkflowCreateDto,
  WorkflowDefinitionDto,
  WorkflowStepDto,
} from 'src/app/services/project-management.service';

type EditorTarget = 'taskDescription' | 'taskExecution' | 'selectedExecution' | 'comment';

@Component({
  selector: 'app-project-management-index',
  imports: [
    ...CommonFormModules,
    ...CommonListModules,
    MatCardModule,
    MatCheckboxModule,
    MatChipsModule,
    MatDividerModule,
    MatMenuModule,
    MatTabsModule,
    TranslateModule,
  ],
  templateUrl: './index.html',
  styleUrl: './index.scss'
})
export class Index {
  private readonly service = inject(ProjectManagementService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly sanitizer = inject(DomSanitizer);

  readonly i18nKeys = I18N_KEYS;
  readonly ProjectStatus = ProjectStatus;
  readonly ProjectRole = ProjectRole;
  readonly WorkItemStatus = WorkItemStatus;
  readonly WorkItemPriority = WorkItemPriority;
  readonly WorkItemActivityType = WorkItemActivityType;

  readonly projectStatusKeys = [
    I18N_KEYS.projectManagement.statusPlanning,
    I18N_KEYS.projectManagement.statusActive,
    I18N_KEYS.projectManagement.statusPaused,
    I18N_KEYS.projectManagement.statusCompleted,
    I18N_KEYS.projectManagement.statusArchived,
  ];

  readonly projectRoleKeys = [
    I18N_KEYS.projectManagement.roleOwner,
    I18N_KEYS.projectManagement.roleManager,
    I18N_KEYS.projectManagement.roleDeveloper,
    I18N_KEYS.projectManagement.roleTester,
    I18N_KEYS.projectManagement.roleReviewer,
    I18N_KEYS.projectManagement.roleViewer,
    I18N_KEYS.projectManagement.roleMember,
  ];

  readonly priorityKeys = [
    I18N_KEYS.projectManagement.priorityLow,
    I18N_KEYS.projectManagement.priorityMedium,
    I18N_KEYS.projectManagement.priorityHigh,
    I18N_KEYS.projectManagement.priorityCritical,
  ];

  readonly workItemStatusKeys = [
    I18N_KEYS.projectManagement.todo,
    I18N_KEYS.projectManagement.inProgress,
    I18N_KEYS.projectManagement.review,
    I18N_KEYS.projectManagement.done,
    I18N_KEYS.projectManagement.blocked,
  ];

  readonly activityTypeKeys = [
    I18N_KEYS.projectManagement.activityComment,
    I18N_KEYS.projectManagement.activityExecution,
    I18N_KEYS.projectManagement.activityStatusChanged,
    I18N_KEYS.projectManagement.activityAttachment,
  ];

  readonly isLoading = signal(false);
  readonly isUploading = signal(false);
  readonly keyword = signal('');
  readonly dashboard = signal<DashboardDto | null>(null);
  readonly projects = signal<ProjectListItemDto[]>([]);
  readonly workflows = signal<WorkflowDefinitionDto[]>([]);
  readonly selectedProject = signal<ProjectDetailDto | null>(null);
  readonly workItems = signal<WorkItemDto[]>([]);
  readonly selectedWorkItem = signal<WorkItemDto | null>(null);
  readonly activities = signal<WorkItemActivityDto[]>([]);
  readonly workflowSteps = signal<WorkflowStepDto[]>(this.createDefaultWorkflowSteps());
  readonly taskDescriptionPreviewHtml = signal('');
  readonly taskExecutionPreviewHtml = signal('');
  readonly selectedExecutionPreviewHtml = signal('');
  readonly commentPreviewHtml = signal('');

  readonly projectRows = computed(() => this.projects().map(project => ({
    ...project,
    progress: project.workItemCount === 0 ? 0 : Math.round(project.doneWorkItemCount * 100 / project.workItemCount),
  })));

  readonly todoItems = computed(() => this.workItems().filter(item => item.status === WorkItemStatus.Todo));
  readonly inProgressItems = computed(() => this.workItems().filter(item => item.status === WorkItemStatus.InProgress));
  readonly reviewItems = computed(() => this.workItems().filter(item => item.status === WorkItemStatus.InReview));
  readonly doneItems = computed(() => this.workItems().filter(item => item.status === WorkItemStatus.Done));

  readonly displayedProjectColumns = ['key', 'name', 'status', 'budget', 'progress', 'actions'];

  readonly projectForm = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(120)] }),
    key: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(32)] }),
    budget: new FormControl(0, { nonNullable: true, validators: [Validators.min(0)] }),
    plannedStartDate: new FormControl(this.today(), { nonNullable: true, validators: [Validators.required] }),
    plannedEndDate: new FormControl(this.today(30), { nonNullable: true, validators: [Validators.required] }),
    ownerEmail: new FormControl('', { nonNullable: true, validators: [Validators.email] }),
    description: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(1000)] }),
    defaultWorkflowDefinitionId: new FormControl('', { nonNullable: true }),
  });

  readonly iterationForm = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(120)] }),
    code: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(32)] }),
    startDate: new FormControl(this.today(), { nonNullable: true, validators: [Validators.required] }),
    endDate: new FormControl(this.today(14), { nonNullable: true, validators: [Validators.required] }),
    goal: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(1000)] }),
  });

  readonly memberForm = new FormGroup({
    email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
    displayName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(120)] }),
    role: new FormControl(ProjectRole.Member, { nonNullable: true }),
    allocationPercent: new FormControl(100, { nonNullable: true, validators: [Validators.min(0), Validators.max(100)] }),
  });

  readonly workflowForm = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(120)] }),
    description: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(1000)] }),
    isDefault: new FormControl(false, { nonNullable: true }),
  });

  readonly taskForm = new FormGroup({
    title: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(160)] }),
    iterationId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    workflowDefinitionId: new FormControl('', { nonNullable: true }),
    priority: new FormControl(WorkItemPriority.Medium, { nonNullable: true }),
    assigneeEmail: new FormControl('', { nonNullable: true, validators: [Validators.email] }),
    estimateHours: new FormControl(8, { nonNullable: true, validators: [Validators.min(0)] }),
    dueDate: new FormControl('', { nonNullable: true }),
    description: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(2000)] }),
    executionContent: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(4000)] }),
  });

  readonly executionForm = new FormGroup({
    executionContent: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(4000)] }),
  });

  readonly commentForm = new FormGroup({
    content: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(4000)] }),
  });

  readonly timeEntryForm = new FormGroup({
    workDate: new FormControl(this.today(), { nonNullable: true, validators: [Validators.required] }),
    hours: new FormControl(1, { nonNullable: true, validators: [Validators.required, Validators.min(0.1), Validators.max(24)] }),
    description: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(1000)] }),
  });

  constructor() {
    this.bindMarkdownPreview(this.taskDescription, this.taskDescriptionPreviewHtml);
    this.bindMarkdownPreview(this.taskExecutionContent, this.taskExecutionPreviewHtml);
    this.bindMarkdownPreview(this.selectedExecutionContent, this.selectedExecutionPreviewHtml);
    this.bindMarkdownPreview(this.commentContent, this.commentPreviewHtml);
    this.loadAll();
  }

  get projectName() { return this.projectForm.controls.name; }
  get projectKey() { return this.projectForm.controls.key; }
  get projectBudget() { return this.projectForm.controls.budget; }
  get projectStartDate() { return this.projectForm.controls.plannedStartDate; }
  get projectEndDate() { return this.projectForm.controls.plannedEndDate; }
  get projectOwnerEmail() { return this.projectForm.controls.ownerEmail; }
  get projectDescription() { return this.projectForm.controls.description; }
  get projectDefaultWorkflowDefinitionId() { return this.projectForm.controls.defaultWorkflowDefinitionId; }

  get iterationName() { return this.iterationForm.controls.name; }
  get iterationCode() { return this.iterationForm.controls.code; }
  get iterationStartDate() { return this.iterationForm.controls.startDate; }
  get iterationEndDate() { return this.iterationForm.controls.endDate; }
  get iterationGoal() { return this.iterationForm.controls.goal; }

  get memberEmail() { return this.memberForm.controls.email; }
  get memberDisplayName() { return this.memberForm.controls.displayName; }
  get memberRole() { return this.memberForm.controls.role; }
  get memberAllocationPercent() { return this.memberForm.controls.allocationPercent; }

  get workflowName() { return this.workflowForm.controls.name; }
  get workflowDescription() { return this.workflowForm.controls.description; }
  get workflowIsDefault() { return this.workflowForm.controls.isDefault; }

  get taskTitle() { return this.taskForm.controls.title; }
  get taskIterationId() { return this.taskForm.controls.iterationId; }
  get taskWorkflowDefinitionId() { return this.taskForm.controls.workflowDefinitionId; }
  get taskPriority() { return this.taskForm.controls.priority; }
  get taskAssigneeEmail() { return this.taskForm.controls.assigneeEmail; }
  get taskEstimateHours() { return this.taskForm.controls.estimateHours; }
  get taskDueDate() { return this.taskForm.controls.dueDate; }
  get taskDescription() { return this.taskForm.controls.description; }
  get taskExecutionContent() { return this.taskForm.controls.executionContent; }

  get selectedExecutionContent() { return this.executionForm.controls.executionContent; }
  get commentContent() { return this.commentForm.controls.content; }
  get timeWorkDate() { return this.timeEntryForm.controls.workDate; }
  get timeHours() { return this.timeEntryForm.controls.hours; }
  get timeDescription() { return this.timeEntryForm.controls.description; }

  loadAll(): void {
    this.loadDashboard();
    this.loadWorkflows();
    this.searchProjects();
  }

  loadDashboard(): void {
    this.service.getDashboard()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(res => this.dashboard.set(res));
  }

  loadWorkflows(): void {
    this.service.listWorkflows()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(res => this.workflows.set(res));
  }

  searchProjects(): void {
    const selectedProjectId = this.selectedProject()?.id ?? null;
    this.isLoading.set(true);
    this.service.listProjects(this.keyword())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe({
        next: res => {
          this.projects.set(res.data);
          const nextProjectId = selectedProjectId && res.data.some(project => project.id === selectedProjectId)
            ? selectedProjectId
            : res.data[0]?.id;

          if (nextProjectId) {
            this.selectProject(nextProjectId, this.selectedWorkItem()?.id ?? undefined);
          } else {
            this.selectedProject.set(null);
            this.workItems.set([]);
            this.selectedWorkItem.set(null);
            this.activities.set([]);
          }
        },
        error: error => this.showApiError(error),
      });
  }

  selectProject(id: string, selectedWorkItemId?: string): void {
    this.service.getProject(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: project => {
          this.selectedProject.set(project);
          this.taskIterationId.setValue(project.iterations[0]?.id ?? '');
          this.taskWorkflowDefinitionId.setValue(project.defaultWorkflowDefinitionId ?? '');
          this.loadWorkItems(id, selectedWorkItemId);
        },
        error: error => this.showApiError(error),
      });
  }

  createProject(): void {
    if (this.projectForm.invalid) {
      this.showSnack(this.i18nKeys.common.formInvalid);
      return;
    }

    const dto: ProjectCreateDto = {
      name: this.projectName.value,
      key: this.projectKey.value,
      budget: this.projectBudget.value,
      plannedStartDate: this.projectStartDate.value,
      plannedEndDate: this.projectEndDate.value,
      estimatedDays: this.calculateDays(this.projectStartDate.value, this.projectEndDate.value),
      ownerEmail: this.projectOwnerEmail.value || null,
      description: this.projectDescription.value || null,
      defaultWorkflowDefinitionId: this.projectDefaultWorkflowDefinitionId.value || null,
    };

    this.service.createProject(dto)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: project => {
          this.resetProjectForm();
          this.showSnack(this.i18nKeys.projectManagement.projectCreated);
          this.selectedProject.set(project);
          this.loadAll();
        },
        error: error => this.showApiError(error),
      });
  }

  createIteration(): void {
    const project = this.selectedProject();
    if (!project || this.iterationForm.invalid) {
      this.showSnack(this.i18nKeys.common.formInvalid);
      return;
    }

    this.service.createIteration({
      projectItemId: project.id,
      name: this.iterationName.value,
      code: this.iterationCode.value,
      startDate: this.iterationStartDate.value,
      endDate: this.iterationEndDate.value,
      goal: this.iterationGoal.value || null,
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.iterationForm.reset({
            name: '',
            code: '',
            startDate: this.today(),
            endDate: this.today(14),
            goal: '',
          });
          this.showSnack(this.i18nKeys.projectManagement.iterationCreated);
          this.selectProject(project.id);
        },
        error: error => this.showApiError(error),
      });
  }

  addMember(): void {
    const project = this.selectedProject();
    if (!project || this.memberForm.invalid) {
      this.showSnack(this.i18nKeys.common.formInvalid);
      return;
    }

    this.service.addProjectMember({
      projectItemId: project.id,
      email: this.memberEmail.value,
      displayName: this.memberDisplayName.value,
      role: this.memberRole.value,
      allocationPercent: this.memberAllocationPercent.value,
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.memberForm.reset({
            email: '',
            displayName: '',
            role: ProjectRole.Member,
            allocationPercent: 100,
          });
          this.showSnack(this.i18nKeys.projectManagement.memberAdded);
          this.selectProject(project.id);
        },
        error: error => this.showApiError(error),
      });
  }

  createWorkflow(): void {
    if (this.workflowForm.invalid || this.hasInvalidWorkflowSteps()) {
      this.showSnack(this.i18nKeys.common.formInvalid);
      return;
    }

    const dto: WorkflowCreateDto = {
      name: this.workflowName.value,
      description: this.workflowDescription.value || null,
      isDefault: this.workflowIsDefault.value,
      steps: this.workflowSteps().map((step, index) => ({
        ...step,
        sort: index + 1,
      })),
    };

    this.service.createWorkflow(dto)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: workflow => {
          this.showSnack(this.i18nKeys.projectManagement.workflowCreated);
          this.workflowForm.reset({ name: '', description: '', isDefault: false });
          this.workflowSteps.set(this.createDefaultWorkflowSteps());
          this.loadWorkflows();
          this.projectDefaultWorkflowDefinitionId.setValue(workflow.id);
        },
        error: error => this.showApiError(error),
      });
  }

  createTask(): void {
    const project = this.selectedProject();
    if (!project || this.taskForm.invalid) {
      this.showSnack(this.i18nKeys.common.formInvalid);
      return;
    }

    const dto: WorkItemCreateDto = {
      projectItemId: project.id,
      projectIterationId: this.taskIterationId.value,
      workflowDefinitionId: this.taskWorkflowDefinitionId.value || null,
      title: this.taskTitle.value,
      description: this.taskDescription.value || null,
      executionContent: this.taskExecutionContent.value || null,
      priority: this.taskPriority.value,
      assigneeEmail: this.taskAssigneeEmail.value || null,
      dueDate: this.taskDueDate.value || null,
      estimateHours: this.taskEstimateHours.value,
    };

    this.service.createWorkItem(dto)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: item => {
          this.resetTaskForm(project.defaultWorkflowDefinitionId ?? '');
          this.showSnack(this.i18nKeys.projectManagement.taskCreated);
          this.loadWorkItems(project.id, item.id);
          this.loadDashboard();
        },
        error: error => this.showApiError(error),
      });
  }

  moveTask(item: WorkItemDto, status: WorkItemStatus): void {
    this.service.moveWorkItem(item.id, status)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          const project = this.selectedProject();
          if (project) {
            this.loadWorkItems(project.id, item.id);
            this.loadDashboard();
          }
        },
        error: error => this.showApiError(error),
      });
  }

  selectWorkItem(id: string): void {
    this.service.getWorkItem(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: item => {
          this.selectedWorkItem.set(item);
          this.activities.set(item.activities ?? []);
          this.executionForm.reset({ executionContent: item.executionContent ?? '' });
          this.commentForm.reset({ content: '' });
          this.timeEntryForm.reset({ workDate: this.today(), hours: 1, description: '' });
        },
        error: error => this.showApiError(error),
      });
  }

  saveExecution(): void {
    const item = this.selectedWorkItem();
    if (!item || this.executionForm.invalid) {
      this.showSnack(this.i18nKeys.common.formInvalid);
      return;
    }

    const dto: WorkItemExecutionUpdateDto = { executionContent: this.selectedExecutionContent.value };
    this.service.updateExecution(item.id, dto)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.showSnack(this.i18nKeys.projectManagement.executionSaved);
          this.refreshSelectedTask();
        },
        error: error => this.showApiError(error),
      });
  }

  addComment(): void {
    const item = this.selectedWorkItem();
    if (!item || this.commentForm.invalid) {
      this.showSnack(this.i18nKeys.common.formInvalid);
      return;
    }

    const dto: WorkItemActivityCreateDto = {
      type: WorkItemActivityType.Comment,
      content: this.commentContent.value,
    };

    this.service.addActivity(item.id, dto)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.commentForm.reset({ content: '' });
          this.showSnack(this.i18nKeys.projectManagement.commentAdded);
          this.refreshSelectedTask();
        },
        error: error => this.showApiError(error),
      });
  }

  logTime(): void {
    const item = this.selectedWorkItem();
    if (!item || this.timeEntryForm.invalid) {
      this.showSnack(this.i18nKeys.common.formInvalid);
      return;
    }

    const dto: TimeEntryCreateDto = {
      workItemId: item.id,
      workDate: this.timeWorkDate.value,
      hours: this.timeHours.value,
      description: this.timeDescription.value || null,
    };

    this.service.logTime(dto)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.timeEntryForm.reset({ workDate: this.today(), hours: 1, description: '' });
          this.showSnack(this.i18nKeys.projectManagement.timeLogged);
          this.loadDashboard();
          this.refreshSelectedTask();
        },
        error: error => this.showApiError(error),
      });
  }

  exportReport(): void {
    const project = this.selectedProject();
    if (!project) {
      return;
    }

    this.service.downloadReport(project.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(blob => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = `${project.key}-report.csv`;
        link.click();
        URL.revokeObjectURL(url);
      });
  }

  insertMarkdown(target: EditorTarget, snippet: string): void {
    const control = this.resolveControl(target);
    control.setValue(`${control.value}${control.value ? '\n' : ''}${snippet}`);
    control.markAsDirty();
  }

  uploadEditorImage(event: Event, target: EditorTarget): void {
    const input = event.target as HTMLInputElement | null;
    const file = input?.files?.[0];
    if (!file) {
      return;
    }

    this.isUploading.set(true);
    this.service.uploadImage(file, this.selectedWorkItem()?.id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.isUploading.set(false);
          if (input) {
            input.value = '';
          }
        }),
      )
      .subscribe({
        next: result => {
          if (result.url) {
            this.insertMarkdown(target, `![${file.name}](${result.url})`);
            this.showSnack(this.i18nKeys.projectManagement.imageUploaded);
            if (this.selectedWorkItem()) {
              this.refreshSelectedTask();
            }
          }
        },
        error: error => this.showApiError(error),
      });
  }

  addWorkflowStep(): void {
    const steps = this.workflowSteps();
    this.workflowSteps.set([
      ...steps,
      {
        name: '',
        role: ProjectRole.Member,
        sort: steps.length + 1,
        autoAssignToRole: true,
      },
    ]);
  }

  removeWorkflowStep(index: number): void {
    const steps = this.workflowSteps();
    if (steps.length <= 1) {
      return;
    }

    this.workflowSteps.set(steps
      .filter((_, currentIndex) => currentIndex !== index)
      .map((step, currentIndex) => ({ ...step, sort: currentIndex + 1 })));
  }

  updateWorkflowStep(index: number, patch: Partial<WorkflowStepDto>): void {
    this.workflowSteps.set(this.workflowSteps().map((step, currentIndex) => currentIndex === index
      ? { ...step, ...patch }
      : step));
  }

  private loadWorkItems(projectId: string, selectedWorkItemId?: string): void {
    this.service.listWorkItems(projectId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: res => {
          this.workItems.set(res.data);
          const nextWorkItemId = selectedWorkItemId && res.data.some(item => item.id === selectedWorkItemId)
            ? selectedWorkItemId
            : res.data[0]?.id;
          if (nextWorkItemId) {
            this.selectWorkItem(nextWorkItemId);
          } else {
            this.selectedWorkItem.set(null);
            this.activities.set([]);
          }
        },
        error: error => this.showApiError(error),
      });
  }

  private refreshSelectedTask(): void {
    const project = this.selectedProject();
    const task = this.selectedWorkItem();
    if (!project || !task) {
      return;
    }

    this.selectProject(project.id, task.id);
  }

  private resetProjectForm(): void {
    this.projectForm.reset({
      name: '',
      key: '',
      budget: 0,
      plannedStartDate: this.today(),
      plannedEndDate: this.today(30),
      ownerEmail: '',
      description: '',
      defaultWorkflowDefinitionId: '',
    });
  }

  private resetTaskForm(defaultWorkflowId: string): void {
    const project = this.selectedProject();
    this.taskForm.reset({
      title: '',
      iterationId: project?.iterations[0]?.id ?? '',
      workflowDefinitionId: defaultWorkflowId,
      priority: WorkItemPriority.Medium,
      assigneeEmail: '',
      estimateHours: 8,
      dueDate: '',
      description: '',
      executionContent: '',
    });
  }

  private createDefaultWorkflowSteps(): WorkflowStepDto[] {
    return [
      { name: '', role: ProjectRole.Manager, sort: 1, autoAssignToRole: true },
      { name: '', role: ProjectRole.Developer, sort: 2, autoAssignToRole: true },
      { name: '', role: ProjectRole.Tester, sort: 3, autoAssignToRole: true },
      { name: '', role: ProjectRole.Reviewer, sort: 4, autoAssignToRole: false },
    ];
  }

  private hasInvalidWorkflowSteps(): boolean {
    const steps = this.workflowSteps();
    return steps.length === 0 || steps.some(step => !step.name.trim());
  }

  private bindMarkdownPreview(control: FormControl<string>, output: ReturnType<typeof signal<string>>): void {
    control.valueChanges
      .pipe(
        startWith(control.value),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(value => output.set(this.renderMarkdown(value ?? '')));
  }

  private resolveControl(target: EditorTarget): FormControl<string> {
    switch (target) {
      case 'taskDescription':
        return this.taskDescription;
      case 'taskExecution':
        return this.taskExecutionContent;
      case 'selectedExecution':
        return this.selectedExecutionContent;
      case 'comment':
        return this.commentContent;
    }
  }

  renderMarkdown(markdown: string): string {
    const escaped = markdown
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;');

    const html = escaped
      .replace(/^###\s+(.*)$/gm, '<h3>$1</h3>')
      .replace(/^##\s+(.*)$/gm, '<h2>$1</h2>')
      .replace(/^#\s+(.*)$/gm, '<h1>$1</h1>')
      .replace(/\*\*(.*?)\*\*/g, '<strong>$1</strong>')
      .replace(/\*(.*?)\*/g, '<em>$1</em>')
      .replace(/!\[(.*?)\]\((.*?)\)/g, '<img alt="$1" src="$2" class="markdown-image" />')
      .replace(/\[(.*?)\]\((.*?)\)/g, '<a href="$2" target="_blank" rel="noopener">$1</a>')
      .replace(/`([^`]+)`/g, '<code>$1</code>')
      .replace(/^-\s+(.*)$/gm, '<li>$1</li>')
      .replace(/(<li>.*<\/li>)/gs, '<ul>$1</ul>')
      .replace(/\n/g, '<br/>');

    return this.sanitizer.sanitize(SecurityContext.HTML, html) ?? '';
  }

  private showSnack(key: string): void {
    this.snackBar.open(this.translate.instant(key), this.translate.instant(this.i18nKeys.common.close), { duration: 3000 });
  }

  private showApiError(error: unknown): void {
    const detail = (error as { error?: { detail?: string } })?.error?.detail;
    this.snackBar.open(detail ?? this.translate.instant(this.i18nKeys.common.saveFail), this.translate.instant(this.i18nKeys.common.close), { duration: 4000 });
  }

  private today(offsetDays = 0): string {
    const value = new Date();
    value.setDate(value.getDate() + offsetDays);
    return value.toISOString().slice(0, 10);
  }

  private calculateDays(startDate: string, endDate: string): number {
    const start = new Date(startDate).getTime();
    const end = new Date(endDate).getTime();
    return Math.max(1, Math.ceil((end - start) / 86400000));
  }
}
