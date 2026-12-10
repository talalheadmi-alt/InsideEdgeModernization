import { Routes } from '@angular/router';
import { authGuard, guestGuard, passwordChangeGuard } from './core/auth/auth.guards';
import { ProfileComponent } from './pages/profile/components/profile.component';
import { NotFoundComponent } from './pages/other-page/not-found/not-found.component';
import { AppLayoutComponent } from './layout/shell/app-layout/app-layout.component';
import { SignInComponent } from './pages/auth-pages/sign-in/sign-in.component';
import { SETUP_ROUTES } from './pages/setup/setup.routes';

export const routes: Routes = [
  {
    path: 'welcome',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/landing/landing.component').then((m) => m.LandingComponent),
    title: 'Welcome',
  },
  {
    path: '',
    component: AppLayoutComponent,
    canActivate: [authGuard],
    canActivateChild: [authGuard],
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () => import('./pages/dashboard/ecommerce/ecommerce.component').then((m) => m.EcommerceComponent),
        title: 'Dashboard',
      },
      { path: 'profile', component: ProfileComponent, title: 'My Profile' },
      // Setup tables: /setup/{route}. Hand-built screens go here too, listed in core/navigation/menu-screens.ts.
      ...SETUP_ROUTES,
    ],
  },
  // auth pages
  { path: 'signin', component: SignInComponent, canActivate: [guestGuard], title: 'Sign In' },
  {
    path: 'forgot-password',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/auth-pages/forgot-password/forgot-password.component').then((m) => m.ForgotPasswordComponent),
    title: 'Forgot Password',
  },
  {
    path: 'change-password',
    canActivate: [passwordChangeGuard],
    loadComponent: () => import('./pages/auth-pages/change-password/change-password.component').then((m) => m.ChangePasswordPageComponent),
    title: 'Change Password',
  },
  // error pages
  { path: '**', component: NotFoundComponent, title: 'Page Not Found' },
];
