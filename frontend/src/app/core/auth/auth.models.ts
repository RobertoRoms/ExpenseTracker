export interface UserDto {
  id: string;
  email: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: UserDto;
}

export interface Credentials {
  email: string;
  password: string;
}
