export const deliveryActions = { accept: 0, reject: 1, delivered: 2, notReceived: 3, returned: 4 } as const;

export const orderStatuses = ['في انتظار الإسناد', 'جاهز للتوصيل', 'جاري التوصيل', 'تم التوصيل', 'مرتجع للتاجر', 'تم الإلغاء'];
export const returnStatuses = ['في انتظار الإسناد', 'جاهز للاستلام', 'جاري الاستلام', 'تم الاستلام من العميل', 'تعذّر الاستلام'];
export const returnTypes = ['استبدال', 'مرتجع جزئي', 'مرتجع كلي'];
export const payers = ['مجانًا', 'على حساب التاجر', 'على حساب العميل'];
export const paymentMethods = ['دفع إلكتروني', 'كاش بالكامل', 'رسوم التوصيل فقط'];
export const sensitivities = ['عادي', 'هش', 'قابل للكسر', 'قابل للتلف'];

export interface ReturnOrder {
  id: number; orderId: number; businessName: string; areaName: string; customerName: string; customerPhone: string;
  scheduledDeliveryDate: string; createDate?: string; deliveryStatus: number; returnStatus: number;
  refundAmount: number; exchangeAmount: number; deliveryPrice: number; paymentMethod: number; payer: number;
  reason: string | null; hasCustomerCash: boolean; isDriverCashDelivered: boolean;
}
