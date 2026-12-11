import { authGuard, permissionGuard } from '@abp/ng.core';
import { Routes } from '@angular/router';
export const APP_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./home/home.component').then(c => c.HomeComponent),
  },
  {
    path: 'account',
    loadChildren: () => import('@abp/ng.account').then(c => c.createRoutes()),
  },
  {
    path: 'identity',
    loadChildren: () => import('@abp/ng.identity').then(c => c.createRoutes()),
  },
  {
    path: 'setting-management',
    loadChildren: () => import('@abp/ng.setting-management').then(c => c.createRoutes()),
  },
  {
    path: 'pantry',
    canActivate: [authGuard],
    loadComponent: () => import('./pantry/pantry.component').then(c => c.PantryComponent),
  },
    {
    path: 'preferences',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./preferences/preferences.component').then(c => c.PreferencesComponent),
  },
  {
    path: 'household',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./household/household.component').then(c => c.HouseholdComponent),
  },
  {
    path: 'metrics',
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartPantry.ViewMetrics' },
    loadComponent: () => import('./metrics/metrics.component').then(c => c.MetricsComponent),
  },
  {
    path: 'products/search',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./product-search/product-search.component').then(c => c.ProductSearchComponent),
  },
  {
    path: 'products/:barcode',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./product-detail/product-detail.component').then(c => c.ProductDetailComponent),
  },
];
