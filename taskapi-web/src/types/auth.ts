export type LoginRequest = {
  username: string;
  password: string;
};
export type LoginResponse = {
  accessToken: string;
};
export type ProfileResponse = {
  id: number;
  username: string;
  culture: string;
  theme: string;
  gitHubLogin: string | null;
};
export type ChangePasswordRequest = {
  currentPassword: string;
  newPassword: string;
};