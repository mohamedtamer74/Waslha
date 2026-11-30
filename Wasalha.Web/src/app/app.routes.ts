import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { requireAdmin } from './admin/admin.guard';
import type { ProfileKind } from './admin/admin-api';
import { WasalhaApi } from './api';

const accountDirectory = () => import('./admin/users.component').then(m => m.UsersComponent);
const wallets = () => import('./admin/wallets.component').then(m => m.WalletsComponent);
const deliveryFinance = () => import('./admin/delivery-finance.component').then(m => m.DeliveryFinanceComponent);
const companyProfit = () => import('./admin/company-profit.component').then(m => m.CompanyProfitComponent);
const overview = () => import('./workspace/workspace-overview.component').then(m => m.WorkspaceOverviewComponent);
const roleOverview = () => import('./workspace/role-overview.component').then(m => m.RoleOverviewComponent);

const requireAccountant: CanActivateFn = async () => {
  const auth = inject(WasalhaApi);
  const router = inject(Router);
  return !!await auth.accountantToken() || router.createUrlTree(['/login']);
};

const requireCourier: CanActivateFn = async () => {
  const auth = inject(WasalhaApi);
  const router = inject(Router);
  return !!await auth.courierToken() || router.createUrlTree(['/login']);
};

const requireMerchant: CanActivateFn = async () => {
  const auth = inject(WasalhaApi);
  const router = inject(Router);
  return !!await auth.merchantToken() || router.createUrlTree(['/login']);
};

const requireEmployee: CanActivateFn = async () => {
  const auth = inject(WasalhaApi);
  const router = inject(Router);
  return !!await auth.employeeToken() || router.createUrlTree(['/login']);
};

const redirectSignedIn: CanActivateFn = async () => {
  const auth = inject(WasalhaApi);
  const router = inject(Router);
  const workspace = await auth.signedInWorkspace();
  return workspace ? router.parseUrl(workspace) : true;
};

function profilePage(path: string, title: string, kind: ProfileKind) {
  return { path, title: title + ' | وصلها', data: { profileKind: kind }, loadComponent: accountDirectory };
}

