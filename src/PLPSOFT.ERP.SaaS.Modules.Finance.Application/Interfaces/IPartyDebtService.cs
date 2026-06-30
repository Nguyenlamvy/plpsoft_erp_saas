using System.Collections.Generic;
using System.Threading.Tasks;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces
{
    /// <summary>
    /// Dịch vụ quản lý Snapshot tổng nợ và Báo cáo Tuổi nợ (Aging).
    /// </summary>
    public interface IPartyDebtService
    {
        /// <summary>Lấy tổng nợ realtime của một đối tượng.</summary>
        Task<PartyDebtDto?> GetPartyDebtAsync(long companyId, long partyTypeId, long partyId);

        /// <summary>Danh sách tổng nợ tất cả đối tượng, có lọc.</summary>
        Task<PagedResult<PartyDebtDto>> GetPartyDebtsAsync(PartyDebtFilterDto filter);

        /// <summary>
        /// Tạo mới hoặc cập nhật snapshot tổng nợ của một đối tượng.
        /// Gọi sau mỗi giao dịch Invoice/Payment (nằm trong cùng Transaction DB).
        /// </summary>
        Task UpsertPartyDebtAsync(
            long companyId, long partyTypeId, long partyId,
            decimal deltaInvoice, decimal deltaPaid);

        /// <summary>
        /// Báo cáo Tuổi nợ (Aging Report) — phân nhóm theo DueDate của InvoiceDebts.
        /// Nhóm: Trong hạn | 1-30 ngày | 31-60 ngày | 61-90 ngày | Trên 90 ngày.
        /// </summary>
        Task<AgingReportDto> GetAgingReportAsync(AgingFilterDto filter);
    }
}