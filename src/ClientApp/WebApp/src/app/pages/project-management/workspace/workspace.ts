import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { I18N_KEYS } from 'src/app/share/i18n-keys';
import { CommonModules, BaseMatModules } from 'src/app/share/shared-modules';
import { DashboardDto, ProjectListItemDto, ProjectManagementService, WorkItemDto, WorkItemStatus } from 'src/app/services/project-management.service';
import { priorityKeys, progress, workItemStatusKeys } from '../pm-ui';

@Component({
  selector: 'app-project-workspace',
  imports: [...CommonModules, ...BaseMatModules, MatCardModule, MatChipsModule],
  templateUrl: './workspace.html',
  styleUrl: './workspace.scss',
})
export class ProjectWorkspace {
  private readonly service = inject(ProjectManagementService);
  private readonly destroyRef = inject(DestroyRef);

  readonly i18nKeys = I18N_KEYS;
  readonly priorityKeys = priorityKeys;
  readonly workItemStatusKeys = workItemStatusKeys;
  readonly dashboard = signal<DashboardDto | null>(null);
  readonly projects = signal<ProjectListItemDto[]>([]);
  readonly myTasks = signal<WorkItemDto[]>([]);

  readonly activeProjects = computed(() => this.projects().filter(project => project.status === 1));
  readonly openMyTasks = computed(() => this.myTasks().filter(item => item.status !== WorkItemStatus.Done).slice(0, 6));

  readonly deliveryLinks = [
    { icon: 'schema', titleKey: I18N_KEYS.projectManagement.flowWorkflow, descriptionKey: I18N_KEYS.projectManagement.flowWorkflowDesc, route: '/project-management/workflows' },
    { icon: 'workspaces', titleKey: I18N_KEYS.projectManagement.flowProject, descriptionKey: I18N_KEYS.projectManagement.flowProjectDesc, route: '/project-management/projects' },
    { icon: 'event_repeat', titleKey: I18N_KEYS.projectManagement.flowIteration, descriptionKey: I18N_KEYS.projectManagement.flowIterationDesc, route: '/project-management/projects' },
    { icon: 'assignment_add', titleKey: I18N_KEYS.projectManagement.flowDispatch, descriptionKey: I18N_KEYS.projectManagement.flowDispatchDesc, route: '/project-management/projects' },
    { icon: 'view_kanban', titleKey: I18N_KEYS.projectManagement.flowExecution, descriptionKey: I18N_KEYS.projectManagement.flowExecutionDesc, route: '/project-management/board' },
  ];

  constructor() {
    this.load();
  }

  projectProgress(project: ProjectListItemDto): number {
    return progress(project.doneWorkItemCount, project.workItemCount);
  }

  private load(): void {
    this.service.getDashboard()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(res => this.dashboard.set(res));

    this.service.listProjects('', 1, 6)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(res => this.projects.set(res.data));

    const email = localStorage.getItem('email') ?? localStorage.getItem('username') ?? '';
    if (email) {
      this.service.listWorkItems({ assigneeEmail: email.toLowerCase(), pageIndex: 1, pageSize: 8 })
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe(res => this.myTasks.set(res.data));
    }
  }
}