export const routes: Routes = [
  { path: 'login', canActivate: [redirectSignedIn], title: 'تسجيل الدخول | وصلها',
    loadComponent: () => import('./login.component').then(m => m.LoginComponent) },
  { path: 'admin/login', pathMatch: 'full', redirectTo: 'login' },
  {
    path: 'dashboard',
    loadComponent: () => import('./dashboard-shell.component').then(m => m.DashboardShellComponent),
    children: [
      { path: 'login', pathMatch: 'full', redirectTo: '/login' },
      {
        path: '', canActivate: [requireAdmin],
        canActivateChild: [requireAdmin],
        loadComponent: () => import('./admin/admin-workspace.component').then(m => m.AdminWorkspaceComponent),
        children: [
          { path: '', pathMatch: 'full', title: 'لوحة الأدمن | وصلها', data: { overviewRole: 'admin' }, loadComponent: overview },
          { path: 'locations', title: 'نطاق التوصيل | وصلها', loadComponent: () => import('./admin/locations.component').then(m => m.LocationsComponent) },
          { path: 'dispatch', title: 'توزيع الطلبات | وصلها', loadComponent: () => import('./admin/dispatch.component').then(m => m.DispatchComponent) },
          { path: 'orders', title: 'متابعة الطلبات | وصلها', loadComponent: () => import('./admin/tracking-orders.component').then(m => m.TrackingOrdersComponent) },
          { path: 'reports', title: 'التقارير التشغيلية | وصلها', data: { systemReports: true },
            loadComponent: () => import('./merchant/business-reports.component').then(m => m.BusinessReportsComponent) },
          { path: 'delivery-finance', title: 'التحصيل والتسويات | وصلها',
            loadComponent: deliveryFinance },
          { path: 'wallets', title: 'المحافظ | وصلها', loadComponent: wallets },
          { path: 'company-profit', title: 'صافي أرباح التوصيل | وصلها', loadComponent: companyProfit },
          { path: 'users', title: 'المستخدمون | وصلها', loadComponent: accountDirectory },
          profilePage('merchants', 'التجار', 'Merchant'),
          profilePage('employees', 'موظفو التجار', 'Employee'),
          profilePage('deliveries', 'مندوبو التوصيل', 'Delivery'),
          { path: 'business-fields', title: 'مجالات النشاط | وصلها', data: { manageBusinessFields: true },
            loadComponent: () => import('./merchant/business-fields.component').then(m => m.BusinessFieldsComponent) },
          { path: 'businesses', title: 'الأنشطة التجارية | وصلها', data: { manageAllBusinesses: true },
            loadComponent: () => import('./merchant/businesses.component').then(m => m.BusinessesComponent) },
          { path: 'roles', title: 'الأدوار | وصلها', loadComponent: () => import('./admin/roles.component').then(m => m.RolesComponent) },
          { path: '**', redirectTo: 'locations' }
        ]
      }
    ]
  },
  {
    path: 'accounting', canActivate: [requireAccountant], canActivateChild: [requireAccountant], data: { accounting: true },
    loadComponent: () => import('./admin/admin-workspace.component').then(m => m.AdminWorkspaceComponent),
    children: [
      { path: '', pathMatch: 'full', title: 'لوحة المحاسب | وصلها', data: { accountingOverview: true }, loadComponent: roleOverview },
      { path: 'wallets', title: 'المحافظ | وصلها', loadComponent: wallets },
      { path: 'delivery-finance', title: 'التحصيل والتسويات | وصلها', loadComponent: deliveryFinance },
      { path: 'reports', title: 'التقارير المالية | وصلها',
        loadComponent: () => import('./admin/accounting-reports.component').then(m => m.AccountingReportsComponent) },
      { path: 'company-profit', title: 'صافي أرباح التوصيل | وصلها', loadComponent: companyProfit },
      { path: '**', redirectTo: 'wallets' }
    ]
  },
  {
    path: 'merchant', canActivate: [requireMerchant], canActivateChild: [requireMerchant],
    loadComponent: () => import('./merchant/merchant-workspace.component').then(m => m.MerchantWorkspaceComponent),
    children: [
      { path: '', pathMatch: 'full', title: 'لوحة التاجر | وصلها', data: { overviewRole: 'merchant' }, loadComponent: overview },
      { path: 'businesses', title: 'الأنشطة | وصلها',
        loadComponent: () => import('./merchant/businesses.component').then(m => m.BusinessesComponent) },
      { path: 'orders/new', title: 'إنشاء طلب | وصلها', data: { merchantOrder: true },
        loadComponent: () => import('./orders.component').then(m => m.OrdersComponent) },
      { path: 'orders', title: 'طلبات التاجر | وصلها',
        loadComponent: () => import('./merchant/merchant-orders.component').then(m => m.MerchantOrdersComponent) },
      { path: 'returns', title: 'مرتجعات التاجر | وصلها', data: { returnsView: true },
        loadComponent: () => import('./merchant/merchant-orders.component').then(m => m.MerchantOrdersComponent) },
      { path: 'reports', title: 'التقارير التشغيلية | وصلها',
        loadComponent: () => import('./merchant/business-reports.component').then(m => m.BusinessReportsComponent) },
      { path: 'finance', title: 'الحساب المالي | وصلها',
        loadComponent: () => import('./merchant/merchant-finance.component').then(m => m.MerchantFinanceComponent) },
      { path: 'fields', title: 'مجالات النشاط | وصلها',
        loadComponent: () => import('./merchant/business-fields.component').then(m => m.BusinessFieldsComponent) },
      { path: 'employees', title: 'الموظفون | وصلها',
        loadComponent: () => import('./merchant/merchant-employees.component').then(m => m.MerchantEmployeesComponent) },
      { path: '**', redirectTo: 'businesses' }
    ]
  },
  {
    path: 'employee', canActivate: [requireEmployee], canActivateChild: [requireEmployee], data: { employee: true },
    loadComponent: () => import('./merchant/merchant-workspace.component').then(m => m.MerchantWorkspaceComponent),
    children: [
      { path: '', pathMatch: 'full', title: 'لوحة موظف التاجر | وصلها', data: { overviewRole: 'employee' }, loadComponent: overview },
      { path: 'orders/new', title: 'إنشاء طلب | وصلها', data: { merchantOrder: true, employeeOrder: true },
        loadComponent: () => import('./orders.component').then(m => m.OrdersComponent) },
      { path: 'orders', title: 'طلبات الأنشطة المسندة | وصلها', data: { employeeView: true },
        loadComponent: () => import('./merchant/merchant-orders.component').then(m => m.MerchantOrdersComponent) },
      { path: 'returns', title: 'مرتجعات الأنشطة المسندة | وصلها', data: { employeeView: true, returnsView: true },
        loadComponent: () => import('./merchant/merchant-orders.component').then(m => m.MerchantOrdersComponent) },
      { path: 'reports', title: 'التقارير التشغيلية | وصلها', data: { employeeView: true },
        loadComponent: () => import('./merchant/business-reports.component').then(m => m.BusinessReportsComponent) },
      { path: '**', redirectTo: 'orders/new' }
    ]
  },
  {
    path: 'courier',
    children: [
      { path: 'login', pathMatch: 'full', redirectTo: '/login' },
      { path: '', canActivate: [requireCourier], canActivateChild: [requireCourier],
        loadComponent: () => import('./courier/courier-dashboard.component').then(m => m.CourierDashboardComponent),
        children: [
          { path: '', pathMatch: 'full', title: 'لوحة المندوب | وصلها', loadComponent: roleOverview },
          { path: 'location', title: 'موقع المندوب | وصلها',
            loadComponent: () => import('./courier/courier-location.component').then(m => m.CourierLocationComponent) },
          { path: 'orders', title: 'طلباتي | وصلها',
            loadComponent: () => import('./courier/courier-orders.component').then(m => m.CourierOrdersComponent) },
          { path: 'returns', title: 'مرتجعات المندوب | وصلها',
            loadComponent: () => import('./courier/courier-returns.component').then(m => m.CourierReturnsComponent) },
          { path: 'finance', title: 'أرباحي والتحصيل | وصلها',
            loadComponent: () => import('./courier/courier-finance.component').then(m => m.CourierFinanceComponent) },
          { path: '**', redirectTo: '' }
        ]
      }
    ]
  },
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  { path: '**', redirectTo: 'login' }
];
