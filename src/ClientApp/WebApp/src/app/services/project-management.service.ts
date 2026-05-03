import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';

export interface PageList<T> {
  count: number;
  data: T[];
  pageIndex: number;
}

export interface WorkItemListQuery {
  projectItemId?: string | null;
  assigneeEmail?: string | null;
  pageIndex?: number;
  pageSize?: number;
}

export interface DashboardDto {
  projectCount: number;
  activeProjectCount: number;
  workItemCount: number;
  doneWorkItemCount: number;
  totalEstimateHours: number;
  totalActualHours: number;
  totalBudget: number;
  totalActualCost: number;
  workItemStatusMetrics: StatusMetricDto[];
}

export interface StatusMetricDto {
  status: string;
  count: number;
}

export interface ProjectListItemDto {
  id: string;
  name: string;
  key: string;
  status: ProjectStatus;
  riskLevel: ProjectRiskLevel;
  budget: number;
  actualCost: number;
  plannedStartDate: string;
  plannedEndDate: string;
  ownerEmail?: string | null;
  iterationCount: number;
  workItemCount: number;
  doneWorkItemCount: number;
  createdTime: string;
}

export interface ProjectDetailDto extends ProjectListItemDto {
  description?: string | null;
  estimatedDays: number;
  defaultWorkflowDefinitionId?: string | null;
  defaultWorkflowName?: string | null;
  iterations: ProjectIterationDto[];
  members: ProjectMemberDto[];
}

export interface ProjectIterationDto {
  id: string;
  name: string;
  code: string;
  goal?: string | null;
  startDate: string;
  endDate: string;
  status: IterationStatus;
}

export interface ProjectMemberDto {
  id: string;
  email: string;
  displayName: string;
  role: ProjectRole;
  allocationPercent: number;
}

export interface WorkflowDefinitionDto {
  id: string;
  name: string;
  description?: string | null;
  isDefault: boolean;
  steps: WorkflowStepDetailDto[];
}

export interface WorkflowStepDetailDto {
  id: string;
  name: string;
  role: ProjectRole;
  sort: number;
  autoAssignToRole: boolean;
}

export interface WorkItemDto {
  id: string;
  projectItemId: string;
  projectName: string;
  projectIterationId: string;
  iterationName: string;
  workflowDefinitionId?: string | null;
  workflowName?: string | null;
  title: string;
  description?: string | null;
  executionContent?: string | null;
  status: WorkItemStatus;
  priority: WorkItemPriority;
  assigneeEmail?: string | null;
  reporterEmail?: string | null;
  estimateHours: number;
  actualHours: number;
  dueDate?: string | null;
  createdTime: string;
  activities: WorkItemActivityDto[];
}

export interface WorkItemActivityDto {
  id: string;
  type: WorkItemActivityType;
  operatorEmail: string;
  content: string;
  attachmentPath?: string | null;
  attachmentUrl?: string | null;
  createdTime: string;
}

export interface UploadResult {
  filePath?: string | null;
  url?: string | null;
}

export interface ProjectCreateDto {
  name: string;
  key: string;
  description?: string | null;
  budget: number;
  plannedStartDate: string;
  plannedEndDate: string;
  estimatedDays: number;
  ownerEmail?: string | null;
  defaultWorkflowDefinitionId?: string | null;
}

export interface ProjectMemberCreateDto {
  projectItemId: string;
  email: string;
  displayName: string;
  role: ProjectRole;
  allocationPercent: number;
}

export interface WorkflowStepDto {
  name: string;
  role: ProjectRole;
  sort: number;
  autoAssignToRole: boolean;
}

export interface WorkflowCreateDto {
  name: string;
  description?: string | null;
  isDefault: boolean;
  steps: WorkflowStepDto[];
}

export interface ProjectIterationCreateDto {
  projectItemId: string;
  name: string;
  code: string;
  goal?: string | null;
  startDate: string;
  endDate: string;
}

export interface WorkItemCreateDto {
  projectItemId: string;
  projectIterationId: string;
  workflowDefinitionId?: string | null;
  title: string;
  description?: string | null;
  executionContent?: string | null;
  priority: WorkItemPriority;
  assigneeEmail?: string | null;
  dueDate?: string | null;
  estimateHours: number;
}

export interface WorkItemExecutionUpdateDto {
  executionContent: string;
}

export interface WorkItemActivityCreateDto {
  type: WorkItemActivityType;
  content: string;
  attachmentPath?: string | null;
  attachmentUrl?: string | null;
}

export interface TimeEntryCreateDto {
  workItemId: string;
  userEmail?: string | null;
  workDate: string;
  hours: number;
  description?: string | null;
}

export enum ProjectStatus {
  Planning = 0,
  Active = 1,
  Paused = 2,
  Completed = 3,
  Archived = 4,
}

