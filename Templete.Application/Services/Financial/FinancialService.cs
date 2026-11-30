using Templete.Domain.Consts;

namespace Templete.Application.Services;

public class FinancialService(
    IBaseRepository<Wallet> wallets,
    IStringLocalizer<FinancialService> localization) : IFinancialService
{
    public async Task<ApiResponse<string>?> RecordOrderVisitAsync(
        Order order, DeliveryPaymentProfile delivery, DeliveryAttempt? attempt, int merchantId, bool delivered)
    {
        if (!Enum.IsDefined(order.PaymentMethod) || order.OrderPrice < 0m)
            return InvalidPayment();

        // عند فشل التوصيل الأول يتحمل التاجر الرسوم، وفي المحاولات التالية يُرجع إلى الدافع المسجل.
        var payer = attempt?.Payer ?? (delivered && order.PaymentMethod != PaymentMethod.Online
            ? Payer.Customer
            : Payer.Merchant);
        if (attempt?.IsFree == true)
            payer = Payer.Free;

        var deliveryFee = attempt?.DeliveryPrice ?? order.DeliveryPrice;
        var orderCash = delivered && order.PaymentMethod == PaymentMethod.CashTotalToDelivery ? order.OrderPrice : 0m;
        var payment = CalculateVisit(delivery, payer, deliveryFee, order.DeliveryPrice, delivered, orderCash, refund: 0m);

        var financial = order.OrderFinancial ?? new OrderFinancial();
        var error = await RecordVisitAsync(merchantId, delivery, payment,
            financial.DeliveryShares, order.DeliveryCashCollections, $"الطلب {order.Id}", Notes.Payments.OrderPaid);
        if (error is not null)
            return error;

        order.OrderFinancial = financial;
        financial.TotalAmount += payment.FeeCollected;
        financial.CompanyShare += payment.FeeCollected - payment.Earning;
        if (delivered)
        {
            financial.TotalAmount += order.OrderPrice;
            financial.MerchantShare = order.OrderPrice;
            order.IsOrderPaid = true;
            order.IsDeliveryPaid = payment.FeePaid;
            if (payment.CustomerCash == 0m)
            {
                financial.IsCompanyPaid = true;
                financial.CompanyPaymentDate = DateTime.Now;
                financial.IsDriverCashDelivered = true;
                financial.DriverCashDeliveryDate = DateTime.Now;
            }
        }

        if (attempt is not null)
            attempt.IsPaid = payment.FeePaid;

        return null;
    }

    public async Task<ApiResponse<string>?> RecordReturnVisitAsync(
        ReturnOrder order, DeliveryPaymentProfile delivery, ReturnOrderAttempt? attempt, int merchantId, decimal originalDeliveryPrice, bool pickedUp)
    {
        if (!Enum.IsDefined(order.PaymentMethod) || order.ExchangeAmount < 0m || order.RefundAmount < 0m)
            return InvalidPayment();

        var payer = attempt?.IsFree == true ? Payer.Free : attempt?.Payer ?? order.Payer;
        var deliveryFee = attempt?.DeliveryPrice ?? order.DeliveryPrice;
        var handlesCustomerPayment = pickedUp && order.PaymentMethod == PaymentMethodReturn.CashByDelivery;
        var exchange = handlesCustomerPayment ? order.ExchangeAmount : 0m;
        var refund = handlesCustomerPayment ? order.RefundAmount : 0m;
        var payment = CalculateVisit(delivery, payer, deliveryFee, originalDeliveryPrice, pickedUp, exchange, refund);

        var financial = order.ReturnOrderFinancial ?? new ReturnOrderFinancial();
        var error = await RecordVisitAsync(merchantId, delivery, payment,
            financial.DeliveryShares, order.DeliveryCashCollections, $"المرتجع {order.Id}", Notes.Payments.ReturnExchangePaid);
        if (error is not null)
            return error;

        order.ReturnOrderFinancial = financial;
        financial.TotalReturnDeliveryCost += payment.FeeCollected;
        financial.TotalRefundToCustomer += payment.Refund;
        financial.TotalPaidByCustomer += payment.MerchantCredit;
        financial.CompanyShare += payment.FeeCollected - payment.Earning;
        if (pickedUp)
        {
            order.IsRefunded |= payment.Refund > 0m;
            order.IsExchangePaid |= payment.MerchantCredit > 0m;
            order.IsDeliveryPaid = payment.FeePaid;
            if (payment.CustomerCash == 0m)
            {
                financial.IsPaidToCompany = true;
                financial.PaidToCompanyDate = DateTime.Now;
                financial.IsDriverCashDelivered = true;
                financial.DriverCashDeliveryDate = DateTime.Now;
            }
        }

        if (attempt is not null)
            attempt.IsPaid = payment.FeePaid;

        return null;
    }

    private async Task<ApiResponse<string>?> RecordVisitAsync(
        int merchantId, DeliveryPaymentProfile delivery, VisitPayment payment, ICollection<DeliveryShare> shares,
        ICollection<DeliveryCashCollection> collections, string reference, string merchantCreditNote)
    {
        if (!payment.IsValid)
            return InvalidPayment();

        var paysEarningToWallet = delivery.DeliveryEarningMethod == DeliveryEarningMethod.Wallet;
        if (payment.Earning > 0m && !paysEarningToWallet && delivery.DeliveryEarningMethod != DeliveryEarningMethod.PerOrder)
            return InvalidPayment();

        // نتحقق من كل المحافظ المطلوبة قبل تسجيل أي حركة أو تعديل حالة الطلب.
        var userIds = new HashSet<int>();
        if (payment.MerchantCredit > 0m || payment.MerchantFee > 0m || payment.Refund > 0m)
            userIds.Add(merchantId);
        if (paysEarningToWallet && payment.Earning > 0m)
            userIds.Add(delivery.Id);

        var walletByUser = new Dictionary<int, Wallet>();
        if (userIds.Count > 0)
        {
            walletByUser = await wallets.AsQueryable(wallet => userIds.Contains(wallet.UserId))
                .ToDictionaryAsync(wallet => wallet.UserId);

            foreach (var userId in userIds)
            {
                if (!walletByUser.ContainsKey(userId))
                {
                    var message = string.Format(localization[JsonKey.NotFound], $"محفظة المستخدم {userId}");
                    return new ApiResponse<string>(message, false, 404);
                }
            }
        }

        if (payment.MerchantCredit > 0m)
            walletByUser[merchantId].Post(TransactionType.Credit, payment.MerchantCredit, $"{merchantCreditNote}، {reference}");
        if (payment.MerchantFee > 0m)
            walletByUser[merchantId].Post(TransactionType.Debit, payment.MerchantFee, $"رسوم توصيل، {reference}");
        if (payment.Refund > 0m)
            walletByUser[merchantId].Post(TransactionType.Debit, payment.Refund, $"{Notes.Payments.ReturnRefunded}، {reference}");

        var now = DateTime.Now;
        if (payment.Earning > 0m)
        {
            var share = new DeliveryShare
            {
                DeliveryId = delivery.Id,
                Amount = payment.Earning,
                IsPaidToDelivery = paysEarningToWallet
            };
            shares.Add(share);

            if (paysEarningToWallet)
                walletByUser[delivery.Id].Post(TransactionType.Credit, payment.Earning, $"عمولة توصيل، {reference}");
            else
                collections.Add(NewCollection(delivery.Id, DeliveryCashKind.Earning, payment.Earning, now, share));
        }

        if (payment.CustomerCash > 0m)
            collections.Add(NewCollection(delivery.Id, DeliveryCashKind.CustomerCash, payment.CustomerCash, now));
        if (payment.Refund > 0m)
            collections.Add(NewCollection(delivery.Id, DeliveryCashKind.CustomerRefund, payment.Refund, now));

        return null;
    }

    private ApiResponse<string> InvalidPayment() => new(localization[JsonKey.InvalidPaymentState], false, 400);

    private static VisitPayment CalculateVisit(DeliveryPaymentProfile delivery, Payer payer, decimal fee, decimal baseFee,
        bool completed, decimal merchantCredit, decimal refund)
    {
        var customerFee = completed && payer == Payer.Customer ? Round(fee) : 0m;
        var merchantFee = payer == Payer.Merchant ? Round(fee) : 0m;
        // الإعفاء يخص من يدفع رسوم التوصيل، وتظل عمولة المندوب محسوبة على التعريفة الأساسية.
        var earningBase = payer == Payer.Free ? baseFee : fee;
        var earningRate = delivery.DeliveryEarningPerOrder ?? 0m;
        var isValid = Enum.IsDefined(payer) && fee >= 0m && baseFee >= 0m &&
                      merchantCredit >= 0m && refund >= 0m && earningRate >= 0m;

        return new VisitPayment(
            merchantFee, customerFee, Round(merchantCredit), Round(refund),
            isValid ? Round(earningBase * (earningRate / 100m)) : 0m,
            payer == Payer.Free || payer == Payer.Merchant || completed,
            isValid);
    }

    private static decimal Round(decimal amount) => decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

    private static DeliveryCashCollection NewCollection(
        int deliveryId, DeliveryCashKind kind, decimal amount, DateTime date, DeliveryShare? share = null) => new()
    {
        DeliveryId = deliveryId,
        AmountCollected = amount,
        CollectionDate = date,
        Kind = kind,
        DeliveryShare = share
    };

    private sealed record VisitPayment(decimal MerchantFee, decimal CustomerFee, decimal MerchantCredit,
        decimal Refund, decimal Earning, bool FeePaid, bool IsValid)
    {
        public decimal CustomerCash => CustomerFee + MerchantCredit;
        public decimal FeeCollected => CustomerFee + MerchantFee;
    }
}
