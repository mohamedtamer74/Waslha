import type { Choice } from '../api';

export interface WorkspaceOverview {
  businesses: Choice[];
  totalOrders: number;
  pendingOrders: number;
  activeOrders: number;
  deliveredOrders: number;
  totalReturns: number;
  openReturns: number;
  recentOrders: { id: number; businessName: string; customerName: string; status: number; createdAt: string }[];
}

export function overviewPath(businessId: number | null): string {
  return '/api/workspace-overview' + (businessId === null ? '' : '?businessId=' + businessId);
}

export interface AccountingOverview { salesToday: number; cashToday: number; openCash: number }
export interface CourierOverview { activeOrders: number; openReturns: number; deliveredToday: number; earnedToday: number; openCash: number }
