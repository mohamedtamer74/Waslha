namespace Templete.Domain.Entities;

/// <summary>
/// يميز مستحقات المندوب عن النقد الذي في عهدته.
/// </summary>
public enum DeliveryCashKind
{
    Earning = 0,
    CustomerCash = 1,
    CustomerRefund = 2
}
