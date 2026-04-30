import { Injectable } from '@angular/core';
import { AccessTokenDto, UserInfoDto } from './admin/admin-client';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  isLogin = false;
  isAdmin = false;
  userName?: string | null = null;
  id?: string | null = null;
  constructor() {
    this.updateUserLoginState();
  }

  saveToken(token: AccessTokenDto): void {
    this.isLogin = true;
    localStorage.setItem("accessToken", token.accessToken);
    localStorage.setItem("refreshToken", token.refreshToken);

  }

  saveUserInfo(userinfo: UserInfoDto): void {
    this.isLogin = true;
    this.id = userinfo.id ?? null;
    this.userName = userinfo.username;
    localStorage.setItem("username", userinfo.username);
    if (userinfo.id) {
      localStorage.setItem("userId", userinfo.id);
    }
    if (userinfo.email) {
      localStorage.setItem("email", userinfo.email);
    }
    if (userinfo.realName) {
      localStorage.setItem("realName", userinfo.realName);
    }
    if (userinfo.avatarUrl) {
      localStorage.setItem("avatarUrl", userinfo.avatarUrl);
    }
    if (userinfo.roles?.length) {
      localStorage.setItem("roles", JSON.stringify(userinfo.roles));
      this.isAdmin = userinfo.roles.includes('AdminUser') || userinfo.roles.includes('SuperAdmin');
    }
  }

  updateUserLoginState(): void {
    const username = localStorage.getItem('username');
    const token = localStorage.getItem('accessToken');
    if (token && username) {
      this.userName = username;
      this.isLogin = true;
      const roles = localStorage.getItem('roles');
      this.isAdmin = roles ? ['AdminUser', 'SuperAdmin'].some(role => roles.includes(role)) : false;
    } else {
      this.isLogin = false;
      this.isAdmin = false;
    }
  }
  logout(): void {
    localStorage.clear();
    this.isLogin = false;
  }
}
