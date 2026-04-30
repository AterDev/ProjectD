import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';

export interface AccessTokenDto {
  accessToken: string;
  refreshToken: string;
}

export interface UserInfoDto {
  id?: string;
  username: string;
  email?: string;
  realName?: string;
  avatarUrl?: string;
  roles?: string[];
}

export interface SystemLoginDto {
  userName?: string;
  email?: string;
  password: string;
}

@Injectable({ providedIn: 'root' })
export class AdminClient {
  systemUser = {
    login: (dto: SystemLoginDto) => this.http.post<AccessTokenDto>('/api/systemUser/authorize', dto),
    getCurrentUserInfo: () => this.http.get<UserInfoDto>('/api/systemUser/userinfo'),
    getSsoEntryUrl: (provider: 'microsoft' | 'google', returnUrl: string) =>
      `/api/systemUser/sso/${provider}?returnUrl=${encodeURIComponent(returnUrl)}`,
  };

  constructor(private http: HttpClient) { }
}
