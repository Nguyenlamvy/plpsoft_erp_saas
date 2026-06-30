using System.Threading.Tasks;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;

public interface IPaymentService
{
    Task<long> CreatePaymentAsync(CreatePaymentRequest request);
    Task CancelPaymentAsync(long paymentId, long cancelledByUserId);
}
