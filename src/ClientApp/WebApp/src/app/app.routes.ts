import { Routes } from '@angular/router';
import { Login } from './pages/login/login';
import { LayoutComponent } from './layout/layout';
import { Notfound } from './pages/notfound/notfound';
import { AuthGuard } from './share/auth.guard';

export const routes: Routes = [
  { path: 'login', component: Login },
  {
    path: '',
    component: LayoutComponent,
    canActivate: [AuthGuard],
    canActivateChild: [AuthGuard],
    children: [
      {
        path: 'project-management',
        children: [
          { path: '', redirectTo: 'workspace', pathMatch: 'full' },
          { path: 'index', redirectTo: 'workspace', pathMatch: 'full' },
          { path: 'workspace', loadComponent: () => import('./pages/project-management/workspace/workspace').then(m => m.ProjectWorkspace) },
          { path: 'my-tasks', loadComponent: () => import('./pages/project-management/my-tasks/my-tasks').then(m => m.MyTasksPage) },
          { path: 'projects', loadComponent: () => import('./pages/project-management/projects/projects').then(m => m.ProjectsPage) },
          { path: 'projects/:id', loadComponent: () => import('./pages/project-management/project-detail/project-detail').then(m => m.ProjectDetailPage) },
          { path: 'projects/:id/board', loadComponent: () => import('./pages/project-management/board/board').then(m => m.ProjectBoardPage) },
          { path: 'board', loadComponent: () => import('./pages/project-management/board/board').then(m => m.ProjectBoardPage) },
          { path: 'workflows', loadComponent: () => import('./pages/project-management/workflows/workflows').then(m => m.WorkflowsPage) },
          { path: 'tasks/:taskId', loadComponent: () => import('./pages/project-management/task-detail/task-detail').then(m => m.TaskDetailPage) },
        ]
      },
      {
        path: 'admin',
        data: { adminOnly: true },
        loadComponent: () => import('./pages/admin-console/admin-console').then(m => m.AdminConsole),
      },
      { path: '', redirectTo: '/project-management/workspace', pathMatch: 'full' },
    ],
  },
  
  { path: '', redirectTo: '/login', pathMatch: 'full' },
  { path: '**', component: Notfound },
];
