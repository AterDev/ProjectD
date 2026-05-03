import { Component } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { BaseMatModules, CommonModules } from 'src/app/share/shared-modules';
import { I18N_KEYS } from 'src/app/share/i18n-keys';

@Component({
  selector: 'app-admin-console',
  imports: [...BaseMatModules, ...CommonModules, MatCardModule],
  templateUrl: './admin-console.html',
  styleUrl: './admin-console.scss',
})
export class AdminConsole {
  readonly i18nKeys = I18N_KEYS;
}
