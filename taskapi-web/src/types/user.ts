export type RoleSummary = {
  id: number;
  name: string;
};

export type UserItem = {
  id: number;
  username: string;
  createdAt: string;
  isAdmin: boolean;
  isMainAdmin: boolean;
  roles: RoleSummary[];
};

export type UserFilters = {
  username?: string;
  roleId?: number;
  createdFrom?: string;
  createdTo?: string;
};
