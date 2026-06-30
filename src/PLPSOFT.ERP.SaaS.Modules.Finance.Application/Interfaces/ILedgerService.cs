using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces
{
    /// <summary>
    /// Dịch vụ Sổ chi tiết Công nợ (Append-Only Ledger).
    /// Người dùng KHÔNG được CRUD trực tiếp — mọi bút toán do Service tự động sinh ra.
    /// </summary>
    public interface ILedgerService
    {
        // ─── READ / REPORT ────────────────────────────────────────────────────

        /// <summary>Lấy danh sách bút toán theo đối tượng, hỗ trợ phân trang và lọc.</summary>
        Task<PagedResult<LedgerEntryDto>> GetLedgerEntriesAsync(LedgerFilterDto filter);

        /// <summary>Báo cáo tóm tắt: Dư đầu kỳ + Tăng + Giảm = Dư cuối kỳ.</summary>
        Task<LedgerReportDto> GetLedgerReportAsync(
            long companyId, long partyTypeId, long partyId,
            DateTime dateFrom, DateTime dateTo);

        /// <summary>Chi tiết một bút toán cụ thể.</summary>
        Task<LedgerEntryDto?> GetLedgerEntryAsync(long ledgerEntryId);

        /// <summary>Dư nợ tại một ngày cụ thể (BalanceAfter của entry cuối trước ngày đó).</summary>
        Task<BalanceAsOfDto> GetBalanceAsOfAsync(
            long companyId, long partyTypeId, long partyId, DateTime asOfDate);

        /// <summary>Lấy tất cả bút toán liên quan đến một chứng từ (phục vụ kiểm toán).</summary>
        Task<List<LedgerEntryDto>> GetLedgerEntriesByReferenceAsync(long refTypeId, long refId);

        // ─── WRITE (nội bộ, không expose trực tiếp ra UI) ────────────────────

        /// <summary>Tạo bút toán tăng nợ khi phát hành Hóa đơn.</summary>
        Task<long> CreateIncreaseEntryAsync(CreateIncreaseEntryCommand command);

        /// <summary>Tạo bút toán giảm nợ khi thu/chi tiền.</summary>
        Task<long> CreateDecreaseEntryAsync(CreateDecreaseEntryCommand command);

        /// <summary>
        /// Tạo bút toán đảo (Reversal Entry) khi hủy thanh toán.
        /// Tuân thủ Immutable Ledger: không xóa/sửa dòng cũ.
        /// </summary>
        Task ReverseLedgerEntriesAsync(long refTypeId, long refId, long cancelledByUserId);
    }
}