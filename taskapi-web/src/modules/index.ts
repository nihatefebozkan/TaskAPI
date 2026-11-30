import { lazy } from 'react'

export const DashboardPage = lazy(() => import('./dashboard/dashboard'))
export const AuthPage = lazy(() => import('./login/login'))
export const ProjectsPage = lazy(() => import('./projects/projects'))
export const TasksPage = lazy(() => import('./tasks/tasks'))
export const UsersPage = lazy(() => import('./users/users'))
export const AdminTasksPage = lazy(() => import('./admin-tasks/admin-tasks'))
export const RolesPage = lazy(() => import('./roles/roles'))
export const ProfilePage = lazy(() => import('./profile/profile'))
export const NotFoundPage = lazy(() => import('./not-found/not-found'))
