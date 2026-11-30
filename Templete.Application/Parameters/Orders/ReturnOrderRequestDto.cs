namespace Templete.Application.Parameters;

public class ReturnOrderRequestDto
{
    public int OrderId { get; set; }

    public decimal RefundAmount { get; set; } // المبلغ اللي هيرجع للعميل, وهيتسحب من فلوس التاجر
    public decimal ExchangeAmount { get; set; } // المبلغ اللي هيدفعه العميل لو فيه استبدال، وهيتحط في حساب التاجر

    public PaymentMethodReturn PaymentMethod { get; set; }
    public Payer Payer { get; set; }
    public OrderReturnStatus ReturnStatus { get; set; }
    public string? Reason { get; set; }

    public List<ReturnOrderItemRequestDto> ReturnItems { get; set; } = [];
    public List<ReturnExchangeItemRequestDto> ExchangeItems { get; set; } = [];

}