export enum ProjectRiskLevel {
  Low = 0,
  Medium = 1,
  High = 2,
}

export enum IterationStatus {
  Planning = 0,
  Active = 1,
  Released = 2,
  Closed = 3,
}

export enum ProjectRole {
  Owner = 0,
  Manager = 1,
  Developer = 2,
  Tester = 3,
  Reviewer = 4,
  Viewer = 5,
  Member = 6,
}

export enum WorkItemStatus {
  Todo = 0,
  InProgress = 1,
  InReview = 2,
  Done = 3,
  Blocked = 4,
}

export enum WorkItemPriority {
  Low = 0,
  Medium = 1,
  High = 2,
  Critical = 3,
}

export enum WorkItemActivityType {
  Comment = 0,
  Execution = 1,
  StatusChanged = 2,
  Attachment = 3,
}

@Injectable({ providedIn: 'root' })
export class ProjectManagementService {
  private readonly baseUrl = '/api/project-management';

  constructor(private http: HttpClient) { }

  getDashboard() {
    return this.http.get<DashboardDto>(`${this.baseUrl}/dashboard`);
  }

  listProjects(keyword = '', pageIndex = 1, pageSize = 20) {
    const params = new HttpParams()
      .set('keyword', keyword)
      .set('pageIndex', pageIndex)
      .set('pageSize', pageSize);
    return this.http.get<PageList<ProjectListItemDto>>(`${this.baseUrl}/projects`, { params });
  }

  getProject(id: string) {
    return this.http.get<ProjectDetailDto>(`${this.baseUrl}/projects/${id}`);
  }

  createProject(dto: ProjectCreateDto) {
    return this.http.post<ProjectDetailDto>(`${this.baseUrl}/projects`, dto);
  }

  addProjectMember(dto: ProjectMemberCreateDto) {
    return this.http.post<ProjectMemberDto>(`${this.baseUrl}/members`, dto);
  }

  createIteration(dto: ProjectIterationCreateDto) {
    return this.http.post<ProjectIterationDto>(`${this.baseUrl}/iterations`, dto);
  }

  createWorkflow(dto: WorkflowCreateDto) {
    return this.http.post<WorkflowDefinitionDto>(`${this.baseUrl}/workflows`, dto);
  }

  listWorkItems(queryOrProjectItemId?: string | WorkItemListQuery) {
    const query: WorkItemListQuery = typeof queryOrProjectItemId === 'string'
      ? { projectItemId: queryOrProjectItemId }
      : queryOrProjectItemId ?? {};
    let params = new HttpParams()
      .set('pageIndex', query.pageIndex ?? 1)
      .set('pageSize', query.pageSize ?? 50);
    if (query.projectItemId) {
      params = params.set('projectItemId', query.projectItemId);
    }
    if (query.assigneeEmail) {
      params = params.set('assigneeEmail', query.assigneeEmail);
    }
    return this.http.get<PageList<WorkItemDto>>(`${this.baseUrl}/work-items`, { params });
  }

  createWorkItem(dto: WorkItemCreateDto) {
    return this.http.post<WorkItemDto>(`${this.baseUrl}/work-items`, dto);
  }

  getWorkItem(id: string) {
    return this.http.get<WorkItemDto>(`${this.baseUrl}/work-items/${id}`);
  }

  moveWorkItem(id: string, status: WorkItemStatus) {
    const params = new HttpParams().set('status', status);
    return this.http.patch<void>(`${this.baseUrl}/work-items/${id}/move`, null, { params });
  }

  updateExecution(id: string, dto: WorkItemExecutionUpdateDto) {
    return this.http.put<void>(`${this.baseUrl}/work-items/${id}/execution`, dto);
  }

  listActivities(id: string) {
    return this.http.get<WorkItemActivityDto[]>(`${this.baseUrl}/work-items/${id}/activities`);
  }

  addActivity(id: string, dto: WorkItemActivityCreateDto) {
    return this.http.post<WorkItemActivityDto>(`${this.baseUrl}/work-items/${id}/activities`, dto);
  }

  logTime(dto: TimeEntryCreateDto) {
    return this.http.post<void>(`${this.baseUrl}/time-entries`, dto);
  }

  uploadImage(file: File, workItemId?: string | null) {
    const formData = new FormData();
    formData.append('file', file);

    const params = workItemId ? new HttpParams().set('workItemId', workItemId) : undefined;

    return this.http.post<UploadResult>(`${this.baseUrl}/uploads/images`, formData, { params });
  }

  listWorkflows() {
    return this.http.get<WorkflowDefinitionDto[]>(`${this.baseUrl}/workflows`);
  }

  downloadReport(projectId: string) {
    return this.http.get(`${this.baseUrl}/projects/${projectId}/export`, { responseType: 'blob' });
  }
}
