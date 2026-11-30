using Microsoft.AspNetCore.Authorization;
using Template.Core.Enums;

namespace Wasalha.Api.Controllers.Common
{
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous]
    public class EnumsController : ControllerBase
    {
        public EnumsController()
        {
        }

        [HttpGet]
        [Route("GetTransactionType")]
        [ProducesResponseType(typeof(List<EnumDisplay>), (int)HttpStatusCode.OK)]
        public IActionResult GetTransactionType()
        {
            var result = EnumHelper.GetEnumDisplayNames<TransactionType>();
            return Ok(result);
        }

        [HttpGet("GetPaymentMethod")]
        public IActionResult GetPaymentMethod()
        {
            var result = EnumHelper.GetEnumDisplayNames<PaymentMethod>();
            return Ok(result);
        }

        [HttpGet("GetOrderReturnStatus")]
        public IActionResult GetOrderReturnStatus()
        {
            var result = EnumHelper.GetEnumDisplayNames<OrderReturnStatus>();
            return Ok(result);
        }

        [HttpGet("GetItemSensitivity")]
        public IActionResult GetItemSensitivity()
        {
            var result = EnumHelper.GetEnumDisplayNames<ItemSensitivity>();
            return Ok(result);
        }

        [HttpGet("GetDeliveryStatus")]
        public IActionResult GetDeliveryStatus()
        {
            var result = EnumHelper.GetEnumDisplayNames<DeliveryStatus>();
            return Ok(result);
        }

        [HttpGet("GetDeliveryEarningMethod")]
        public IActionResult GetDeliveryEarningMethod()
        {
            var result = EnumHelper.GetEnumDisplayNames<DeliveryEarningMethod>();
            return Ok(result);
        }

        [HttpGet("GetDeliveryAttemptPayer")]
        public IActionResult GetDeliveryAttemptPayer()
        {
            var result = EnumHelper.GetEnumDisplayNames<Payer>();
            return Ok(result);
        }
        [HttpGet("GetDeliveryAction")]
        public IActionResult GetDeliveryAction()
        {
            var result = EnumHelper.GetEnumDisplayNames<DeliveryAction>();
            return Ok(result);
        }
        [HttpGet("GetPaymentMethodReturn")]
        public IActionResult GetPaymentMethodReturn()
        {
            var result = EnumHelper.GetEnumDisplayNames<PaymentMethodReturn>();
            return Ok(result);
        }
        [HttpGet("GetReturnDeliveryStatus")]
        public IActionResult GetReturnDeliveryStatus()
        {
            var result = EnumHelper.GetEnumDisplayNames<ReturnDeliveryStatus>();
            return Ok(result);
        }
    }
}
