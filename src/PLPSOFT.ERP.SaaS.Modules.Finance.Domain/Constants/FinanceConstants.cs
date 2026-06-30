namespace PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Constants;

/// <summary>
/// Finance module constants — khớp 100% với bảng SystemTypeValues trong DB thực tế.
/// RefTypeID:  5 = Sales Invoice (KH), 4 = Purchase Invoice (NCC), 3 = Payment
/// PartyTypeID: 1 = Customer (KH),     2 = Supplier (NCC)
/// DebtStatusID: 2=PARTIAL, 3=OPEN, 7=PAID — lấy từ SystemTypeValues thực tế
/// </summary>
public static class FinanceConstants
{
    public static class PartyType
    {
        public const long Customer = 1;   // Khách hàng
        public const long Supplier = 2;   // Nhà cung cấp

        public static bool IsValid(long id) => id == Customer || id == Supplier;

        public static string GetName(long id) => id switch
        {
            Customer => "Khách hàng",
            Supplier => "Nhà cung cấp",
            _ => $"PartyType({id})"
        };
    }

    public static class RefType
    {
        // ⚠️ Khớp SystemTypeValues trong DB thực tế
        public const long SalesInvoice = 5;  // Hóa đơn bán hàng (KH)
        public const long PurchaseInvoice = 4;  // Hóa đơn mua hàng (NCC)
        public const long Payment = 3;  // Phiếu Thu / Chi

        public static bool IsValid(long id) =>
            id == SalesInvoice || id == PurchaseInvoice || id == Payment;

        public static string GetName(long id) => id switch
        {
            SalesInvoice => "Hóa đơn bán hàng",
            PurchaseInvoice => "Hóa đơn mua hàng",
            Payment => "Phiếu Thu/Chi",
            _ => $"RefType({id})"
        };

        /// <summary>
        /// KH chỉ được gắn với SalesInvoice, NCC chỉ được gắn với PurchaseInvoice.
        /// </summary>
        public static bool IsValidForPartyType(long refTypeId, long partyTypeId) =>
            (partyTypeId == PartyType.Customer && refTypeId == SalesInvoice) ||
            (partyTypeId == PartyType.Supplier && refTypeId == PurchaseInvoice);
    }

    public static class DebtStatus
    {
        // Giá trị DebtStatusID từ bảng SystemTypeValues trong DB thực tế
        public const long Open = 3;  // Chưa trả
        public const long Partial = 2;  // Trả một phần
        public const long Paid = 7;  // Đã trả đủ
        public const long Cancelled = 8;  // Đã hủy (nếu có)
    }

    public static class PaymentStatus
    {
        public const long Completed = 1;
        public const long Canceled = 2;
    }
}
