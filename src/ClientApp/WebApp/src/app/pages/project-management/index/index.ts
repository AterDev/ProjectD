import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';

@Component({
  selector: 'app-project-management-index',
  templateUrl: './index.html',
  styleUrl: './index.scss',
})
export class Index {
  private readonly router = inject(Router);

  constructor() {
    void this.router.navigate(['/project-management/workspace'], { replaceUrl: true });
  }
}
