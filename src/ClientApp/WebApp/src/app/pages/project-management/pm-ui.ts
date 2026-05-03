import { I18N_KEYS } from 'src/app/share/i18n-keys';

export const projectStatusKeys = [
  I18N_KEYS.projectManagement.statusPlanning,
  I18N_KEYS.projectManagement.statusActive,
  I18N_KEYS.projectManagement.statusPaused,
  I18N_KEYS.projectManagement.statusCompleted,
  I18N_KEYS.projectManagement.statusArchived,
];

export const projectRoleKeys = [
  I18N_KEYS.projectManagement.roleOwner,
  I18N_KEYS.projectManagement.roleManager,
  I18N_KEYS.projectManagement.roleDeveloper,
  I18N_KEYS.projectManagement.roleTester,
  I18N_KEYS.projectManagement.roleReviewer,
  I18N_KEYS.projectManagement.roleViewer,
  I18N_KEYS.projectManagement.roleMember,
];

export const priorityKeys = [
  I18N_KEYS.projectManagement.priorityLow,
  I18N_KEYS.projectManagement.priorityMedium,
  I18N_KEYS.projectManagement.priorityHigh,
  I18N_KEYS.projectManagement.priorityCritical,
];

export const workItemStatusKeys = [
  I18N_KEYS.projectManagement.todo,
  I18N_KEYS.projectManagement.inProgress,
  I18N_KEYS.projectManagement.review,
  I18N_KEYS.projectManagement.done,
  I18N_KEYS.projectManagement.blocked,
];

export const activityTypeKeys = [
  I18N_KEYS.projectManagement.activityComment,
  I18N_KEYS.projectManagement.activityExecution,
  I18N_KEYS.projectManagement.activityStatusChanged,
  I18N_KEYS.projectManagement.activityAttachment,
];

export function today(offsetDays = 0): string {
  const date = new Date();
  date.setDate(date.getDate() + offsetDays);
  return date.toISOString().slice(0, 10);
}

export function progress(done: number, total: number): number {
  return total === 0 ? 0 : Math.round(done * 100 / total);
}
