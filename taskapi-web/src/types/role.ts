export const AppModules = {
  Projects: 0,
  Tasks: 1,
  Users: 2,
  Roles: 3,
} as const;

export type AppModule = typeof AppModules[keyof typeof AppModules];

export const PermissionLevels = {
  None: 0,
  View: 1,
  Contributor: 2,
} as const;

export type PermissionLevel = typeof PermissionLevels[keyof typeof PermissionLevels];

export const AdminRoleId = 1;

export type RolePermission = {
  module: AppModule;
  level: PermissionLevel;
};

export type RoleItem = {
  id: number;
  name: string | null;
  isSystem: boolean;
  createdAt: string;
  userCount: number;
  permissions: RolePermission[];
};

export type RoleInput = {
  name: string;
  permissions: RolePermission[];
};

export type MyPermissions = {
  permissions: RolePermission[];
  isAdmin: boolean;
  isMainAdmin: boolean;
};
