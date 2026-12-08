import { RoutesService, eLayoutType } from '@abp/ng.core';
import { inject, provideAppInitializer } from '@angular/core';
export const APP_ROUTE_PROVIDER = [
  provideAppInitializer(() => {
    configureRoutes();
  }),
];
function configureRoutes() {
  const routes = inject(RoutesService);
  routes.add([
      {
        path: '/',
        name: '::Menu:Home',
        iconClass: 'fas fa-home',
        order: 1,
        layout: eLayoutType.application,
      },
     {
      path: '/pantry',
      name: '::Menu:Pantry',
      iconClass: 'fas fa-box-open',
      order: 2,
      layout: eLayoutType.application,
    },
    {
      path: '/products/search',
      name: '::Menu:ProductSearch',
      iconClass: 'fas fa-search',
      order: 3,
      layout: eLayoutType.application,
    },
    {
      path: '/preferences',
      name: '::Menu:Preferences',
      iconClass: 'fas fa-sliders-h',
      order: 4,
      layout: eLayoutType.application,
    },
    {
      path: '/household',
      name: '::Menu:Household',
      iconClass: 'fas fa-users',
      order: 5,
      layout: eLayoutType.application,
    },
    {
      path: '/metrics',
      name: '::Menu:Metrics',
      iconClass: 'fas fa-chart-bar',
      order: 6,
      layout: eLayoutType.application,
      requiredPolicy: 'SmartPantry.ViewMetrics',
    },
  ]);
}
