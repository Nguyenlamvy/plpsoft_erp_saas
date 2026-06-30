using PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;
using System.Collections.Generic;

namespace PLPSOFT.ERP.SaaS.Web.Areas.Finance.ViewModels;

public class DebtReportViewModel
{
    public List<PartyDebtDto> PartyDebts { get; set; } = new();
    public List<AgingReportRowDto> AgingReport { get; set; } = new();
    public long CompanyID { get; set; }
    public string PartyTypeFilter { get; set; } = "ALL";
}