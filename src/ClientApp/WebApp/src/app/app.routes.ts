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
          { path: '', redirectTo: '/project-management/index', pathMatch: 'full' },
          { path: 'index', loadComponent: () => import('./pages/project-management/index/index').then(m => m.Index) },
        ]
      },
      { path: '', redirectTo: '/project-management', pathMatch: 'full' },
    ],
  },
  
  { path: '', redirectTo: '/login', pathMatch: 'full' },
  { path: '**', component: Notfound },
];
